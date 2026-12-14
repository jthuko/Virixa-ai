using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    [HttpGet("{organizationId:guid}/leadops/overview")]
    public async Task<IActionResult> LeadOpsOverview(Guid organizationId, CancellationToken ct, int days = 0)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (days is not (0 or 7 or 30 or 90)) return BadRequest();
        var since = DateTimeOffset.UtcNow.AddDays(-days);
        var window = db.Set<Lead>().Where(row => row.OrganizationId == organizationId && (days == 0 || row.CreatedAt >= since));
        var leadTotals = await window.GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct);
        var recentLeads = await window.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(5)
            .Select(row => new { row.Id, row.FullName, row.Source, row.Status, row.CreatedAt }).ToListAsync(ct);
        var workflows = await db.Set<Workflow>().CountAsync(row => row.OrganizationId == organizationId
            && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active, ct);
        var executionWindow = LeadOpsExecutions(organizationId).Where(row => days == 0 || row.CreatedAt >= since);
        var executions = await executionWindow.GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct);
        var recentExecutions = await executionWindow.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(5)
            .Select(row => new { row.Id, row.Status, row.TriggerType, row.CreatedAt }).ToListAsync(ct);
        var canManage = role is Owner or Administrator;
        var actor = UserId;
        var limit = DateTimeOffset.UtcNow.AddHours(-24);
        var pendingApprovals = await db.Set<ApprovalRequest>().CountAsync(row => row.OrganizationId == organizationId
            && row.Status == "Pending" && row.RequestedAt > limit && (canManage || row.AssignedToUserId == actor), ct);
        return Ok(new { leads = leadTotals.Sum(row => row.Count), leadTotals, workflows, pendingApprovals, executions, recentLeads, recentExecutions });
    }

    [HttpGet("{organizationId:guid}/leadops/integrations")]
    public async Task<IActionResult> LeadOpsIntegrations(Guid organizationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var workflows = await db.Set<Workflow>().Where(row => row.OrganizationId == organizationId
                && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active).Select(row => new { row.Id, row.Name }).ToListAsync(ct);
        var ids = workflows.Select(item => item.Id).ToArray();
        var privateDispatch = LeadOpsOrchestration.Configured(settings) && await db.Set<WorkflowVersion>().AnyAsync(row =>
            row.OrganizationId == organizationId && ids.Contains(row.WorkflowId)
            && row.PublishedAt != null && !db.Set<WorkflowVersion>().Any(later => later.OrganizationId == row.OrganizationId
                && later.WorkflowId == row.WorkflowId && later.PublishedAt != null && later.VersionNumber > row.VersionNumber)
            && row.ConfigurationJson.Contains("\"UsePrivateOrchestration\":true"), ct);
        var configuredSources = workflows.SelectMany(workflow => new[] { "webhook", "website-form" }
            .Where(source => !string.IsNullOrEmpty(settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflow.Id:N}:{source}"]))
            .Select(source => new
            {
                workflow.Name, source,
                path = $"/api/organizations/{organizationId:D}/leadops/workflows/{workflow.Id:D}/intake/{source}"
            })).ToArray();
        var sourceActivity = await LeadOpsExecutions(organizationId).Where(row => row.TriggerType == "webhook" || row.TriggerType == "website-form")
            .GroupBy(row => row.TriggerType)
            .Select(rows => new
            {
                source = rows.Key,
                lastSuccess = rows.Where(row => row.Status == "Succeeded").Max(row => row.CompletedAt),
                lastFailure = rows.Where(row => row.Status == "Failed").Max(row => row.CompletedAt)
            }).ToListAsync(ct);
        return Ok(new
        {
            webhook = ids.Any(workflow => !string.IsNullOrEmpty(settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflow:N}:webhook"])),
            websiteForm = ids.Any(workflow => !string.IsNullOrEmpty(settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflow:N}:website-form"])),
            privateDispatch, configuredSources, sourceActivity,
            simulatedAi = ai is not null
        });
    }

    [HttpGet("{organizationId:guid}/settings")]
    public async Task<IActionResult> GetOrganizationSettings(Guid organizationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var result = await Organizations.Where(row => row.Id == organizationId)
            .Select(row => new { row.Name, row.TimeZone }).SingleAsync(ct);
        return Ok(result);
    }

    [HttpPatch("{organizationId:guid}/settings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeOrganizationSettings(Guid organizationId, UpdateOrganization request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        var name = request.Name.Trim();
        if (name.Length == 0) return BadRequest();
        string timeZone;
        try { timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone).Id; }
        catch (Exception error) when (error is TimeZoneNotFoundException or InvalidTimeZoneException) { return BadRequest("Invalid time zone."); }

        var organization = await Organizations.SingleAsync(row => row.Id == organizationId, ct);
        organization.Name = name;
        organization.TimeZone = timeZone;
        organization.UpdatedAt = DateTimeOffset.UtcNow;
        RecordAudit(organizationId, organizationId, "OrganizationSettingsUpdated", nameof(Organization));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(new { organization.Name, organization.TimeZone });
    }

    public sealed record UpdateOrganization([Required, StringLength(200)] string Name, [Required, StringLength(100)] string TimeZone);
    private const string OnboardingAction = "LeadOpsOnboardingUpdated";

    [HttpGet("{organizationId:guid}/leadops/onboarding")]
    public async Task<IActionResult> GetLeadOpsOnboarding(Guid organizationId, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        var json = await db.Set<AuditLog>().Where(item => item.OrganizationId == organizationId && item.Action == OnboardingAction)
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Select(item => item.MetadataJson).FirstOrDefaultAsync(ct);
        var progress = json is null ? null : System.Text.Json.JsonSerializer.Deserialize<OnboardingRequest>(json);
        var workflows = await db.Set<Workflow>().Where(row => row.OrganizationId == organizationId
            && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active)
            .OrderBy(row => row.Name).Select(row => new { row.Id, row.Name }).Take(100).ToListAsync(ct);
        var runs = await LeadOpsExecutions(organizationId).Where(row => row.Status == "Succeeded")
            .OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(30)
            .Select(row => new { row.Id, row.WorkflowId, row.CompletedAt }).ToListAsync(ct);
        var hasPaidEntitlement = await entitlements.FindCurrent(organizationId, DateTimeOffset.UtcNow, ct) is not null;
        return Ok(new { progress, workflows, runs, hasPaidEntitlement });
    }

    [HttpPut("{organizationId:guid}/leadops/onboarding")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLeadOpsOnboarding(Guid organizationId, OnboardingRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        if (request.Objective is not ("RespondFaster" or "Qualify" or "Assign" or "Track" or "Approve")
            || request.Source is not ("manual" or "website-form" or "webhook")) return BadRequest();
        if (request.WorkflowId is Guid id && !await db.Set<Workflow>().AnyAsync(row => row.OrganizationId == organizationId
            && row.Id == id && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active, ct)) return BadRequest();
        if (request.Completed)
        {
            if (await entitlements.FindCurrent(organizationId, DateTimeOffset.UtcNow, ct) is null)
                return StatusCode(StatusCodes.Status402PaymentRequired);
            if (request.WorkflowId is null || request.ExecutionId is null || !await LeadOpsExecutions(organizationId).AnyAsync(row =>
                row.Id == request.ExecutionId && row.WorkflowId == request.WorkflowId && row.Status == "Succeeded"
                && row.TriggerType == request.Source, ct))
                return Conflict("Complete a successful workflow run from the selected source before finishing setup.");
        }

        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = UserId, EntityId = organizationId, EntityType = nameof(Organization),
            Action = OnboardingAction, CorrelationId = Guid.NewGuid(),
            MetadataJson = System.Text.Json.JsonSerializer.Serialize(request)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    public sealed record OnboardingRequest([Required, StringLength(20)] string Objective, [Required, StringLength(20)] string Source,
        Guid? WorkflowId, Guid? ExecutionId, bool Completed);

}

