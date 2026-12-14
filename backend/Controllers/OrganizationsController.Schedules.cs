using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    internal const string DailyTrigger = "LeadOpsDaily";

    [HttpGet("{organizationId:guid}/leadops/schedules")]
    public async Task<IActionResult> ListSchedules(Guid organizationId, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        var rows = await db.Set<WorkflowTrigger>().AsNoTracking().Where(row => row.OrganizationId == organizationId
            && row.TriggerType == DailyTrigger).OrderBy(row => row.CreatedAt).Take(100).ToListAsync(ct);
        return Ok(rows.Select(row => ScheduleView(row, role is Owner or Administrator)));
    }

    [HttpPost("{organizationId:guid}/leadops/schedules")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateSchedule(Guid organizationId, ScheduleRequest request, CancellationToken ct) =>
        SaveSchedule(organizationId, null, request, ct);

    [HttpPut("{organizationId:guid}/leadops/schedules/{scheduleId:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateSchedule(Guid organizationId, Guid scheduleId, ScheduleRequest request, CancellationToken ct) =>
        SaveSchedule(organizationId, scheduleId, request, ct);

    [HttpPut("{organizationId:guid}/leadops/schedules/{scheduleId:guid}/activation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetScheduleActivation(Guid organizationId, Guid scheduleId, WorkflowActivation request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        var trigger = await db.Set<WorkflowTrigger>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId
            && row.Id == scheduleId && row.TriggerType == DailyTrigger, ct);
        if (trigger is null) return NotFound();
        if (trigger.IsActive == request.Active) return NoContent();
        if (request.Active)
        {
            var now = DateTimeOffset.UtcNow;
            if (await entitlements.FindCurrent(organizationId, now, ct) is null)
                return StatusCode(StatusCodes.Status402PaymentRequired);
            if (!await db.Set<Workflow>().AnyAsync(row => row.OrganizationId == organizationId
                && row.Id == trigger.WorkflowId && row.Status == Active, ct)) return Conflict("Resume the workflow first.");
            var config = ReadSchedule(trigger);
            trigger.ConfigurationJson = JsonSerializer.Serialize(config with
            {
                NextRunAt = NextOccurrence(TimeZoneInfo.FindSystemTimeZoneById(config.Zone), config.LocalTime, now, config.StartDate)
            });
        }
        trigger.IsActive = request.Active;
        RecordAudit(organizationId, trigger.Id, request.Active ? "LeadOpsScheduleResumed" : "LeadOpsSchedulePaused", nameof(WorkflowTrigger));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpGet("{organizationId:guid}/leadops/schedules/{scheduleId:guid}/history")]
    public async Task<IActionResult> ScheduleHistory(Guid organizationId, Guid scheduleId, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (!await db.Set<WorkflowTrigger>().AnyAsync(row => row.OrganizationId == organizationId
                && row.Id == scheduleId && row.TriggerType == DailyTrigger, ct)) return NotFound();
        var prefix = ScheduleKey(scheduleId);
        var executions = await LeadOpsExecutions(organizationId).Where(row => row.TriggerType == "scheduled"
                && row.IdempotencyKey.StartsWith(prefix)).OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(100)
            .Select(row => new { row.Id, row.Status, row.WorkflowVersionId, row.CreatedAt, row.CompletedAt }).ToListAsync(ct);
        var occurrences = await db.Set<AuditLog>().Where(row => row.OrganizationId == organizationId && row.EntityId == scheduleId
                && row.Action == "LeadOpsScheduleOccurrence").OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(100)
            .Select(row => row.MetadataJson).ToListAsync(ct);
        return Ok(new { executions, occurrences = occurrences.Select(row => JsonSerializer.Deserialize<JsonElement>(row!)) });
    }

    private async Task<IActionResult> SaveSchedule(Guid organizationId, Guid? scheduleId, ScheduleRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        if (!TimeOnly.TryParseExact(request.LocalTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            || request.Name.Trim().Length == 0 || request.MissedPolicy is not ("Skip" or "RunOnce")
            || request.OverlapPolicy is not ("Skip" or "Allow")
            || request.Lead.Name.Trim().Length == 0 || (Normalize(request.Lead.Email).Length == 0 && NormalizePhone(request.Lead.Phone).Length == 0))
            return BadRequest("Specify a time, policies, and a lead name with an email or phone.");

        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return BadRequest("Specify a supported time zone.");
        }

        var now = DateTimeOffset.UtcNow;
        if (request.Active && await entitlements.FindCurrent(organizationId, now, ct) is null)
            return StatusCode(StatusCodes.Status402PaymentRequired);
        if (!await db.Set<Workflow>().AnyAsync(row => row.OrganizationId == organizationId && row.Id == request.WorkflowId
                && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active, ct)) return NotFound();

        var schedules = await db.Set<WorkflowTrigger>().Where(row => row.OrganizationId == organizationId
            && row.TriggerType == DailyTrigger).ToListAsync(ct);
        var trigger = schedules.SingleOrDefault(row => row.Id == scheduleId);
        if (scheduleId.HasValue && trigger is null) return NotFound();
        if (trigger is null && schedules.Count >= 100) return Conflict("The organization schedule limit is reached.");
        var name = request.Name.Trim();
        if (schedules.Any(row => row.Id != scheduleId && ReadSchedule(row).Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Conflict("A schedule with that name already exists.");

        if (trigger is null)
        {
            trigger = new WorkflowTrigger { Id = Guid.NewGuid(), OrganizationId = organizationId, TriggerType = DailyTrigger };
            db.Add(trigger);
        }
        trigger.WorkflowId = request.WorkflowId;
        trigger.IsActive = request.Active;
        trigger.ConfigurationJson = JsonSerializer.Serialize(new ScheduleConfig(name, zone.Id, time, request.MissedPolicy,
            request.OverlapPolicy, request.Lead, UserId, NextOccurrence(zone, time, now, request.StartDate), request.StartDate));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(ScheduleView(trigger, canManage: true));
    }

    internal async Task AdmitScheduledOccurrence(Guid organizationId, Guid scheduleId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var trigger = await db.Set<WorkflowTrigger>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId
            && row.Id == scheduleId && row.TriggerType == DailyTrigger && row.IsActive, ct);
        if (trigger is null) return;
        var schedule = ReadSchedule(trigger);
        var now = DateTimeOffset.UtcNow;
        var occurrence = schedule.NextRunAt;
        if (occurrence > now) return;
        var prefix = ScheduleKey(trigger.Id);
        var operationKey = prefix + occurrence.UtcTicks.ToString(CultureInfo.InvariantCulture);
        var outcome = "Skipped";
        Guid? executionId = null;
        if (schedule.MissedPolicy == "RunOnce" || now - occurrence <= TimeSpan.FromMinutes(1))
        {
            var overlapping = schedule.OverlapPolicy == "Skip" && await db.Set<WorkflowExecution>().AnyAsync(row =>
                row.OrganizationId == organizationId && row.IdempotencyKey.StartsWith(prefix)
                && (row.Status == "Queued" || row.Status == "RetryScheduled" || row.Status == "Running" || row.Status == "AwaitingApproval"), ct);
            if (overlapping) outcome = "Overlap";
            else
            {
                var period = await entitlements.FindCurrent(organizationId, now, ct);
                var version = await (from workflow in db.Set<Workflow>()
                    join published in db.Set<WorkflowVersion>() on new { workflow.OrganizationId, WorkflowId = workflow.Id }
                        equals new { published.OrganizationId, published.WorkflowId }
                    where workflow.OrganizationId == organizationId && workflow.Id == trigger.WorkflowId
                        && workflow.Status == Active && published.PublishedAt != null
                    orderby published.VersionNumber descending
                    select published).FirstOrDefaultAsync(ct);
                var canSchedule = await Memberships.AnyAsync(row => row.OrganizationId == organizationId
                    && row.UserId == schedule.ActorId && row.Status == Active && (row.Role == Owner || row.Role == Administrator), ct);
                var activeOrganization = await Organizations.AnyAsync(row => row.Id == organizationId && row.Status == Active, ct);
                if (period is null || version is null || !canSchedule || !activeOrganization) outcome = "Ineligible";
                else if (!await CanQueueIntake(organizationId, ct)) outcome = "QueueCapacity";
                else if (!await db.Set<WorkflowExecution>().AnyAsync(row => row.OrganizationId == organizationId
                    && row.IdempotencyKey == operationKey, ct))
                {
                    var execution = new WorkflowExecution
                    {
                        Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowId = trigger.WorkflowId,
                        WorkflowVersionId = version.Id, TriggerType = "scheduled", Status = "Queued",
                        CorrelationId = Guid.NewGuid(), IdempotencyKey = operationKey
                    };
                    var reservation = await usage.ReserveWorkflow(execution, period.Id, period.EndsAt, period.MonthlyWorkflowExecutions, now, ct);
                    if (reservation is null) outcome = "NoAllowance";
                    else
                    {
                        EnqueueIntake(execution, schedule.Lead, schedule.ActorId, Hash(operationKey), now);
                        executionId = execution.Id;
                        outcome = "Queued";
                    }
                }
                else outcome = "AlreadyAdmitted";
            }
        }
        trigger.ConfigurationJson = JsonSerializer.Serialize(schedule with
        {
            NextRunAt = NextOccurrence(TimeZoneInfo.FindSystemTimeZoneById(schedule.Zone), schedule.LocalTime, now)
        });
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = schedule.ActorId, EntityId = trigger.Id,
            EntityType = nameof(WorkflowTrigger), Action = "LeadOpsScheduleOccurrence", CorrelationId = Guid.NewGuid(),
            MetadataJson = JsonSerializer.Serialize(new { occurrence, outcome, executionId })
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    internal static DateTimeOffset NextOccurrence(TimeZoneInfo zone, TimeOnly time, DateTimeOffset after, DateOnly? startDate = null)
    {
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(after, zone).DateTime);
        if (startDate is DateOnly first && first > date) date = first;
        for (var offset = 0; offset <= 2; offset++)
        {
            var local = date.AddDays(offset).ToDateTime(time);
            while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
            var utcOffset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
            var candidate = new DateTimeOffset(local, utcOffset).ToUniversalTime();
            if (candidate > after) return candidate;
        }

        throw new InvalidOperationException("No next daily occurrence could be calculated.");
    }

    private static string ScheduleKey(Guid scheduleId) => $"schedule:{scheduleId:N}:";
    private static ScheduleConfig ReadSchedule(WorkflowTrigger row) =>
        JsonSerializer.Deserialize<ScheduleConfig>(row.ConfigurationJson) ?? throw new InvalidOperationException("Missing schedule configuration.");

    private static object ScheduleView(WorkflowTrigger row, bool canManage)
    {
        var config = ReadSchedule(row);
        return new
        {
            row.Id, row.WorkflowId, row.IsActive, config.Name, config.Zone, config.LocalTime, config.MissedPolicy, config.OverlapPolicy, config.StartDate,
            Lead = canManage ? config.Lead : null,
            NextRunAt = row.IsActive ? (DateTimeOffset?)config.NextRunAt : null
        };
    }

    private sealed record ScheduleConfig(string Name, string Zone, TimeOnly LocalTime, string MissedPolicy, string OverlapPolicy,
        LeadInput Lead, Guid ActorId, DateTimeOffset NextRunAt, DateOnly? StartDate = null);
    public sealed record ScheduleRequest([Required, StringLength(160)] string Name, Guid WorkflowId,
        [Required, StringLength(100)] string TimeZone, [Required, StringLength(5)] string LocalTime,
        [Required, StringLength(12)] string MissedPolicy, [Required, StringLength(12)] string OverlapPolicy,
        [Required] LeadInput Lead, bool Active, DateOnly? StartDate = null);
}

