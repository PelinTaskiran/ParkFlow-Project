using ParkFlow.Business.Models;

namespace ParkFlow.Business.Abstractions;

/// <summary>
/// Adapter deseninin hedef (Target) arayüzü. Business doluluğu "duyurmak" ister, SignalR'ı bilmez.
/// Uygulama hata fırlatmamalıdır: duyuru, kaydedilmiş bir rezervasyonu başarısız gösteremez.
/// </summary>
public interface IOccupancyNotifier
{
    Task NotifyAsync(OccupancySnapshot snapshot);
}
