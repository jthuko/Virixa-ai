using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Virixa.Api.Usage;

// Only in-process simulated providers run inside the LeadOps SQL transaction.
internal interface ILeadOpsAiSimulator
{
    string Model { get; }
    Task<SimulatedAiResponse> Analyze(string untrustedInquiry, int outputLimit, CancellationToken ct);
}

internal sealed record SimulatedAiResponse(string Json, int InputUnits, int OutputUnits);

internal sealed class DevelopmentLeadOpsAiSimulator : ILeadOpsAiSimulator
{
    public string Model => "leadops-rules-stub-v1";

    public Task<SimulatedAiResponse> Analyze(string untrustedInquiry, int outputLimit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var category = untrustedInquiry.Contains("quote", StringComparison.OrdinalIgnoreCase) ? "Quote"
            : untrustedInquiry.Contains("demo", StringComparison.OrdinalIgnoreCase) ? "Demo" : "General";
        var summary = category switch
        {
            "Quote" => "Inquiry mentions a quote.",
            "Demo" => "Inquiry mentions a demonstration.",
            _ => "Inquiry requires manual classification."
        };
        var json = JsonSerializer.Serialize(new LeadOpsAiAnalysis(category, summary));
        var output = Encoding.UTF8.GetByteCount(json);
        if (output > outputLimit) throw new InvalidOperationException("Simulator output budget exceeded.");
        return Task.FromResult(new SimulatedAiResponse(json, Encoding.UTF8.GetByteCount(untrustedInquiry), output));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record LeadOpsAiAnalysis(string Category, string Summary);

