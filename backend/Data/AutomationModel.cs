using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Data;

internal static class AutomationModel
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.ToTable("Organizations");
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Industry).HasMaxLength(100);
            entity.Property(x => x.TimeZone).HasMaxLength(100);
            entity.Property(x => x.Status).HasMaxLength(40);
        });

        modelBuilder.Entity<OrganizationMember>(entity =>
        {
            entity.ToTable("OrganizationMembers");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Role).HasMaxLength(40);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Account>().WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AutomationPlan>(entity =>
        {
            entity.ToTable("AutomationPlans");
            entity.Property(x => x.Name).HasMaxLength(100);
            entity.Property(x => x.MonthlyPrice).HasPrecision(18, 2);
            entity.Property(x => x.Currency).HasMaxLength(3);
            entity.Property(x => x.MonthlyAiCredits).HasPrecision(18, 6);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<OrganizationSubscription>(entity =>
        {
            entity.ToTable("OrganizationSubscriptions");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.StripeCustomerId).HasMaxLength(100);
            entity.Property(x => x.StripeSubscriptionId).HasMaxLength(100);
            entity.HasIndex(x => x.StripeSubscriptionId).IsUnique();
            entity.HasIndex(x => new { x.OrganizationId, x.Status });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AutomationPlan>().WithMany()
                .HasForeignKey(x => x.AutomationPlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrganizationPayment>(entity =>
        {
            entity.ToTable("OrganizationPayments");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Currency).HasMaxLength(3);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.StripePaymentId).HasMaxLength(100);
            entity.HasIndex(x => x.StripePaymentId).IsUnique();
            entity.HasOne<OrganizationSubscription>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.OrganizationSubscriptionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BillingPeriod>(entity =>
        {
            entity.ToTable("BillingPeriods", table => table.HasCheckConstraint("CK_BillingPeriods_ValidWindow", "[EndsAt] > [StartsAt]"));
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasIndex(x => new { x.OrganizationId, x.OrganizationSubscriptionId, x.StartsAt }).IsUnique();
            entity.HasOne<OrganizationSubscription>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.OrganizationSubscriptionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UsageCounter>(entity =>
        {
            entity.ToTable("UsageCounters", table => table.HasCheckConstraint("CK_UsageCounters_Nonnegative", "[Consumed] >= 0 AND [Reserved] >= 0"));
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Metric).HasMaxLength(64);
            entity.Property(x => x.Consumed).HasPrecision(18, 6);
            entity.Property(x => x.Reserved).HasPrecision(18, 6);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.BillingPeriodId, x.Metric }).IsUnique();
            entity.HasOne<BillingPeriod>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrganizationCreditTransaction>(entity =>
        {
            entity.ToTable("OrganizationCreditTransactions");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 6);
            entity.Property(x => x.TransactionType).HasMaxLength(40);
            entity.Property(x => x.Source).HasMaxLength(100);
            entity.Property(x => x.ReferenceId).HasMaxLength(150);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(160);
            entity.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
            entity.HasOne<BillingPeriod>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CreditGrant>(entity =>
        {
            entity.ToTable("CreditGrants", table => table.HasCheckConstraint("CK_CreditGrants_Available", "[Available] >= 0 AND [Available] <= [Granted]"));
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.BillingPeriodId, x.Id });
            entity.Property(x => x.Granted).HasPrecision(18, 6);
            entity.Property(x => x.Available).HasPrecision(18, 6);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.BillingPeriodId, x.ExpiresAt });
            entity.HasOne<BillingPeriod>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UsageReservation>(entity =>
        {
            entity.ToTable("UsageReservations", table =>
            {
                table.HasCheckConstraint("CK_UsageReservations_ValidAmountAndExpiry",
                    "[ReservedCredits] >= 0 AND [ReservedWorkflowUnits] BETWEEN 0 AND 1 AND " +
                    "([ReservedCredits] > 0 OR [ReservedWorkflowUnits] = 1) AND [ReservedCostUsd] >= 0 AND [ExpiresAt] > [CreatedAt]");
                table.HasCheckConstraint("CK_UsageReservations_ConsumptionBounds",
                    "[ConsumedCredits] BETWEEN 0 AND [ReservedCredits] AND " +
                    "[ConsumedWorkflowUnits] BETWEEN 0 AND [ReservedWorkflowUnits] AND " +
                    "[ConsumedCostUsd] BETWEEN 0 AND [ReservedCostUsd]");
            });
            entity.HasIndex(x => new { x.OrganizationId, x.WorkflowExecutionId })
                .HasDatabaseName("IX_UsageReservations_OneWorkflowHoldPerExecution")
                .IsUnique().HasFilter("[ReservedWorkflowUnits] = 1");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.BillingPeriodId, x.Id });
            entity.Property(x => x.ReservedCredits).HasPrecision(18, 6);
            entity.Property(x => x.ConsumedCredits).HasPrecision(18, 6);
            entity.Property(x => x.ReservedCostUsd).HasPrecision(19, 8);
            entity.Property(x => x.ConsumedCostUsd).HasPrecision(19, 8);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(160);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.OrganizationId, x.Status, x.ExpiresAt });
            entity.HasOne<BillingPeriod>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReservationAllocation>(entity =>
        {
            entity.ToTable("ReservationAllocations", table => table.HasCheckConstraint("CK_ReservationAllocations_PositiveCredits", "[Credits] > 0"));
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Credits).HasPrecision(18, 6);
            entity.HasIndex(x => new { x.OrganizationId, x.UsageReservationId, x.CreditGrantId }).IsUnique();
            entity.HasOne<UsageReservation>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId, x.UsageReservationId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.BillingPeriodId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CreditGrant>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.BillingPeriodId, x.CreditGrantId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.BillingPeriodId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AiUsageLog>(entity =>
        {
            entity.ToTable("AiUsageLogs");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Provider).HasMaxLength(100);
            entity.Property(x => x.Model).HasMaxLength(100);
            entity.Property(x => x.OperationKey).HasMaxLength(160);
            entity.Property(x => x.ProviderRequestId).HasMaxLength(160);
            entity.Property(x => x.ActualCost).HasPrecision(19, 8);
            entity.Property(x => x.Currency).HasMaxLength(3);
            entity.Property(x => x.CreditsConsumed).HasPrecision(18, 6);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => new { x.OrganizationId, x.OperationKey }).IsUnique();
            entity.HasOne<WorkflowExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStepExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId, x.WorkflowStepExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.WorkflowExecutionId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowTemplate>(entity =>
        {
            entity.ToTable("WorkflowTemplates");
            entity.Property(x => x.Name).HasMaxLength(100);
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Workflow>(entity =>
        {
            entity.ToTable("Workflows");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => new { x.OrganizationId, x.Status });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowTemplate>().WithMany()
                .HasForeignKey(x => x.WorkflowTemplateId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowVersion>(entity =>
        {
            entity.ToTable("WorkflowVersions");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.WorkflowId, x.Id });
            entity.HasIndex(x => new { x.OrganizationId, x.WorkflowId, x.VersionNumber }).IsUnique();
            entity.HasOne<Workflow>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowStep>(entity =>
        {
            entity.ToTable("WorkflowSteps");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.Id });
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.StepType).HasMaxLength(64);
            entity.HasIndex(x => new { x.OrganizationId, x.WorkflowVersionId, x.ExecutionOrder }).IsUnique();
            entity.HasOne<WorkflowVersion>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowVersionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowTrigger>(entity =>
        {
            entity.ToTable("WorkflowTriggers");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.TriggerType).HasMaxLength(64);
            entity.HasIndex(x => new { x.OrganizationId, x.WorkflowId, x.IsActive });
            entity.HasOne<Workflow>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowExecution>(entity =>
        {
            entity.ToTable("WorkflowExecutions");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.Id });
            entity.Property(x => x.TriggerType).HasMaxLength(64);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(160);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.OrganizationId, x.Status, x.CreatedAt });
            entity.HasOne<Workflow>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowVersion>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowId, x.WorkflowVersionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.WorkflowId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkflowStepExecution>(entity =>
        {
            entity.ToTable("WorkflowStepExecutions");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.HasAlternateKey(x => new { x.OrganizationId, x.WorkflowExecutionId, x.Id });
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
            entity.HasIndex(x => new { x.OrganizationId, x.WorkflowExecutionId, x.WorkflowStepId, x.AttemptNumber }).IsUnique();
            entity.HasOne<WorkflowExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.WorkflowExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStep>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.WorkflowStepId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.WorkflowVersionId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Integration>(entity =>
        {
            entity.ToTable("Integrations");
            entity.Property(x => x.Name).HasMaxLength(100);
            entity.Property(x => x.Provider).HasMaxLength(100);
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.Property(x => x.AuthenticationType).HasMaxLength(50);
            entity.HasIndex(x => new { x.Provider, x.Name }).IsUnique();
        });

        modelBuilder.Entity<IntegrationConnection>(entity =>
        {
            entity.ToTable("IntegrationConnections");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.ConnectionName).HasMaxLength(200);
            entity.Property(x => x.CredentialReference).HasMaxLength(500);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => new { x.OrganizationId, x.IntegrationId, x.ConnectionName }).IsUnique();
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Integration>().WithMany()
                .HasForeignKey(x => x.IntegrationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApprovalRequest>(entity =>
        {
            entity.ToTable("ApprovalRequests");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.DecisionReason).HasMaxLength(1000);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.Status, x.RequestedAt });
            entity.HasOne<WorkflowExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStepExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId, x.WorkflowStepExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.WorkflowExecutionId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationMember>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.AssignedToUserId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.UserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationMember>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.ResolvedByUserId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Action).HasMaxLength(100);
            entity.Property(x => x.EntityType).HasMaxLength(100);
            entity.HasIndex(x => new { x.OrganizationId, x.CreatedAt });
            entity.HasIndex(x => new { x.OrganizationId, x.CorrelationId });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Type).HasMaxLength(64);
            entity.Property(x => x.Title).HasMaxLength(200);
            entity.Property(x => x.Message).HasMaxLength(2000);
            entity.HasIndex(x => new { x.OrganizationId, x.UserId, x.IsRead });
            entity.HasOne<OrganizationMember>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.UserId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WebhookEvent>(entity =>
        {
            entity.ToTable("WebhookEvents");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Source).HasMaxLength(100);
            entity.Property(x => x.ExternalId).HasMaxLength(160);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.Property(x => x.PayloadReference).HasMaxLength(500);
            entity.HasIndex(x => new { x.OrganizationId, x.Source, x.ExternalId }).IsUnique();
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.MessageType).HasMaxLength(100);
            entity.Property(x => x.OperationKey).HasMaxLength(160);
            entity.Property(x => x.Revision).IsRowVersion();
            entity.HasIndex(x => new { x.OrganizationId, x.OperationKey }).IsUnique();
            entity.HasIndex(x => new { x.DispatchedAt, x.AvailableAt });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Lead>(entity =>
        {
            entity.ToTable("Leads");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Source).HasMaxLength(100);
            entity.Property(x => x.ExternalReference).HasMaxLength(160);
            entity.Property(x => x.FullName).HasMaxLength(200);
            entity.Property(x => x.Email).HasMaxLength(320);
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.CompanyName).HasMaxLength(200);
            entity.Property(x => x.Message).HasMaxLength(4000);
            entity.Property(x => x.Status).HasMaxLength(40);
            entity.HasIndex(x => new { x.OrganizationId, x.Source, x.ExternalReference }).IsUnique();
            entity.HasIndex(x => new { x.OrganizationId, x.Status, x.CreatedAt });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationMember>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.AssignedToUserId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeadActivity>(entity =>
        {
            entity.ToTable("LeadActivities");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.ActivityType).HasMaxLength(64);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.HasIndex(x => new { x.OrganizationId, x.LeadId, x.CreatedAt });
            entity.HasOne<Lead>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.LeadId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowExecution>().WithMany()
                .HasForeignKey(x => new { x.OrganizationId, x.WorkflowExecutionId })
                .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeadQualificationRule>(entity =>
        {
            entity.ToTable("LeadQualificationRules");
            entity.HasAlternateKey(x => new { x.OrganizationId, x.Id });
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.HasIndex(x => new { x.OrganizationId, x.IsActive, x.Priority });
            entity.HasOne<Organization>().WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
