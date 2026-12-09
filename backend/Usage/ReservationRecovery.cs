using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

internal sealed class ReservationRecovery(IServiceScopeFactory scopes, ILogger<ReservationRecovery> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RecoverExpired(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Reservation expiration sweep failed with {ErrorType}.", error.GetType().Name);
            }
        }
    }

    private async Task RecoverExpired(CancellationToken cancellationToken)
    {
        await using var lookup = scopes.CreateAsyncScope();
        var db = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        var expired = await db.Set<UsageReservation>().AsNoTracking()
            .Where(hold => hold.ExpiresAt <= now && (hold.Status == "Held" || hold.Status == "InFlight") &&
                (hold.IdempotencyKey.StartsWith("workflow:") || hold.IdempotencyKey.StartsWith("ai:")))
            .OrderBy(hold => hold.ExpiresAt).ThenBy(hold => hold.Id).Take(50)
            .Select(hold => new { hold.OrganizationId, hold.Id }).ToListAsync(cancellationToken);

        foreach (var item in expired)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var accounting = scope.ServiceProvider.GetRequiredService<UsageAccounting>();
                await using var transaction = await store.Database.BeginTransactionAsync(cancellationToken);
                await accounting.RecoverExpired(item.OrganizationId, item.Id, now, cancellationToken);
                await store.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Reservation {ReservationId} recovery failed with {ErrorType}.", item.Id, error.GetType().Name);
            }
        }
    }
}
