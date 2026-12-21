using Microsoft.AspNetCore.SignalR;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Models;

namespace ParkFlow.Presentation.Realtime;

/// <summary>
/// Adapter: Business'ın beklediği <see cref="IOccupancyNotifier"/> arayüzünü (Target),
/// SignalR'ın <see cref="IHubContext{THub}"/> arayüzüne (Adaptee) çevirir.
/// </summary>
public class SignalROccupancyNotifier(
    IHubContext<OccupancyHub> hub, ILogger<SignalROccupancyNotifier> logger) : IOccupancyNotifier
{
    public const string EventName = "occupancyChanged";

    public async Task NotifyAsync(OccupancySnapshot snapshot)
    {
        try
        {
            await hub.Clients.All.SendAsync(EventName, snapshot);
        }
        catch (Exception ex)
        {
            // Rezervasyon çoktan kaydedildi; duyuru hatası isteği başarısız göstermemeli.
            logger.LogWarning(ex, "Doluluk duyurusu gönderilemedi.");
        }
    }
}
