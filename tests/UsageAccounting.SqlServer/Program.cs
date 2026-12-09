using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

const string connection = "Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True";
await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Usage:PlatformDailyWorkflowLimit"] = "1000",
    ["Usage:OrganizationDailyAiCostUsd"] = "1",
    ["Usage:PlatformDailyAiCostUsd"] = "1"
}).Build();
var usage = new UsageAccounting(db, config);
var now = DateTimeOffset.UtcNow;
var end = now.AddHours(1);
var organization = new Organization { Id = Guid.NewGuid(), Name = "Usage accounting fixture", Status = "Active", TimeZone = "UTC" };
var plan = new AutomationPlan { Id = Guid.NewGuid(), Name = "Validation-only accounting fixture",
    Currency = "USD", MonthlyWorkflowExecutions = 3, MonthlyAiCredits = 10 };
var subscription = new OrganizationSubscription { Id = Guid.NewGuid(), OrganizationId = organization.Id,
    AutomationPlanId = plan.Id, CurrentPeriodStart = now.AddHours(-1), CurrentPeriodEnd = end };
var period = new BillingPeriod { Id = Guid.NewGuid(), OrganizationId = organization.Id,
    OrganizationSubscriptionId = subscription.Id, StartsAt = subscription.CurrentPeriodStart, EndsAt = end };
var template = new WorkflowTemplate { Id = Guid.NewGuid(), Name = "Usage fixture " + Guid.NewGuid().ToString("N") };
var workflow = new Workflow { Id = Guid.NewGuid(), OrganizationId = organization.Id, WorkflowTemplateId = template.Id };
var version = new WorkflowVersion { Id = Guid.NewGuid(), OrganizationId = organization.Id, WorkflowId = workflow.Id };
var execution = new WorkflowExecution { Id = Guid.NewGuid(), OrganizationId = organization.Id, WorkflowId = workflow.Id,
    WorkflowVersionId = version.Id, CorrelationId = Guid.NewGuid(), IdempotencyKey = "fixture" };
var grantA = new CreditGrant { Id = Guid.NewGuid(), OrganizationId = organization.Id, BillingPeriodId = period.Id,
    Granted = 4, Available = 4, ExpiresAt = now.AddMinutes(10) };
var grantB = new CreditGrant { Id = Guid.NewGuid(), OrganizationId = organization.Id, BillingPeriodId = period.Id,
    Granted = 6, Available = 6, ExpiresAt = now.AddMinutes(20) };

db.AddRange(organization, plan, subscription, period, template, workflow, version, execution, grantA, grantB);
await db.SaveChangesAsync();

var workflowHold = await usage.ReserveWorkflow(execution, period.Id, end, 3, now, default);
Check(workflowHold is not null, "workflow hold created");
await db.SaveChangesAsync();
config["Usage:PlatformDailyWorkflowLimit"] = "1";
var competingExecution = new WorkflowExecution { Id = Guid.NewGuid(), OrganizationId = organization.Id };
Check(await usage.ReserveWorkflow(competingExecution, period.Id, end, 3, now, default) is null,
    "platform limit rejects a new hold even when the tenant has allowance");
config["Usage:PlatformDailyWorkflowLimit"] = "1000";
var foreignExecution = new WorkflowExecution { Id = execution.Id, OrganizationId = Guid.NewGuid() };
Check(await usage.ReserveCredits(foreignExecution, period.Id, end, 10, 1, 0.1m, "wrong-tenant", now, default) is null,
    "cross-tenant credit reservations cannot use another execution");
var replayWorkflow = await usage.ReserveWorkflow(execution, period.Id, end, 3, now, default);
Check(replayWorkflow?.Id == workflowHold!.Id, "workflow hold is idempotent");
Check(await usage.ReserveCredits(execution, Guid.NewGuid(), end, 10, 2, 0.1m, "wrong-period", now, default) is null,
    "credits cannot use another billing period");
