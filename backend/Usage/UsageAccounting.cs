using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

public sealed class UsageAccounting(AppDbContext db, IConfiguration configuration)
{
    public const string WorkflowMetric = "WorkflowExecutions";
    public const string CreditMetric = "AiCredits";
    private const string Held = "Held";
    private const string InFlight = "InFlight";
    private const string Uncertain = "Uncertain";
    private static readonly string[] OpenStates = [Held, InFlight, Uncertain];

    public Task LockOrganization(Guid organizationId, CancellationToken cancellationToken) =>
        Lock($"Virixa:LeadOps:{organizationId:N}", cancellationToken);

    internal Task LockPlatformUsage(CancellationToken cancellationToken) =>
        Lock("Virixa:PlatformUsage", cancellationToken);

    public async Task<UsageReservation?> ReserveWorkflow(WorkflowExecution execution, Guid billingPeriodId,
        DateTimeOffset billingPeriodEnd, int allowance, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await LockOrganization(execution.OrganizationId, cancellationToken);
        await LockPlatformUsage(cancellationToken);
        var existing = await Find(execution.OrganizationId, "workflow:" + execution.Id.ToString("N"), cancellationToken);
        if (existing is not null)
            return existing.BillingPeriodId == billingPeriodId && existing.WorkflowExecutionId == execution.Id ? existing : null;

        var dailyLimit = configuration.GetValue<int>("Usage:PlatformDailyWorkflowLimit");
        if (allowance <= 0 || dailyLimit <= 0 || billingPeriodEnd <= now) return null;

        var counter = await Counter(execution.OrganizationId, billingPeriodId, WorkflowMetric, cancellationToken);
        if (counter.Consumed + counter.Reserved + 1 > allowance) return null;

        var utcDay = UtcDay(now);
        var platform = await db.Set<UsageReservation>()
            .SumAsync(hold => OpenStates.Contains(hold.Status) ? (long)hold.ReservedWorkflowUnits
                : hold.ResolvedAt >= utcDay ? (long)hold.ConsumedWorkflowUnits : 0, cancellationToken);
        if (platform >= dailyLimit) return null;

        var reservation = NewReservation(execution, billingPeriodId, "workflow:" + execution.Id.ToString("N"),
            Earlier(billingPeriodEnd, now.AddMinutes(15)), now);
        reservation.ReservedWorkflowUnits = 1;
        counter.Reserved += 1;
        db.Add(reservation);
        if (db.Entry(execution).State == EntityState.Detached) db.Add(execution);
        Audit(execution, reservation, "UsageReserved");
        await db.SaveChangesAsync(cancellationToken);
        return reservation;
    }

    // Call inside the admission transaction after revalidating current paid entitlement and the admitted execution.
    public async Task<UsageReservation?> ReserveCredits(WorkflowExecution execution, Guid billingPeriodId,
        DateTimeOffset billingPeriodEnd, decimal creditAllowance, decimal credits, decimal costUsd,
        string operationKey, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (credits <= 0 || credits != decimal.Round(credits, 6) || costUsd < 0 || costUsd != decimal.Round(costUsd, 8)
            || string.IsNullOrWhiteSpace(operationKey) || operationKey.Length > 120 || billingPeriodEnd <= now)
            return null;

        await LockOrganization(execution.OrganizationId, cancellationToken);
        await LockPlatformUsage(cancellationToken);
        var key = "ai:" + operationKey;
        var existing = await Find(execution.OrganizationId, key, cancellationToken);
        if (existing is not null)
            return existing.BillingPeriodId == billingPeriodId && existing.WorkflowExecutionId == execution.Id &&
                existing.ReservedCredits == credits && existing.ReservedCostUsd == costUsd ? existing : null;

        var admitted = await db.Set<UsageReservation>().AnyAsync(hold =>
            hold.OrganizationId == execution.OrganizationId && hold.WorkflowExecutionId == execution.Id
            && hold.BillingPeriodId == billingPeriodId && hold.ReservedWorkflowUnits == 1
            && (hold.Status == Held || hold.Status == InFlight), cancellationToken);
        if (!admitted) return null;

        var counter = await Counter(execution.OrganizationId, billingPeriodId, CreditMetric, cancellationToken);
        if (counter.Consumed + counter.Reserved + credits > creditAllowance) return null;

        var organizationCap = configuration.GetValue<decimal>("Usage:OrganizationDailyAiCostUsd");
        var platformCap = configuration.GetValue<decimal>("Usage:PlatformDailyAiCostUsd");
        if (organizationCap <= 0 || platformCap <= 0 || costUsd > organizationCap || costUsd > platformCap) return null;

        var utcDay = UtcDay(now);
        var costRows = db.Set<UsageReservation>().Where(hold => hold.ReservedCostUsd > 0);
        var platformUsage = await costRows.SumAsync(hold => OpenStates.Contains(hold.Status) ? hold.ReservedCostUsd
            : hold.ResolvedAt >= utcDay ? hold.ConsumedCostUsd : 0, cancellationToken);
        var organizationUsage = await costRows.Where(hold => hold.OrganizationId == execution.OrganizationId)
            .SumAsync(hold => OpenStates.Contains(hold.Status) ? hold.ReservedCostUsd
                : hold.ResolvedAt >= utcDay ? hold.ConsumedCostUsd : 0, cancellationToken);
        if (platformUsage + costUsd > platformCap || organizationUsage + costUsd > organizationCap) return null;

        var grants = await db.Set<CreditGrant>().Where(grant => grant.OrganizationId == execution.OrganizationId
            && grant.BillingPeriodId == billingPeriodId && grant.ExpiresAt > now && grant.Available > 0)
            .OrderBy(grant => grant.ExpiresAt).ThenBy(grant => grant.Id).ToListAsync(cancellationToken);
        if (grants.Sum(grant => grant.Available) < credits) return null;

        var firstExpiry = grants[0].ExpiresAt;
        var reservation = NewReservation(execution, billingPeriodId, key,
            Earlier(firstExpiry, Earlier(billingPeriodEnd, now.AddMinutes(15))), now);
        reservation.ReservedCredits = credits;
        reservation.ReservedCostUsd = costUsd;
        counter.Reserved += credits;
        db.Add(reservation);

        var remaining = credits;
        foreach (var grant in grants)
        {
            var held = Math.Min(remaining, grant.Available);
            grant.Available -= held;
            db.Add(new ReservationAllocation
            {
                OrganizationId = execution.OrganizationId, BillingPeriodId = billingPeriodId,
                UsageReservationId = reservation.Id, CreditGrantId = grant.Id, Credits = held
            });
            remaining -= held;
            if (remaining == 0) break;
        }

        Audit(execution, reservation, "UsageReserved");
        await db.SaveChangesAsync(cancellationToken);
        return reservation;
    }

