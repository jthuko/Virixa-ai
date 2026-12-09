using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Virixa.Api.Migrations
{
    /// <inheritdoc />
    public partial class EnforceAutomationParentIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiUsageLogs_WorkflowStepExecutions_OrganizationId_WorkflowStepExecutionId",
                table: "AiUsageLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_ReservationAllocations_CreditGrants_OrganizationId_CreditGrantId",
                table: "ReservationAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ReservationAllocations_UsageReservations_OrganizationId_UsageReservationId",
                table: "ReservationAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowExecutions_OrganizationId_WorkflowExecutionId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowSteps_OrganizationId_WorkflowStepId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowStepId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropIndex(
                name: "IX_UsageReservations_OrganizationId_BillingPeriodId",
                table: "UsageReservations");

            migrationBuilder.DropIndex(
                name: "IX_ReservationAllocations_OrganizationId_CreditGrantId",
                table: "ReservationAllocations");

            migrationBuilder.DropIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowExecutionId",
                table: "AiUsageLogs");

            migrationBuilder.DropIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowStepExecutionId",
                table: "AiUsageLogs");

            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowVersionId",
                table: "WorkflowStepExecutions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BillingPeriodId",
                table: "ReservationAllocations",
                type: "uniqueidentifier",
                nullable: true);

            // Execute in a separate SQL batch scope so idempotent scripts can reference new columns.
            migrationBuilder.Sql("""
                EXEC(N'
                    UPDATE attempt
                    SET WorkflowVersionId = execution.WorkflowVersionId
                    FROM dbo.WorkflowStepExecutions AS attempt
                    JOIN dbo.WorkflowExecutions AS execution
                      ON execution.OrganizationId = attempt.OrganizationId
                     AND execution.Id = attempt.WorkflowExecutionId;

                    UPDATE allocation
                    SET BillingPeriodId = reservation.BillingPeriodId
                    FROM dbo.ReservationAllocations AS allocation
                    JOIN dbo.UsageReservations AS reservation
                      ON reservation.OrganizationId = allocation.OrganizationId
                     AND reservation.Id = allocation.UsageReservationId;
                ');
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkflowVersionId",
                table: "WorkflowStepExecutions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "BillingPeriodId",
                table: "ReservationAllocations",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_WorkflowSteps_OrganizationId_WorkflowVersionId_Id",
                table: "WorkflowSteps",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_WorkflowExecutions_OrganizationId_WorkflowVersionId_Id",
                table: "WorkflowExecutions",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_UsageReservations_OrganizationId_BillingPeriodId_Id",
                table: "UsageReservations",
                columns: new[] { "OrganizationId", "BillingPeriodId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CreditGrants_OrganizationId_BillingPeriodId_Id",
                table: "CreditGrants",
                columns: new[] { "OrganizationId", "BillingPeriodId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowVersionId_WorkflowExecutionId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "WorkflowExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowVersionId_WorkflowStepId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "WorkflowStepId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations",
                sql: "[ReservedCredits] > 0 AND [ExpiresAt] > [CreatedAt]");

            migrationBuilder.CreateIndex(
                name: "IX_ReservationAllocations_OrganizationId_BillingPeriodId_CreditGrantId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "BillingPeriodId", "CreditGrantId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationAllocations_OrganizationId_BillingPeriodId_UsageReservationId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "BillingPeriodId", "UsageReservationId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservationAllocations_PositiveCredits",
                table: "ReservationAllocations",
                sql: "[Credits] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BillingPeriods_ValidWindow",
                table: "BillingPeriods",
                sql: "[EndsAt] > [StartsAt]");

            migrationBuilder.CreateIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowExecutionId_WorkflowStepExecutionId",
                table: "AiUsageLogs",
                columns: new[] { "OrganizationId", "WorkflowExecutionId", "WorkflowStepExecutionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AiUsageLogs_WorkflowStepExecutions_OrganizationId_WorkflowExecutionId_WorkflowStepExecutionId",
                table: "AiUsageLogs",
                columns: new[] { "OrganizationId", "WorkflowExecutionId", "WorkflowStepExecutionId" },
                principalTable: "WorkflowStepExecutions",
                principalColumns: new[] { "OrganizationId", "WorkflowExecutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReservationAllocations_CreditGrants_OrganizationId_BillingPeriodId_CreditGrantId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "BillingPeriodId", "CreditGrantId" },
                principalTable: "CreditGrants",
                principalColumns: new[] { "OrganizationId", "BillingPeriodId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReservationAllocations_UsageReservations_OrganizationId_BillingPeriodId_UsageReservationId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "BillingPeriodId", "UsageReservationId" },
                principalTable: "UsageReservations",
                principalColumns: new[] { "OrganizationId", "BillingPeriodId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowExecutions_OrganizationId_WorkflowVersionId_WorkflowExecutionId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "WorkflowExecutionId" },
                principalTable: "WorkflowExecutions",
                principalColumns: new[] { "OrganizationId", "WorkflowVersionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowSteps_OrganizationId_WorkflowVersionId_WorkflowStepId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowVersionId", "WorkflowStepId" },
                principalTable: "WorkflowSteps",
                principalColumns: new[] { "OrganizationId", "WorkflowVersionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiUsageLogs_WorkflowStepExecutions_OrganizationId_WorkflowExecutionId_WorkflowStepExecutionId",
                table: "AiUsageLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_ReservationAllocations_CreditGrants_OrganizationId_BillingPeriodId_CreditGrantId",
                table: "ReservationAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ReservationAllocations_UsageReservations_OrganizationId_BillingPeriodId_UsageReservationId",
                table: "ReservationAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowExecutions_OrganizationId_WorkflowVersionId_WorkflowExecutionId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowSteps_OrganizationId_WorkflowVersionId_WorkflowStepId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_WorkflowSteps_OrganizationId_WorkflowVersionId_Id",
                table: "WorkflowSteps");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowVersionId_WorkflowExecutionId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowVersionId_WorkflowStepId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_WorkflowExecutions_OrganizationId_WorkflowVersionId_Id",
                table: "WorkflowExecutions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_UsageReservations_OrganizationId_BillingPeriodId_Id",
                table: "UsageReservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations");

            migrationBuilder.DropIndex(
                name: "IX_ReservationAllocations_OrganizationId_BillingPeriodId_CreditGrantId",
                table: "ReservationAllocations");

            migrationBuilder.DropIndex(
                name: "IX_ReservationAllocations_OrganizationId_BillingPeriodId_UsageReservationId",
                table: "ReservationAllocations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservationAllocations_PositiveCredits",
                table: "ReservationAllocations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CreditGrants_OrganizationId_BillingPeriodId_Id",
                table: "CreditGrants");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BillingPeriods_ValidWindow",
                table: "BillingPeriods");

            migrationBuilder.DropIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowExecutionId_WorkflowStepExecutionId",
                table: "AiUsageLogs");

            migrationBuilder.DropColumn(
                name: "WorkflowVersionId",
                table: "WorkflowStepExecutions");

            migrationBuilder.DropColumn(
                name: "BillingPeriodId",
                table: "ReservationAllocations");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepExecutions_OrganizationId_WorkflowStepId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowStepId" });

            migrationBuilder.CreateIndex(
                name: "IX_UsageReservations_OrganizationId_BillingPeriodId",
                table: "UsageReservations",
                columns: new[] { "OrganizationId", "BillingPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationAllocations_OrganizationId_CreditGrantId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "CreditGrantId" });

            migrationBuilder.CreateIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowExecutionId",
                table: "AiUsageLogs",
                columns: new[] { "OrganizationId", "WorkflowExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_AiUsageLogs_OrganizationId_WorkflowStepExecutionId",
                table: "AiUsageLogs",
                columns: new[] { "OrganizationId", "WorkflowStepExecutionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AiUsageLogs_WorkflowStepExecutions_OrganizationId_WorkflowStepExecutionId",
                table: "AiUsageLogs",
                columns: new[] { "OrganizationId", "WorkflowStepExecutionId" },
                principalTable: "WorkflowStepExecutions",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReservationAllocations_CreditGrants_OrganizationId_CreditGrantId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "CreditGrantId" },
                principalTable: "CreditGrants",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReservationAllocations_UsageReservations_OrganizationId_UsageReservationId",
                table: "ReservationAllocations",
                columns: new[] { "OrganizationId", "UsageReservationId" },
                principalTable: "UsageReservations",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowExecutions_OrganizationId_WorkflowExecutionId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowExecutionId" },
                principalTable: "WorkflowExecutions",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepExecutions_WorkflowSteps_OrganizationId_WorkflowStepId",
                table: "WorkflowStepExecutions",
                columns: new[] { "OrganizationId", "WorkflowStepId" },
                principalTable: "WorkflowSteps",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
