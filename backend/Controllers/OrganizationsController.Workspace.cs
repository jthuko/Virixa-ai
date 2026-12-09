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
    public async Task<IActionResult> LeadOpsOverview(Guid organizationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var leads = await db.Set<Lead>().CountAsync(row => row.OrganizationId == organizationId, ct);
        var workflows = await db.Set<Workflow>().CountAsync(row => row.OrganizationId == organizationId
            && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active, ct);
        var executions = await LeadOpsExecutions(organizationId).GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct);
        var pendingApprovals = await db.Set<ApprovalRequest>().CountAsync(row => row.OrganizationId == organizationId
            && row.Status == "Pending", ct);
        return Ok(new { leads, workflows, pendingApprovals, executions });
    }

    [HttpGet("{organizationId:guid}/leadops/integrations")]
    public async Task<IActionResult> LeadOpsIntegrations(Guid organizationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var ids = await db.Set<Workflow>().Where(row => row.OrganizationId == organizationId
                && row.WorkflowTemplateId == LeadOpsTemplateId && row.Status == Active).Select(row => row.Id).ToListAsync(ct);
        var privateDispatch = LeadOpsOrchestration.Configured(settings) && await db.Set<WorkflowVersion>().AnyAsync(row =>
            row.OrganizationId == organizationId && ids.Contains(row.WorkflowId)
            && row.PublishedAt != null && row.ConfigurationJson.Contains("\"UsePrivateOrchestration\":true"), ct);
        return Ok(new
        {
            webhook = ids.Any(workflow => !string.IsNullOrEmpty(settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflow:N}:webhook"])),
            websiteForm = ids.Any(workflow => !string.IsNullOrEmpty(settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflow:N}:website-form"])),
            privateDispatch,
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
}