    public async Task<bool> Start(Guid organizationId, Guid reservationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await LockOrganization(organizationId, cancellationToken);
        var reservation = await Load(organizationId, reservationId, cancellationToken);
        if (reservation.Status != Held || reservation.ExpiresAt <= now) return false;
        reservation.Status = InFlight;
        await Audit(reservation, "UsageStarted", cancellationToken);
        return true;
    }

    public async Task RecoverExpired(Guid organizationId, Guid reservationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await LockOrganization(organizationId, cancellationToken);
        var reservation = await Load(organizationId, reservationId, cancellationToken);
        if (reservation.ExpiresAt > now) return;

        if (reservation.Status == InFlight)
        {
            reservation.Status = Uncertain;
            await Audit(reservation, "UsageOutcomeUnknown", cancellationToken);
        }
        else if (reservation.Status == Held)
        {
            await Resolve(reservation, new UsageOutcome("Expired", 0, 0, 0), now, cancellationToken);
        }
    }

    public async Task Resolve(UsageReservation reservation, UsageOutcome outcome, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await LockOrganization(reservation.OrganizationId, cancellationToken);
        await LockPlatformUsage(cancellationToken);
        if (!OpenStates.Contains(reservation.Status))
        {
            if (reservation.Status == outcome.Status && reservation.ConsumedWorkflowUnits == outcome.WorkflowUnits
                && reservation.ConsumedCredits == outcome.Credits && reservation.ConsumedCostUsd == outcome.CostUsd)
                return;

            throw new InvalidOperationException("Reservation has a different terminal outcome.");
        }

        if (outcome.Status is not ("Settled" or "Failed" or "Cancelled" or "Expired" or "Released")
            || outcome.WorkflowUnits < 0 || outcome.WorkflowUnits > reservation.ReservedWorkflowUnits
            || outcome.Credits < 0 || outcome.Credits > reservation.ReservedCredits
            || outcome.CostUsd < 0 || outcome.CostUsd > reservation.ReservedCostUsd
            || outcome.Credits != decimal.Round(outcome.Credits, 6) || outcome.CostUsd != decimal.Round(outcome.CostUsd, 8)
            || (outcome.Status == "Expired" && reservation.Status != Held))
            throw new ArgumentException("Consumption must be known and within the reserved amounts.", nameof(outcome));

        if (reservation.ReservedWorkflowUnits > 0)
        {
            var counter = await Counter(reservation.OrganizationId, reservation.BillingPeriodId, WorkflowMetric, cancellationToken);
            counter.Reserved -= reservation.ReservedWorkflowUnits;
            counter.Consumed += outcome.WorkflowUnits;
        }

        if (reservation.ReservedCredits > 0)
        {
            var counter = await Counter(reservation.OrganizationId, reservation.BillingPeriodId, CreditMetric, cancellationToken);
            counter.Reserved -= reservation.ReservedCredits;
            counter.Consumed += outcome.Credits;

            var allocations = await (from slice in db.Set<ReservationAllocation>()
                join grant in db.Set<CreditGrant>()
                    on new { slice.OrganizationId, slice.BillingPeriodId, Id = slice.CreditGrantId }
                    equals new { grant.OrganizationId, grant.BillingPeriodId, grant.Id }
                where slice.OrganizationId == reservation.OrganizationId && slice.BillingPeriodId == reservation.BillingPeriodId
                    && slice.UsageReservationId == reservation.Id
                orderby grant.ExpiresAt, grant.Id
                select new { slice.Credits, Grant = grant }).ToListAsync(cancellationToken);

            if (allocations.Sum(slice => slice.Credits) != reservation.ReservedCredits)
                throw new InvalidOperationException("Reservation credit allocations do not reconcile.");

            var remaining = outcome.Credits;
            foreach (var allocation in allocations)
            {
                var consumed = Math.Min(remaining, allocation.Credits);
                allocation.Grant.Available += allocation.Credits - consumed;
                remaining -= consumed;
            }

            if (outcome.Credits > 0)
                db.Add(new OrganizationCreditTransaction
                {
                    OrganizationId = reservation.OrganizationId, BillingPeriodId = reservation.BillingPeriodId,
                    Amount = -outcome.Credits, TransactionType = "Consumption", Source = "UsageReservation",
                    ReferenceId = reservation.Id.ToString("N"), IdempotencyKey = "settle:" + reservation.Id.ToString("N")
                });
        }

        reservation.Status = outcome.Status;
        reservation.ConsumedCredits = outcome.Credits;
        reservation.ConsumedWorkflowUnits = outcome.WorkflowUnits;
        reservation.ConsumedCostUsd = outcome.CostUsd;
        reservation.ResolvedAt = now;
        await Audit(reservation, "Usage" + outcome.Status, cancellationToken);
    }

