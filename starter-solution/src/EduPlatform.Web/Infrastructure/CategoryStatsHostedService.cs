using EduPlatform.Persistence.Admin;

namespace EduPlatform.Web.Infrastructure;

/// <summary>
/// Refreshes the CategoryStats rollup at startup and then every 15 minutes (Ch.20 §20.5 / §20.8).
/// A plain BackgroundService stands in for Quartz.NET in the tutorial.
/// Each run gets its own DI scope because DbContext is scoped.
/// </summary>
public class CategoryStatsHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<CategoryStatsHostedService> _log;

    public CategoryStatsHostedService(IServiceScopeFactory scopes, ILogger<CategoryStatsHostedService> log)
    {
        _scopes = scopes;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var refresher = scope.ServiceProvider.GetRequiredService<CategoryStatsRefresher>();
                var rows = await refresher.RefreshAsync(stoppingToken);
                _log.LogInformation("CategoryStats refreshed ({Rows} categories)", rows);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Never let a failed refresh kill the host; the next tick retries.
                _log.LogWarning(ex, "CategoryStats refresh failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
