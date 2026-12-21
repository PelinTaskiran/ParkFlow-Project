using System.Text.Json;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Facade;

namespace ParkFlow.Presentation.Realtime;

/// <summary>
/// Bir rezervasyonun başlaması veya bitmesi hiçbir istek üretmez. Bu görev, zamanın değiştirdiği doluluğu
/// fark edip canlı ekrana yollar.
/// </summary>
public class OccupancyRefreshWorker(
    IServiceScopeFactory scopes, IOccupancyNotifier notifier, ILogger<OccupancyRefreshWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string? previous = null;
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var facade = scope.ServiceProvider.GetRequiredService<IParkingFacade>();
                var snapshot = await facade.GetOccupancyAsync(stoppingToken);
                var current = JsonSerializer.Serialize(snapshot.Spots);

                if (current != previous)
                    await notifier.NotifyAsync(snapshot);
                previous = current;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Doluluk yenilenemedi; bir sonraki turda tekrar denenecek.");
            }
        }
    }
}
