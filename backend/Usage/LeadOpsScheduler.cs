using Microsoft.EntityFrameworkCore;
using Virixa.Api.Controllers;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Usage;

internal sealed class LeadOpsScheduler(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<LeadOpsScheduler> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("LeadOps:WorkerEnabled", true) || !configuration.GetValue("LeadOps:SchedulerEnabled", true)) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTimeOffset.UtcNow;
                var candidates = await db.Set<WorkflowTrigger>().FromSqlInterpolated($"""
                    SELECT * FROM dbo.WorkflowTriggers WHERE TriggerType = {OrganizationsController.DailyTrigger} AND IsActive = 1
                        AND TRY_CONVERT(datetimeoffset, JSON_VALUE(CASE WHEN ISJSON(ConfigurationJson) = 1
                            THEN ConfigurationJson ELSE NULL END, '$.NextRunAt')) <= {now}
                    """).AsNoTracking().OrderBy(row => row.CreatedAt).ThenBy(row => row.Id).Take(50)
                    .Select(row => new { row.OrganizationId, row.Id }).ToListAsync(stoppingToken);
                foreach (var candidate in candidates)
                {
                    try
                    {
                        await using var admission = scopes.CreateAsyncScope();
                        var controller = ActivatorUtilities.CreateInstance<OrganizationsController>(admission.ServiceProvider);
                        await controller.AdmitScheduledOccurrence(candidate.OrganizationId, candidate.Id, stoppingToken);
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogWarning("LeadOps schedule {ScheduleId} failed with {ErrorType}.", candidate.Id, error.GetType().Name);
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("LeadOps scheduler scan failed with {ErrorType}.", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