var creditHold = await usage.ReserveCredits(execution, period.Id, end, 10, 7, 0.7m, "first", now, default);
Check(creditHold is not null && grantA.Available == 0 && grantB.Available == 3, "earliest grants are allocated first");
await db.SaveChangesAsync();
var replayCredit = await usage.ReserveCredits(execution, period.Id, end, 10, 7, 0.7m, "first", now, default);
Check(replayCredit?.Id == creditHold!.Id && grantB.Available == 3, "credit hold is idempotent");
Check(await usage.ReserveCredits(execution, period.Id, end, 10, 6, 0.7m, "first", now, default) is null,
    "conflicting idempotency request is rejected");
Check(await usage.ReserveCredits(execution, period.Id, end, 10, 4, 0.1m, "credits", now, default) is null,
    "insufficient credits are rejected");
Check(await usage.ReserveCredits(execution, period.Id, end, 10, 2, 0.4m, "cost", now, default) is null,
    "spending cap includes outstanding holds");
Check(await usage.Start(organization.Id, creditHold!.Id, now, default), "provider attempt can start once");
await db.SaveChangesAsync();
Check(!await usage.Start(organization.Id, creditHold.Id, now, default), "provider attempt cannot start twice");
await usage.RecoverExpired(organization.Id, creditHold.Id, now.AddMinutes(11), default);
await db.SaveChangesAsync();
Check(creditHold.Status == "Uncertain" && grantB.Available == 3, "expired in-flight charge keeps reserved credits");
var used = new UsageAccounting.UsageOutcome("Settled", 0, 5, 0.5m);
await usage.Resolve(creditHold, used, now.AddMinutes(12), default);
await db.SaveChangesAsync();
await usage.Resolve(creditHold, used, now.AddMinutes(13), default);
await db.SaveChangesAsync();
Check(grantA.Available == 0 && grantB.Available == 5, "partial reconciliation restores only unused credits");
Check(await db.Set<OrganizationCreditTransaction>().CountAsync(entry => entry.OrganizationId == organization.Id && entry.Amount == -5) == 1,
    "partial settlement is posted to the ledger once");
var cancellation = await usage.ReserveCredits(execution, period.Id, end, 10, 2, 0.1m, "cancel", now.AddMinutes(12), default);
await db.SaveChangesAsync();
await usage.Resolve(cancellation!, new("Cancelled", 0, 0, 0), now.AddMinutes(13), default);
await db.SaveChangesAsync();
Check(grantB.Available == 5, "known cancellation releases credits");
var expiring = await usage.ReserveCredits(execution, period.Id, end, 10, 2, 0.1m, "expire", now.AddMinutes(13), default);
await db.SaveChangesAsync();
await usage.RecoverExpired(organization.Id, expiring!.Id, now.AddMinutes(21), default);
await db.SaveChangesAsync();
Check(expiring.Status == "Expired" && grantB.Available == 5, "unstarted expired hold releases credits");
await usage.Resolve(workflowHold!, new("Settled", 1, 0, 0), now.AddMinutes(21), default);
await db.SaveChangesAsync();
var counts = await db.Set<UsageCounter>().Where(counter => counter.OrganizationId == organization.Id).ToListAsync();
Check(counts.Single(counter => counter.Metric == UsageAccounting.WorkflowMetric).Consumed == 1 &&
    counts.Single(counter => counter.Metric == "AiCredits").Consumed == 5 && counts.All(counter => counter.Reserved == 0),
    "workflow and credit counters reconcile separately");

bool failed = false;
try
{
    grantB.Available = -1;
    await db.SaveChangesAsync();
}
catch (DbUpdateException)
{
    failed = true;
}

Check(failed, "SQL Server rejects a negative grant balance after holds have been posted");
await transaction.RollbackAsync();
db.ChangeTracker.Clear();
Check(!await db.Set<UsageReservation>().AnyAsync(reservation => reservation.OrganizationId == organization.Id)
    && !await db.Set<OrganizationCreditTransaction>().AnyAsync(entry => entry.OrganizationId == organization.Id),
    "rollback removes reservations and financial entries together");
Console.WriteLine("20 SQL accounting assertions passed.");

static void Check(bool result, string description)
{
    if (!result) throw new InvalidOperationException(description);
    Console.WriteLine("PASS " + description);
}
