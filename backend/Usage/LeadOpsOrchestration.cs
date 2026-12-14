using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

internal interface ILeadOpsOrchestrationProvider
{
    Task<DispatchOutcome> Dispatch(OrchestrationEnvelope envelope, CancellationToken ct);
}

internal enum DispatchOutcome { Accepted, Busy, Rejected, Uncertain }

internal sealed record OrchestrationEnvelope(Guid OrganizationId, Guid ExecutionId, Guid CorrelationId,
    string OperationKey, string CallbackUrl, string CallbackToken);

internal sealed class PrivateN8nProvider(IHttpClientFactory clients, IConfiguration configuration) : ILeadOpsOrchestrationProvider
{
    public async Task<DispatchOutcome> Dispatch(OrchestrationEnvelope envelope, CancellationToken ct)
    {
        var endpoint = new Uri(configuration["LeadOps:PrivateOrchestration:DispatchUrl"]!);
        var dispatchToken = configuration["LeadOps:PrivateOrchestration:DispatchToken"];
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(envelope) };
        request.Headers.Add("X-Virixa-Dispatch", dispatchToken);
        request.Headers.Add("Idempotency-Key", envelope.OperationKey);
        using var response = await clients.CreateClient("PrivateLeadOpsN8n").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.IsSuccessStatusCode) return DispatchOutcome.Accepted;
        if (response.StatusCode == HttpStatusCode.TooManyRequests) return DispatchOutcome.Busy;
        return response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            or HttpStatusCode.NotFound ? DispatchOutcome.Rejected : DispatchOutcome.Uncertain;
    }
}

