using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    private static readonly TimeSpan ApprovalLifetime = TimeSpan.FromHours(24);

    [HttpGet("{organizationId:guid}/leadops/approvals")]
    public async Task<IActionResult> ListLeadOpsApprovals(Guid organizationId, CancellationToken cancellationToken)
    {
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();
        var actor = UserId;
        var leadOps = LeadOpsExecutions(organizationId);
        var approvals = db.Set<ApprovalRequest>().AsNoTracking()
            .Where(item => item.OrganizationId == organizationId
                && leadOps.Any(execution => execution.Id == item.WorkflowExecutionId));
        if (role is not (Owner or Administrator))
            approvals = approvals.Where(item => item.AssignedToUserId == actor);

        var recent = await approvals.OrderByDescending(item => item.RequestedAt).ThenBy(item => item.Id).Take(100)
            .Select(item => new { item.Id, item.WorkflowExecutionId, item.Status, item.AssignedToUserId,
                item.RequestedAt, item.ResolvedAt, item.DecisionReason, item.ResolvedByUserId,
                Lead = db.Set<LeadActivity>().Where(activity => activity.OrganizationId == organizationId
                    && activity.WorkflowExecutionId == item.WorkflowExecutionId && activity.ActivityType == "ApprovalRequested")
                    .Join(db.Set<Lead>(), activity => new { activity.OrganizationId, activity.LeadId },
                        lead => new { lead.OrganizationId, LeadId = lead.Id }, (_, lead) => new { lead.Id, lead.FullName })
                    .FirstOrDefault(),
                Execution = leadOps.Where(run => run.Id == item.WorkflowExecutionId).Select(run => new
                {
                    run.Status,
                    WorkflowName = db.Set<Workflow>().Where(row => row.OrganizationId == organizationId && row.Id == run.WorkflowId)
                        .Select(row => row.Name).Single()
                }).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return Ok(recent.Select(item => new
        {
            item.Id, item.WorkflowExecutionId, item.AssignedToUserId, item.RequestedAt, item.ResolvedAt, item.Lead, item.Execution,
            Status = item.Status == "Pending" && item.RequestedAt.Add(ApprovalLifetime) <= now ? "Expired" : item.Status,
            item.DecisionReason, item.ResolvedByUserId, ExpiresAt = item.RequestedAt.Add(ApprovalLifetime)
        }));
    }

    [HttpPost("{organizationId:guid}/leadops/approvals/{approvalId:guid}/decision")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideLeadOpsApproval(Guid organizationId, Guid approvalId, ApprovalDecision request,
        CancellationToken cancellationToken)
    {
        if (request.Decision is not ("Approved" or "Rejected") || string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest("An approval or rejection and a decision reason are required.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await usage.LockOrganization(organizationId, cancellationToken);
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();

        var leadOps = LeadOpsExecutions(organizationId);
        var approval = await db.Set<ApprovalRequest>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId
            && item.Id == approvalId && leadOps.Any(execution => execution.Id == item.WorkflowExecutionId),
            cancellationToken);
        if (approval is null) return NotFound();
        var actor = UserId;
        if (role is not (Owner or Administrator) && approval.AssignedToUserId != actor) return Forbid();

        var reason = request.Reason.Trim();
        if (approval.Status != "Pending")
            return approval.Status == request.Decision && approval.ResolvedByUserId == actor && approval.DecisionReason == reason
                ? NoContent() : Conflict("This approval already has a final decision.");

        var now = DateTimeOffset.UtcNow;
        if (approval.RequestedAt.Add(ApprovalLifetime) <= now)
        {
            await CompleteApproval(approval, "Expired", null, "Approval expired.", now, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Conflict("This approval has expired.");
        }

        if (request.Decision == "Approved")
        {
            if (await entitlements.FindCurrent(organizationId, now, cancellationToken) is null)
                return StatusCode(StatusCodes.Status402PaymentRequired);
            if (!await db.Set<Workflow>().AnyAsync(workflow => workflow.OrganizationId == organizationId && workflow.Status == Active
                    && leadOps.Any(execution =>
                        execution.Id == approval.WorkflowExecutionId && execution.WorkflowId == workflow.Id), cancellationToken))
                return Conflict("The workflow is no longer active.");
        }

        if (request.Decision == "Approved")
        {
            var execution = await db.Set<WorkflowExecution>().SingleAsync(item => item.OrganizationId == organizationId
                && item.Id == approval.WorkflowExecutionId, cancellationToken);
            LeadOpsApprovalWork.Enqueue(db, approval, execution, actor, reason, now);
        }
        else
        {
            await CompleteApproval(approval, request.Decision, actor, reason, now, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{organizationId:guid}/leadops/executions/{executionId:guid}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelLeadOpsExecution(Guid organizationId, Guid executionId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await usage.LockOrganization(organizationId, cancellationToken);
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        var execution = await LeadOpsExecutions(organizationId).AsTracking()
            .SingleOrDefaultAsync(item => item.Id == executionId, cancellationToken);
        if (execution is null) return NotFound();
        if (execution.Status == "Cancelled") return NoContent();

        var approval = await db.Set<ApprovalRequest>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId
            && item.WorkflowExecutionId == executionId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (approval?.Status == "Pending")
            await CompleteApproval(approval, "Cancelled", UserId, "Execution cancelled by an authorized operator.", now, cancellationToken);
        else if (approval?.Status == "Approved" && execution.Status is "Queued" or "RetryScheduled")
            await LeadOpsApprovalWork.Cancel(db, approval, execution, UserId, now, cancellationToken);
        else if (execution.Status == "OrchestrationQueued")
        {
            var key = LeadOpsOrchestration.Operation(execution.Id);
            var dispatch = await db.Set<OutboxMessage>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId
                && item.OperationKey == key && item.MessageType == LeadOpsOrchestration.MessageType
                && item.DispatchedAt == null && item.LeaseOwnerId == null, cancellationToken);
            if (dispatch is null) return Conflict("The dispatch is no longer waiting to start.");

            LeadOpsOrchestration.MarkDone(dispatch, execution, "Cancelled", null, now);
            db.Add(new AuditLog
            {
                OrganizationId = organizationId, UserId = UserId, EntityId = execution.Id, EntityType = nameof(WorkflowExecution),
                CorrelationId = execution.CorrelationId, Action = "LeadOpsOrchestrationCancelled"
            });
        }
        else if (execution.Status is not ("Queued" or "RetryScheduled") ||
            !await CancelQueuedIntake(execution, UserId, now, cancellationToken))
            return Conflict("The execution cannot be cancelled in its current state.");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private async Task CompleteApproval(ApprovalRequest approval, string decision, Guid? actorId, string reason,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var execution = await db.Set<WorkflowExecution>().SingleAsync(item => item.OrganizationId == approval.OrganizationId
            && item.Id == approval.WorkflowExecutionId, cancellationToken);
        if (execution.Status != "AwaitingApproval")
            throw new InvalidOperationException("Execution no longer expects an approval.");

        var step = await db.Set<WorkflowStepExecution>().SingleAsync(item => item.OrganizationId == approval.OrganizationId
            && item.WorkflowExecutionId == execution.Id && item.Id == approval.WorkflowStepExecutionId, cancellationToken);
        var lead = await (from activity in db.Set<LeadActivity>()
            join item in db.Set<Lead>() on new { activity.OrganizationId, activity.LeadId }
                equals new { item.OrganizationId, LeadId = item.Id }
            where activity.OrganizationId == approval.OrganizationId && activity.WorkflowExecutionId == execution.Id
                && activity.ActivityType == "ApprovalRequested"
            select item).SingleAsync(cancellationToken);

        approval.Status = decision;
        approval.ResolvedAt = now;
        approval.ResolvedByUserId = actorId;
        approval.DecisionReason = reason;

        step.Status = decision;
        step.CompletedAt = now;
        execution.Status = decision;
        execution.CompletedAt = now;
        lead.UpdatedAt = now;
        lead.Status = decision;

        db.Add(new LeadActivity
        {
            OrganizationId = approval.OrganizationId, LeadId = lead.Id, WorkflowExecutionId = execution.Id,
            ActivityType = "Approval" + decision, Description = "Approval " + decision.ToLowerInvariant() + "."
        });
        db.Add(new AuditLog
        {
            OrganizationId = approval.OrganizationId, UserId = actorId, EntityId = approval.Id,
            EntityType = nameof(ApprovalRequest), Action = "LeadOpsApproval" + decision, CorrelationId = execution.CorrelationId,
            MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { decision })
        });
    }

    public sealed record ApprovalDecision([Required] string Decision, [Required, StringLength(1000)] string Reason);
}

