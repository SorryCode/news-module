using NewsModule.Application.Abstractions;
using Prometheus;

namespace NewsModule.Web.Monitoring;

/// <summary>Періодично оновлює метрику «кількість опублікованих новин» для Prometheus.</summary>
public sealed class NewsMetricsUpdater : BackgroundService
{
    private static readonly Gauge PublishedNews = Metrics.CreateGauge(
        "news_published_count",
        "Number of published news items currently visible on the site.");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NewsMetricsUpdater> _logger;

    public NewsMetricsUpdater(IServiceScopeFactory scopeFactory, ILogger<NewsMetricsUpdater> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<INewsRepository>();
                var clock = scope.ServiceProvider.GetRequiredService<IClock>();
                PublishedNews.Set(await repository.CountPublishedAsync(clock.UtcNow, stoppingToken));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося оновити метрику кількості опублікованих новин.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
