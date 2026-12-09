using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Virixa.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUsageReservationLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UsageReservations_OrganizationId_WorkflowExecutionId",
                table: "UsageReservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations");

            migrationBuilder.AddColumn<decimal>(
                name: "ConsumedCostUsd",
                table: "UsageReservations",
                type: "decimal(19,8)",
                precision: 19,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ConsumedCredits",
                table: "UsageReservations",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ConsumedWorkflowUnits",
                table: "UsageReservations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "ReservedCostUsd",
                table: "UsageReservations",
                type: "decimal(19,8)",
                precision: 19,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ReservedWorkflowUnits",
                table: "UsageReservations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_UsageReservations_OneWorkflowHoldPerExecution",
                table: "UsageReservations",
                columns: new[] { "OrganizationId", "WorkflowExecutionId" },
                unique: true,
                filter: "[ReservedWorkflowUnits] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsageReservations_ConsumptionBounds",
                table: "UsageReservations",
                sql: "[ConsumedCredits] BETWEEN 0 AND [ReservedCredits] AND [ConsumedWorkflowUnits] BETWEEN 0 AND [ReservedWorkflowUnits] AND [ConsumedCostUsd] BETWEEN 0 AND [ReservedCostUsd]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations",
                sql: "[ReservedCredits] >= 0 AND [ReservedWorkflowUnits] BETWEEN 0 AND 1 AND ([ReservedCredits] > 0 OR [ReservedWorkflowUnits] = 1) AND [ReservedCostUsd] >= 0 AND [ExpiresAt] > [CreatedAt]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UsageReservations_OneWorkflowHoldPerExecution",
                table: "UsageReservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsageReservations_ConsumptionBounds",
                table: "UsageReservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations");

            migrationBuilder.DropColumn(
                name: "ConsumedCostUsd",
                table: "UsageReservations");

            migrationBuilder.DropColumn(
                name: "ConsumedCredits",
                table: "UsageReservations");

            migrationBuilder.DropColumn(
                name: "ConsumedWorkflowUnits",
                table: "UsageReservations");

            migrationBuilder.DropColumn(
                name: "ReservedCostUsd",
                table: "UsageReservations");

            migrationBuilder.DropColumn(
                name: "ReservedWorkflowUnits",
                table: "UsageReservations");

            migrationBuilder.CreateIndex(
                name: "IX_UsageReservations_OrganizationId_WorkflowExecutionId",
                table: "UsageReservations",
                columns: new[] { "OrganizationId", "WorkflowExecutionId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsageReservations_ValidAmountAndExpiry",
                table: "UsageReservations",
                sql: "[ReservedCredits] > 0 AND [ExpiresAt] > [CreatedAt]");
        }
    }
}
