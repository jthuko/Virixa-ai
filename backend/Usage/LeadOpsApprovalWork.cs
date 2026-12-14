using System.Diagnostics.Metrics;
using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Controllers;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

internal sealed class LeadOpsApprovalWork(
    IServiceScopeFactory scopes, IConfiguration configuration, ILogger<LeadOpsApprovalWork> logger) : BackgroundService
{
    private const string MessageType = "LeadOpsFinalizeApproval";
    private const string Active = "Active";
    private static readonly Meter Metrics = new("Virixa.LeadOps.Queue");
    private static readonly Histogram<int> QueueDepth = Metrics.CreateHistogram<int>("virixa.leadops.queue.depth", "{item}");
    private static readonly Histogram<double> QueueWait = Metrics.CreateHistogram<double>("virixa.leadops.queue.wait", "s");
    private readonly Guid workerId = Guid.NewGuid();
    private int TimeoutSeconds => Math.Clamp(configuration.GetValue("LeadOps:WorkerTimeoutSeconds", 20), 1, 120);
    private int LeaseSeconds => Math.Clamp(configuration.GetValue("LeadOps:WorkerLeaseSeconds", 40), TimeoutSeconds + 5, 600);

    internal static void Enqueue(AppDbContext db, ApprovalRequest approval, WorkflowExecution execution, Guid actor,
        string reason, DateTimeOffset now)
    {
        approval.Status = "Approved";
        approval.ResolvedAt = now;
        approval.ResolvedByUserId = actor;
        approval.DecisionReason = reason;
        execution.Status = "Queued";
        db.Add(new OutboxMessage
        {
            OrganizationId = approval.OrganizationId, MessageType = MessageType,
            OperationKey = "leadops-finalize:" + approval.Id.ToString("N"), CorrelationId = execution.CorrelationId,
            PayloadJson = JsonSerializer.Serialize(approval.Id), AvailableAt = now
        });
        db.Add(new AuditLog
        {
            OrganizationId = approval.OrganizationId, UserId = actor, EntityId = approval.Id,
            EntityType = nameof(ApprovalRequest), Action = "LeadOpsApprovalApproved", CorrelationId = execution.CorrelationId
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("LeadOps:WorkerEnabled", true)) return;
        var concurrency = Math.Clamp(configuration.GetValue("LeadOps:WorkerConcurrency", 2), 1, 16);
        var scanFailures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var candidates = await Claim(concurrency, stoppingToken);
                await Task.WhenAll(candidates.Select(item => Process(item, stoppingToken)));
                scanFailures = 0;
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                scanFailures = Math.Min(6, scanFailures + 1);
                logger.LogWarning("LeadOps outbox scan failed with {ErrorType}.", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(Math.Min(60, 1 << scanFailures)), stoppingToken);
        }
    }

    internal static Task LockClaims(AppDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'Virixa:LeadOps:Claim',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            IF @result < 0 THROW 51002, 'LeadOps claim lock unavailable', 1;
            """, ct);

    internal static IQueryable<OutboxMessage> OpenWork(AppDbContext db) => db.Set<OutboxMessage>().Where(item =>
        item.DispatchedAt == null && (item.MessageType == MessageType || item.MessageType == OrganizationsController.QueuedIntakeMessage
            || item.MessageType == LeadOpsOrchestration.MessageType));

    internal static IQueryable<OutboxMessage> ActiveLeases(AppDbContext db, DateTimeOffset now) =>
        OpenWork(db).Where(item => item.LeaseOwnerId != null && item.LeaseExpiresAt > now);

    internal static int GlobalConcurrency(IConfiguration settings) =>
        Math.Clamp(settings.GetValue("LeadOps:GlobalWorkerConcurrency", 16), 1, 128);

    internal static int OrganizationConcurrency(IConfiguration settings) =>
        Math.Clamp(settings.GetValue("LeadOps:OrganizationWorkerConcurrency", 1), 1, GlobalConcurrency(settings));

    private async Task<List<OutboxMessage>> Claim(int localLimit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await LockClaims(db, ct);
        var now = DateTimeOffset.UtcNow;
        var open = OpenWork(db);
        QueueDepth.Record(await open.CountAsync(ct));
        var active = ActiveLeases(db, now);
        var globalLimit = GlobalConcurrency(configuration);
        var tenantLimit = OrganizationConcurrency(configuration);
        var available = Math.Min(localLimit, globalLimit - await active.CountAsync(ct));
        if (available <= 0) return [];
        var due = open.Where(item => item.MessageType != LeadOpsOrchestration.MessageType && item.AvailableAt <= now
            && (item.LeaseOwnerId == null || item.LeaseExpiresAt <= now)
            && active.Count(leased => leased.OrganizationId == item.OrganizationId) < tenantLimit);
        var batch = await due.Where(candidate => candidate.Id == due
                .Where(item => item.OrganizationId == candidate.OrganizationId)
                .OrderBy(item => item.AvailableAt).ThenBy(item => item.Id).Select(item => item.Id).First())
            .OrderBy(item => item.AvailableAt).ThenBy(item => item.Id).Take(available).ToListAsync(ct);
        foreach (var item in batch)
        {
            QueueWait.Record(Math.Max(0, (now - item.AvailableAt).TotalSeconds));
            item.LeaseOwnerId = workerId;
            item.LeaseExpiresAt = now.AddSeconds(LeaseSeconds);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return batch;
    }

    private async Task<OutboxMessage?> RenewIfNeeded(OutboxMessage candidate, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        if (candidate.LeaseExpiresAt > now.AddSeconds(TimeoutSeconds + 2)) return candidate;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var owned = db.Set<OutboxMessage>().Where(row => row.Id == candidate.Id && row.LeaseOwnerId == workerId
            && row.LeaseExpiresAt > now && row.DispatchedAt == null);
        var expires = now.AddSeconds(LeaseSeconds);
        if (await owned.ExecuteUpdateAsync(update => update.SetProperty(row => row.LeaseExpiresAt, expires), ct) != 1)
            return null;
        return await owned.AsNoTracking().SingleOrDefaultAsync(ct);
    }

    private async Task Process(OutboxMessage candidate, CancellationToken stoppingToken)
    {
        var lease = await RenewIfNeeded(candidate, stoppingToken);
        if (lease is null) return;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        try
        {
            await Apply(lease, null, timeout.Token);
        }
        catch (Exception error) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("LeadOps outbox item {MessageId} encountered {ErrorType}.", candidate.Id, error.GetType().Name);
            var failure = timeout.IsCancellationRequested ? "ExecutionTimeout" : "ExecutionError";
            await Apply(lease, failure, stoppingToken);
        }
    }

    private async Task Apply(OutboxMessage candidate, string? failure, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var usage = scope.ServiceProvider.GetRequiredService<UsageAccounting>();
        var entitlements = scope.ServiceProvider.GetRequiredService<PaidEntitlements>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await usage.LockOrganization(candidate.OrganizationId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var message = await db.Set<OutboxMessage>().SingleOrDefaultAsync(item =>
            item.OrganizationId == candidate.OrganizationId && item.Id == candidate.Id && item.LeaseOwnerId == workerId && item.LeaseExpiresAt > now &&
            (item.MessageType == MessageType || item.MessageType == OrganizationsController.QueuedIntakeMessage) && item.DispatchedAt == null && item.AvailableAt <= now, cancellationToken);
        if (message is null || !message.Revision.SequenceEqual(candidate.Revision)) return;

        if (message.MessageType == OrganizationsController.QueuedIntakeMessage)
        {
            message.Attempts++;
            var controller = ActivatorUtilities.CreateInstance<OrganizationsController>(scope.ServiceProvider);
            await controller.RunQueuedIntake(message, failure, MaxAttempts, now, cancellationToken);
            if (message.DispatchedAt is null)
            {
                message.AvailableAt = NextAttempt(message, now);
                var executionId = Guid.TryParse(message.OperationKey["leadops-intake:".Length..], out var parsed) ? parsed : (Guid?)null;
                RecordAttempt(db, message, executionId, "LeadOpsIntakeRetryScheduled", failure, now);
            }
            EnsureLeaseCurrent(message);
            ReleaseLease(message);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var approval = Guid.TryParse(message.OperationKey.Split(':').Last(), out var approvalId)
            ? await db.Set<ApprovalRequest>().SingleOrDefaultAsync(item => item.OrganizationId == message.OrganizationId
                && item.Id == approvalId, cancellationToken)
            : null;
        var execution = approval is null ? null : await db.Set<WorkflowExecution>().SingleOrDefaultAsync(item =>
            item.OrganizationId == message.OrganizationId && item.Id == approval.WorkflowExecutionId
            && item.CorrelationId == message.CorrelationId, cancellationToken);
        message.Attempts++;
        if (approval is null || execution is null)
        {
            message.DispatchedAt = now;
            RecordAttempt(db, message, null, "LeadOpsFinalizationFailed", "InvalidWorkReference", now);
        }
        else if (approval.Status != "Approved" || execution.Status is not ("Queued" or "RetryScheduled"))
        {
            message.DispatchedAt = now;
        }
        else if (failure is not null && message.Attempts < MaxAttempts)
        {
            execution.Status = "RetryScheduled";
            message.AvailableAt = NextAttempt(message, now);
            RecordAttempt(db, message, execution.Id, "LeadOpsFinalizationRetryScheduled", failure, now);
        }
        else
        {
            if (failure is null && !await CanFinalize(db, entitlements, approval, execution, now, cancellationToken))
                failure = "EligibilityChanged";
            await Finalize(db, approval, execution, failure, now, cancellationToken);
            message.DispatchedAt = now;
            RecordAttempt(db, message, execution.Id,
                failure is null ? "LeadOpsFinalizationSucceeded" : "LeadOpsFinalizationFailed", failure, now);
        }
        EnsureLeaseCurrent(message);
        ReleaseLease(message);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void EnsureLeaseCurrent(OutboxMessage message)
    {
        if (message.LeaseExpiresAt <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException("The LeadOps work lease expired before commit.");
    }

    private static void ReleaseLease(OutboxMessage message)
    {
        message.LeaseOwnerId = null;
        message.LeaseExpiresAt = null;
    }

    private int MaxAttempts => Math.Clamp(configuration.GetValue("LeadOps:WorkerMaxAttempts", 4), 1, 10);

    private DateTimeOffset NextAttempt(OutboxMessage message, DateTimeOffset now)
    {
        var baseSeconds = Math.Clamp(configuration.GetValue("LeadOps:RetryBaseSeconds", 2), 1, 60);
        return now.AddSeconds(Math.Min(900, baseSeconds * Math.Pow(2, message.Attempts - 1)));
    }

    private static void RecordAttempt(AppDbContext db, OutboxMessage message, Guid? executionId,
        string action, string? reason, DateTimeOffset now) =>
        db.Add(new AuditLog
        {
            OrganizationId = message.OrganizationId, EntityId = executionId, EntityType = nameof(WorkflowExecution),
            Action = action, CorrelationId = message.CorrelationId, CreatedAt = now,
            MetadataJson = JsonSerializer.Serialize(new
            {
                attempt = message.Attempts, reason,
                nextAttemptAt = message.DispatchedAt is null ? (DateTimeOffset?)message.AvailableAt : null
            })
        });

    private static async Task<bool> CanFinalize(AppDbContext db, PaidEntitlements entitlements, ApprovalRequest approval,
        WorkflowExecution execution, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await entitlements.FindCurrent(execution.OrganizationId, now, cancellationToken) is null
            || !await db.Set<Organization>().AnyAsync(item => item.Id == execution.OrganizationId && item.Status == Active, cancellationToken))
            return false;
        if (!await db.Set<Workflow>().AnyAsync(item => item.OrganizationId == execution.OrganizationId &&
                item.Id == execution.WorkflowId && item.Status == Active, cancellationToken)) return false;
        return await db.Set<OrganizationMember>().AnyAsync(member => member.OrganizationId == execution.OrganizationId &&
            member.UserId == approval.ResolvedByUserId && member.Status == Active &&
            (member.Role == "Owner" || member.Role == "Administrator" || member.UserId == approval.AssignedToUserId), cancellationToken);
    }

    internal static async Task Cancel(AppDbContext db, ApprovalRequest approval, WorkflowExecution execution,
        Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        await Finalize(db, approval, execution, "CancelledByOperator", now, ct, cancelled: true);
        var key = "leadops-finalize:" + approval.Id.ToString("N");
        var message = await db.Set<OutboxMessage>().SingleOrDefaultAsync(row => row.OrganizationId == execution.OrganizationId
            && row.OperationKey == key && row.DispatchedAt == null, ct);
        if (message is not null)
        {
            message.DispatchedAt = now;
            ReleaseLease(message);
        }
        db.Add(new AuditLog
        {
            OrganizationId = execution.OrganizationId, UserId = actor, EntityId = execution.Id,
            EntityType = nameof(WorkflowExecution), Action = "LeadOpsFinalizationCancelled",
            CorrelationId = execution.CorrelationId, CreatedAt = now
        });
    }

    private static async Task Finalize(AppDbContext db, ApprovalRequest approval, WorkflowExecution execution,
        string? failure, DateTimeOffset now, CancellationToken cancellationToken, bool cancelled = false)
    {
        var eligible = failure is null;
        var step = await db.Set<WorkflowStepExecution>().SingleAsync(item => item.OrganizationId == execution.OrganizationId &&
            item.WorkflowExecutionId == execution.Id && item.Id == approval.WorkflowStepExecutionId, cancellationToken);
        var lead = await (from activity in db.Set<LeadActivity>()
            join item in db.Set<Lead>() on new { activity.OrganizationId, activity.LeadId }
                equals new { item.OrganizationId, LeadId = item.Id }
            where activity.OrganizationId == execution.OrganizationId && activity.WorkflowExecutionId == execution.Id
                && activity.ActivityType == "ApprovalRequested"
            select item).OrderBy(item => item.Id).FirstOrDefaultAsync(cancellationToken);

        execution.Status = cancelled ? "Cancelled" : eligible ? "Succeeded" : "Failed";
        execution.CompletedAt = now;
        step.Status = execution.Status;
        step.CompletedAt = now;
        if (lead is null)
        {
            if (eligible) throw new InvalidOperationException("Approval lead is missing.");
            execution.ErrorMessage = failure;
            step.ErrorMessage = failure;
            return;
        }
        lead.UpdatedAt = now;
        if (eligible)
        {
            step.StartedAt = now;
            var json = await db.Set<WorkflowVersion>().Where(version => version.OrganizationId == execution.OrganizationId &&
                version.Id == execution.WorkflowVersionId).Select(version => version.ConfigurationJson).SingleAsync(cancellationToken);
            var config = JsonSerializer.Deserialize<OrganizationsController.PublishLeadOpsRequest>(json)!;
            if (lead.AssignedToUserId is Guid assigned && !await db.Set<OrganizationMember>().AnyAsync(member =>
                member.OrganizationId == execution.OrganizationId && member.UserId == assigned && member.Status == Active,
                cancellationToken)) lead.AssignedToUserId = null;
            lead.Status = lead.AssignedToUserId.HasValue ? "Assigned" :
                lead.QualificationScore >= config.QualificationThreshold ? "Qualified" : "NeedsReview";
            if (config.UsePrivateOrchestration) LeadOpsOrchestration.Enqueue(db, execution, now);
        }
        else
        {
            lead.Status = cancelled ? "Cancelled" : "NeedsReview";
            execution.ErrorMessage = failure;
            step.ErrorMessage = failure;
        }
        db.Add(new LeadActivity
        {
            OrganizationId = execution.OrganizationId, LeadId = lead.Id, WorkflowExecutionId = execution.Id,
            ActivityType = cancelled ? "FinalizationCancelled" : eligible ? "ApprovalApproved" : "FinalizationFailed",
            Description = cancelled ? "Approved lead finalization was cancelled." :
                eligible ? "Approved lead finalization completed." : "Approved lead finalization did not complete."
        });
    }
}