    private async Task<UsageCounter> Counter(Guid organizationId, Guid periodId, string metric, CancellationToken ct)
    {
        var current = db.Set<UsageCounter>().Local.SingleOrDefault(counter =>
            counter.OrganizationId == organizationId && counter.BillingPeriodId == periodId && counter.Metric == metric);
        if (current is not null) return current;

        current = await db.Set<UsageCounter>().SingleOrDefaultAsync(counter =>
            counter.OrganizationId == organizationId && counter.BillingPeriodId == periodId && counter.Metric == metric, ct);
        if (current is not null) return current;

        current = new UsageCounter { OrganizationId = organizationId, BillingPeriodId = periodId, Metric = metric };
        db.Add(current);
        return current;
    }

    private Task<UsageReservation?> Find(Guid organizationId, string key, CancellationToken ct) =>
        db.Set<UsageReservation>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId && item.IdempotencyKey == key, ct);

    private Task<UsageReservation> Load(Guid organizationId, Guid reservationId, CancellationToken ct) =>
        db.Set<UsageReservation>().SingleAsync(item => item.OrganizationId == organizationId && item.Id == reservationId, ct);

    private async Task Audit(UsageReservation reservation, string action, CancellationToken ct)
    {
        var execution = await db.Set<WorkflowExecution>().FindAsync([reservation.WorkflowExecutionId], ct);
        if (execution is null || execution.OrganizationId != reservation.OrganizationId)
            throw new InvalidOperationException("Reservation execution is unavailable.");
        Audit(execution, reservation, action);
    }

    private void Audit(WorkflowExecution execution, UsageReservation reservation, string action) =>
        db.Add(new AuditLog
        {
            OrganizationId = reservation.OrganizationId, EntityType = nameof(UsageReservation), EntityId = reservation.Id,
            CorrelationId = execution.CorrelationId, Action = action,
            MetadataJson = JsonSerializer.Serialize(new { reservation.BillingPeriodId, reservation.Status,
                reservation.ReservedCredits, reservation.ConsumedCredits, reservation.ReservedWorkflowUnits,
                reservation.ConsumedWorkflowUnits, reservation.ReservedCostUsd, reservation.ConsumedCostUsd })
        });

    private static UsageReservation NewReservation(WorkflowExecution execution, Guid periodId, string key,
        DateTimeOffset expiresAt, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(), OrganizationId = execution.OrganizationId, WorkflowExecutionId = execution.Id,
        BillingPeriodId = periodId, IdempotencyKey = key, Status = Held, CreatedAt = now, ExpiresAt = expiresAt
    };

    private async Task Lock(string resource, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Usage accounting requires a database transaction.");

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 51000, 'Unable to acquire the usage accounting lock.', 1;
            """, ct);
    }

    private static DateTimeOffset Earlier(DateTimeOffset first, DateTimeOffset second) => first < second ? first : second;
    private static DateTimeOffset UtcDay(DateTimeOffset now) => new(now.UtcDateTime.Date, TimeSpan.Zero);

    public sealed record UsageOutcome(string Status, int WorkflowUnits, decimal Credits, decimal CostUsd);
}
