using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Models;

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
        List<SpotOccupancy>? previous = null;
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var facade = scope.ServiceProvider.GetRequiredService<IParkingFacade>();
                var snapshot = await facade.GetOccupancyAsync(stoppingToken);
                var occupied = snapshot.Spots.Where(s => s.IsOccupied).ToList();

                if (previous is null || !previous.SequenceEqual(occupied))
                    await notifier.NotifyAsync(snapshot);
                previous = occupied;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Doluluk yenilenemedi; bir sonraki turda tekrar denenecek.");
            }
        }
    }
}
