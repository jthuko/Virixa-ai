using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    private const int MaxAiAttempts = 2;
    private const int MaxAiInputUnits = 512;
    private const int MaxAiOutputUnits = 128;
    private const decimal SimulatedUsdPerUnit = 0.00001m;

    private async Task<AiDecision> AnalyzeAmbiguousLead(
        WorkflowExecution execution, WorkflowStepExecution step, UsageReservation workflowHold, string inquiry, CancellationToken ct)
    {
        var provider = ai;
        if (provider is null) return new("ProviderUnavailable", null);
        var now = DateTimeOffset.UtcNow;
        var period = await entitlements.FindCurrent(execution.OrganizationId, now, ct);
        if (period?.Id != workflowHold.BillingPeriodId) return new("EntitlementUnavailable", null);
        var operation = $"leadops-analysis:{execution.Id:N}";
        var budget = MaxAiAttempts * (MaxAiInputUnits + MaxAiOutputUnits);
        var hold = await usage.ReserveCredits(execution, period.Id, period.EndsAt, period.MonthlyAiCredits, budget,
            budget * SimulatedUsdPerUnit, operation, now, ct);
        if (hold is null || !await usage.Start(execution.OrganizationId, hold.Id, now, ct))
            return new("AiAllowanceUnavailable", null);

        var inputUnits = 0;
        var outputUnits = 0;
        LeadOpsAiAnalysis? analysis = null;
        var input = inquiry[..Math.Min(128, inquiry.Length)];
        for (var attempt = 0; attempt < MaxAiAttempts; attempt++)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                var result = await provider.Analyze(input, MaxAiOutputUnits, deadline.Token);
                if (result.InputUnits is < 0 or > MaxAiInputUnits || result.OutputUnits is < 0 or > MaxAiOutputUnits)
                {
                    inputUnits += MaxAiInputUnits;
                    outputUnits += MaxAiOutputUnits;
                    continue;
                }
                inputUnits += result.InputUnits;
                outputUnits += result.OutputUnits;
                if (result.Json.Length > MaxAiOutputUnits) continue;
                var parsed = JsonSerializer.Deserialize<LeadOpsAiAnalysis>(result.Json);
                if (parsed?.Category is not ("Quote" or "Demo" or "General")
                    || string.IsNullOrWhiteSpace(parsed.Summary) || parsed.Summary.Length > 96
                    || parsed.RequestedService is not (null or "Consulting" or "Implementation")) continue;
                analysis = parsed;
                break;
            }
            catch (Exception error) when (!ct.IsCancellationRequested &&
                error is JsonException or OperationCanceledException or InvalidOperationException)
            {
                // The registered simulator has no external cost or side effects. Keep previous measured units.
            }
        }

        var consumed = inputUnits + outputUnits;
        var cost = consumed * SimulatedUsdPerUnit;
        await usage.Resolve(hold, new UsageAccounting.UsageOutcome(analysis is null ? "Failed" : "Settled", 0, consumed, cost),
            DateTimeOffset.UtcNow, ct);
        db.Add(new AiUsageLog
        {
            OrganizationId = execution.OrganizationId, WorkflowExecutionId = execution.Id, WorkflowStepExecutionId = step.Id,
            OperationKey = operation, Provider = "DevelopmentSimulator", Model = provider.Model, Currency = "USD",
            InputTokens = inputUnits, OutputTokens = outputUnits, ActualCost = cost, CreditsConsumed = consumed,
            Status = analysis is null ? "Failed" : "Succeeded"
        });
        return new(analysis is null ? "InvalidOrUnavailable" : "AmbiguousLead", analysis);
    }

    private sealed record AiDecision(string Reason, LeadOpsAiAnalysis? Analysis);
}