internal sealed class LeadOpsOrchestration(IServiceScopeFactory scopes, IConfiguration settings,
    ILeadOpsOrchestrationProvider provider, ILogger<LeadOpsOrchestration> logger) : BackgroundService
{
    internal const string MessageType = "LeadOpsPrivateOrchestration";
    private readonly Guid workerId = Guid.NewGuid();

    internal static bool Configured(IConfiguration settings)
    {
        if (!settings.GetValue<bool>("LeadOps:PrivateOrchestration:Enabled")) return false;
        var token = settings["LeadOps:PrivateOrchestration:DispatchToken"];
        var secret = settings["LeadOps:PrivateOrchestration:CallbackSecret"];
        return token is { Length: >= 32 } && secret is { Length: >= 32 }
            && SafeEndpoint(settings["LeadOps:PrivateOrchestration:DispatchUrl"])
            && SafeEndpoint(settings["LeadOps:PrivateOrchestration:CallbackUrl"]);
    }

    private static bool SafeEndpoint(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && string.IsNullOrEmpty(uri.UserInfo) && (uri.Scheme == "https" || uri.IsLoopback && uri.Scheme == "http");

    internal static string Operation(Guid executionId) => $"leadops-orchestrate:{executionId:N}";

    internal static void Enqueue(AppDbContext db, WorkflowExecution execution, DateTimeOffset now)
    {
        execution.Status = "OrchestrationQueued";
        execution.CompletedAt = null;
        db.Add(new OutboxMessage
        {
            OrganizationId = execution.OrganizationId, MessageType = MessageType, CorrelationId = execution.CorrelationId,
            OperationKey = Operation(execution.Id), AvailableAt = now, PayloadJson = "{}"
        });
    }

    internal static string CallbackToken(string secret, Guid organizationId, Guid executionId, Guid correlationId) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),
            Encoding.ASCII.GetBytes($"{organizationId:N}:{executionId:N}:{correlationId:N}:{Operation(executionId)}")));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!settings.GetValue("LeadOps:WorkerEnabled", true)) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTimeOffset.UtcNow;
                var candidates = await db.Set<OutboxMessage>().AsNoTracking().Where(row => row.MessageType == MessageType
                        && row.DispatchedAt == null && row.AvailableAt <= now
                        && (row.LeaseOwnerId == null || row.LeaseExpiresAt <= now))
                    .OrderBy(row => row.AvailableAt).ThenBy(row => row.Id).Take(8).ToListAsync(stoppingToken);
                foreach (var candidate in candidates)
                {
                    var envelope = await Start(candidate, stoppingToken);
                    if (envelope is null) continue;
                    var result = DispatchOutcome.Uncertain;
                    try
                    {
                        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        timeout.CancelAfter(TimeSpan.FromSeconds(5));
                        result = await provider.Dispatch(envelope, timeout.Token);
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested
                        && error is HttpRequestException or OperationCanceledException)
                    {
                        logger.LogWarning("Private dispatch for {CorrelationId} had an uncertain outcome.", envelope.CorrelationId);
                    }
                    await Complete(candidate, envelope.ExecutionId, result, stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Private orchestration scan failed with {ErrorType}.", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<OrchestrationEnvelope?> Start(OutboxMessage candidate, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await scope.ServiceProvider.GetRequiredService<UsageAccounting>().LockOrganization(candidate.OrganizationId, ct);
        var row = await db.Set<OutboxMessage>().SingleAsync(item => item.OrganizationId == candidate.OrganizationId && item.Id == candidate.Id, ct);
        var now = DateTimeOffset.UtcNow;
        if (row.DispatchedAt is not null || row.AvailableAt > now || row.LeaseExpiresAt > now) return null;
        var execution = await db.Set<WorkflowExecution>().SingleAsync(item => item.OrganizationId == row.OrganizationId
            && item.CorrelationId == row.CorrelationId, ct);

        OrchestrationEnvelope? envelope = null;
        if (execution.Status is "Orchestrating" or "AwaitingOrchestrationCallback")
            MarkDone(row, execution, "OrchestrationUncertain", "CallbackOrDispatchTimeout", now);
        else if (execution.Status == "OrchestrationQueued")
        {
            await LeadOpsApprovalWork.LockClaims(db, ct);
            var activeLeases = LeadOpsApprovalWork.ActiveLeases(db, now);
            if (await activeLeases.CountAsync(ct) >= LeadOpsApprovalWork.GlobalConcurrency(settings)
                || await activeLeases.CountAsync(item => item.OrganizationId == row.OrganizationId, ct)
                    >= LeadOpsApprovalWork.OrganizationConcurrency(settings))
                return null;
            var current = await scope.ServiceProvider.GetRequiredService<PaidEntitlements>().FindCurrent(row.OrganizationId, now, ct);
            var authorized = await (from approval in db.Set<ApprovalRequest>()
                join member in db.Set<OrganizationMember>() on new { approval.OrganizationId, ActorId = approval.ResolvedByUserId }
                    equals new { member.OrganizationId, ActorId = (Guid?)member.UserId }
                where approval.OrganizationId == row.OrganizationId && approval.WorkflowExecutionId == execution.Id
                    && approval.Status == "Approved" && member.Status == "Active"
                    && (member.Role == "Owner" || member.Role == "Administrator" || approval.AssignedToUserId == member.UserId)
                select approval.Id).AnyAsync(ct);
            var active = await db.Set<Organization>().AnyAsync(item => item.Id == row.OrganizationId && item.Status == "Active", ct)
                && await db.Set<Workflow>().AnyAsync(item => item.Id == execution.WorkflowId
                    && item.OrganizationId == row.OrganizationId && item.Status == "Active", ct);
            if (current is null || !authorized || !active)
                MarkDone(row, execution, "Failed", "OrchestrationEligibilityChanged", now);
            else
            {
                row.Attempts++;
                row.LeaseOwnerId = workerId;
                row.LeaseExpiresAt = now.AddSeconds(15);
                execution.Status = "Orchestrating";
                envelope = new(row.OrganizationId, execution.Id, execution.CorrelationId, row.OperationKey,
                    settings["LeadOps:PrivateOrchestration:CallbackUrl"]!,
                    CallbackToken(settings["LeadOps:PrivateOrchestration:CallbackSecret"]!, row.OrganizationId, execution.Id, execution.CorrelationId));
            }
        }
        else row.DispatchedAt = now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return envelope;
    }

    private async Task Complete(OutboxMessage candidate, Guid id, DispatchOutcome outcome, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await scope.ServiceProvider.GetRequiredService<UsageAccounting>().LockOrganization(candidate.OrganizationId, ct);
        var now = DateTimeOffset.UtcNow;
        var row = await db.Set<OutboxMessage>().SingleAsync(item => item.OrganizationId == candidate.OrganizationId && item.Id == candidate.Id, ct);
        if (row.LeaseOwnerId != workerId || row.LeaseExpiresAt <= now || row.DispatchedAt is not null) return;
        var execution = await db.Set<WorkflowExecution>().SingleAsync(item => item.OrganizationId == row.OrganizationId && item.Id == id, ct);
        if (outcome == DispatchOutcome.Accepted)
        {
            execution.Status = "AwaitingOrchestrationCallback";
            row.AvailableAt = now.AddSeconds(30);
        }
        else if (outcome == DispatchOutcome.Busy && row.Attempts < 3)
        {
            execution.Status = "OrchestrationQueued";
            var backoff = Math.Clamp(settings.GetValue("LeadOps:PrivateOrchestration:RetryBaseSeconds", 2), 1, 30);
            row.AvailableAt = now.AddSeconds(backoff << (row.Attempts - 1));
        }
        else if (outcome == DispatchOutcome.Uncertain)
            MarkDone(row, execution, "OrchestrationUncertain", "DispatchOutcomeUnknown", now);
        else
            MarkDone(row, execution, "Failed", "DispatchRejected", now);

        row.LeaseOwnerId = null;
        row.LeaseExpiresAt = null;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    internal static void MarkDone(OutboxMessage row, WorkflowExecution execution, string status, string? error, DateTimeOffset now)
    {
        row.DispatchedAt = now;
        row.LeaseOwnerId = null;
        row.LeaseExpiresAt = null;
        execution.Status = status;
        execution.ErrorMessage = error;
        execution.CompletedAt = now;
    }
}

