using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

public sealed class PaidEntitlements(AppDbContext db, IWebHostEnvironment environment, IConfiguration configuration)
{
    private readonly bool allowValidationEntitlements = environment.IsDevelopment()
        && configuration.GetValue<bool>("LeadOps:EnableValidationEntitlements")
        && db.Database.GetDbConnection().Database == "VirixaAI_Validation";

    internal async Task<PaidPeriod?> FindCurrent(Guid organizationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var paidPeriods = await (
            from subscription in db.Set<OrganizationSubscription>()
            join plan in db.Set<AutomationPlan>() on subscription.AutomationPlanId equals plan.Id
            join period in db.Set<BillingPeriod>()
                on new { subscription.OrganizationId, SubscriptionId = subscription.Id }
                equals new { period.OrganizationId, SubscriptionId = period.OrganizationSubscriptionId }
            where subscription.OrganizationId == organizationId && subscription.Status == "Active"
                && subscription.StripeSubscriptionId != null && subscription.StripeSubscriptionId != ""
                && (allowValidationEntitlements || !subscription.StripeSubscriptionId.StartsWith("virixa_fixture_"))
                && plan.IsActive && plan.MonthlyPrice > 0
                && period.StartsAt == subscription.CurrentPeriodStart && period.EndsAt == subscription.CurrentPeriodEnd
                && period.StartsAt <= now && now < period.EndsAt
                && db.Set<OrganizationPayment>().Any(payment =>
                    payment.OrganizationId == organizationId && payment.OrganizationSubscriptionId == subscription.Id
                    && payment.Status == "Succeeded" && payment.StripePaymentId != null && payment.StripePaymentId != ""
                    && (allowValidationEntitlements || !payment.StripePaymentId.StartsWith("virixa_fixture_"))
                    && payment.Currency == plan.Currency && payment.Amount >= plan.MonthlyPrice
                    && payment.CreatedAt >= period.StartsAt && payment.CreatedAt < period.EndsAt)
            select new PaidPeriod(period.Id, period.StartsAt, period.EndsAt, plan.MonthlyWorkflowExecutions, plan.MonthlyAiCredits, plan.MaxActiveWorkflows, subscription.StripeSubscriptionId!.StartsWith("virixa_fixture_"))
        ).Take(2).ToListAsync(cancellationToken);

        return paidPeriods.Count == 1 ? paidPeriods[0] : null;
    }

    internal sealed record PaidPeriod(Guid Id, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        int MonthlyWorkflowExecutions, decimal MonthlyAiCredits, int MaxActiveWorkflows, bool IsValidationFixture);

}
