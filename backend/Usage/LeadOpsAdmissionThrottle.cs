using System.Threading.RateLimiting;

namespace Virixa.Api.Usage;

internal sealed class LeadOpsAdmissionThrottle(IConfiguration settings) : IDisposable
{
    private readonly ConcurrencyLimiter limiter = new(new ConcurrencyLimiterOptions
    {
        PermitLimit = Math.Clamp(settings.GetValue("LeadOps:ConcurrentIntakeRequests", 6), 1, 64),
        QueueLimit = Math.Clamp(settings.GetValue("LeadOps:IntakeRequestQueueCapacity", 128), 0, 1000),
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
    });

    public ValueTask<RateLimitLease> Acquire(CancellationToken ct) => limiter.AcquireAsync(1, ct);

    public void Dispose() => limiter.Dispose();
}

