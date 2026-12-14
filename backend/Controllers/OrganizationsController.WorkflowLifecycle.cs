using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    private const string DraftSaved = "LeadOpsWorkflowDraftSaved";
    private const string DraftPublished = "LeadOpsWorkflowDraftPublished";

    [HttpGet("{organizationId:guid}/leadops/workflows/draft")]
    public async Task<IActionResult> GetLeadOpsDraft(Guid organizationId, Guid? workflowId, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        var entityId = workflowId ?? organizationId;
        var entry = await db.Set<AuditLog>().Where(row => row.OrganizationId == organizationId && row.EntityId == entityId
                && (row.Action == DraftSaved || row.Action == DraftPublished))
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .Select(row => new { row.Action, row.MetadataJson }).FirstOrDefaultAsync(ct);
        return Ok(new { draft = entry?.Action == DraftSaved
            ? JsonSerializer.Deserialize<PublishLeadOpsRequest>(entry.MetadataJson!) : null });
    }

    [HttpPut("{organizationId:guid}/leadops/workflows/draft")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLeadOpsDraft(Guid organizationId, PublishLeadOpsRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        if (!IsValidConfiguration(request)) return BadRequest("Check your rule configuration.");
        if (request.WorkflowId is Guid id && !await db.Set<Workflow>().AnyAsync(row => row.OrganizationId == organizationId
            && row.Id == id && row.WorkflowTemplateId == LeadOpsTemplateId, ct)) return NotFound();
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, EntityId = request.WorkflowId ?? organizationId, UserId = UserId, EntityType = nameof(Workflow),
            Action = DraftSaved, CorrelationId = Guid.NewGuid(), MetadataJson = JsonSerializer.Serialize(request)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPut("{organizationId:guid}/leadops/workflows/{workflowId:guid}/activation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetWorkflowActivation(Guid organizationId, Guid workflowId, WorkflowActivation request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        var workflow = await db.Set<Workflow>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId
            && row.Id == workflowId && row.WorkflowTemplateId == LeadOpsTemplateId, ct);
        if (workflow is null) return NotFound();
        if (workflow.Status is not (Active or "Paused")) return Conflict();
        var status = request.Active ? Active : "Paused";
        if (workflow.Status == status) return NoContent();
        if (request.Active)
        {
            var period = await entitlements.FindCurrent(organizationId, DateTimeOffset.UtcNow, ct);
            if (period is null) return StatusCode(StatusCodes.Status402PaymentRequired);
            if (await db.Set<Workflow>().CountAsync(row => row.OrganizationId == organizationId && row.Status == Active, ct)
                >= period.MaxActiveWorkflows) return Conflict("Active workflow allowance is exhausted.");
        }

        workflow.Status = status;
        workflow.UpdatedAt = DateTimeOffset.UtcNow;
        RecordAudit(organizationId, workflow.Id, request.Active ? "LeadOpsWorkflowResumed" : "LeadOpsWorkflowPaused", nameof(Workflow));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    public sealed record WorkflowActivation(bool Active);
}
