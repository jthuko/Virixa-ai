using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

[ApiController]
[Route("api/leadops/orchestration")]
public sealed class OrchestrationCallbacksController(AppDbContext db, UsageAccounting usage, IConfiguration settings) : ControllerBase
{
    [HttpPost("callback")]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Receive(Callback request, CancellationToken ct)
    {
        if (!LeadOpsOrchestration.Configured(settings)) return NotFound();
        var token = Request.Headers["X-Virixa-Callback"].ToString();
        if (token.Length != 64 || !token.All(Uri.IsHexDigit)) return Unauthorized();
        var expected = LeadOpsOrchestration.CallbackToken(settings["LeadOps:PrivateOrchestration:CallbackSecret"]!,
            request.OrganizationId, request.ExecutionId, request.CorrelationId);
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(token), Convert.FromHexString(expected))) return Unauthorized();
        if (request.Status is not ("Succeeded" or "Failed") || request.EventId == Guid.Empty
            || request.SentAt == default || (request.SentAt - DateTimeOffset.UtcNow).Duration() > TimeSpan.FromMinutes(5)) return BadRequest();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(request.OrganizationId, ct);
        var operation = LeadOpsOrchestration.Operation(request.ExecutionId);
        var message = await db.Set<OutboxMessage>().SingleOrDefaultAsync(row => row.OrganizationId == request.OrganizationId
            && row.MessageType == LeadOpsOrchestration.MessageType && row.CorrelationId == request.CorrelationId
            && row.OperationKey == operation, ct);
        if (message is null || message.Attempts == 0) return NotFound();

        var id = $"n8n:{request.ExecutionId:N}:{request.EventId:N}";
        if (await db.Set<WebhookEvent>().AnyAsync(row => row.OrganizationId == request.OrganizationId
                && row.Source == "PrivateN8n" && row.ExternalId == id, ct)) return NoContent();
        var execution = await db.Set<WorkflowExecution>().SingleAsync(row => row.OrganizationId == request.OrganizationId
            && row.Id == request.ExecutionId && row.CorrelationId == request.CorrelationId, ct);
        if (execution.Status is not ("Orchestrating" or "AwaitingOrchestrationCallback" or "OrchestrationUncertain")) return Conflict();
        var now = DateTimeOffset.UtcNow;
        LeadOpsOrchestration.MarkDone(message, execution, request.Status, request.Status == "Failed" ? "OrchestratorReportedFailure" : null, now);
        db.Add(new WebhookEvent
        {
            OrganizationId = request.OrganizationId, CorrelationId = request.CorrelationId, Source = "PrivateN8n",
            ExternalId = id, Status = "Processed"
        });
        db.Add(new AuditLog
        {
            OrganizationId = request.OrganizationId, EntityType = nameof(WorkflowExecution), EntityId = request.ExecutionId,
            CorrelationId = request.CorrelationId, Action = "LeadOpsOrchestrationCallbackReceived"
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    public sealed record Callback(Guid OrganizationId, Guid ExecutionId, Guid CorrelationId, Guid EventId,
        DateTimeOffset SentAt, string Status);
}

