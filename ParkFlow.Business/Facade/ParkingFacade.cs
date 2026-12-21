using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Models;
using ParkFlow.Business.Services;
using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Facade;

/// <summary>
/// Facade: rezervasyon, araç girişi, park yeri ve canlı duyuru alt sistemlerini tek arayüzün arkasında toplar.
/// "Doluluğu değiştiren her işlemden sonra duyur" kuralı yalnızca burada yaşar. Yetki kontrolü yapmaz.
/// </summary>
public class ParkingFacade(
    ReservationService reservations, ParkingSessionService sessions, SpotService spots, IOccupancyNotifier notifier) : IParkingFacade
{
    public Task<OccupancySnapshot> GetOccupancyAsync(CancellationToken ct = default) =>
        spots.GetOccupancyAsync(ct);

    public Task<IReadOnlyList<AvailableSpotDto>> GetAvailableSpotsAsync(
        VehicleType vehicleType, DateTime startUtc, DateTime endUtc, CancellationToken ct = default) =>
        spots.GetAvailableAsync(vehicleType, startUtc, endUtc, ct);

    public Task<ReservationDto> GetReservationAsync(int reservationId, CancellationToken ct = default) =>
        reservations.GetAsync(reservationId, ct);

    public Task<IReadOnlyList<ReservationDto>> ListReservationsAsync(int? userId, CancellationToken ct = default) =>
        reservations.ListAsync(userId, ct);

    public Task<ReservationDto> CreateReservationAsync(
        CreateReservationCommand command, CancellationToken ct = default) =>
        ThenNotifyAsync(reservations.CreateAsync(command, ct));

    public Task<ReservationDto> CancelReservationAsync(int reservationId, CancellationToken ct = default) =>
        ThenNotifyAsync(reservations.CancelAsync(reservationId, ct));

    public Task<IReadOnlyList<ParkingSessionDto>> ListParkedVehiclesAsync(CancellationToken ct = default) =>
        sessions.ListOpenAsync(ct);

    public Task<VehicleStatusDto> FindVehicleAsync(string plateNumber, CancellationToken ct = default) =>
        sessions.FindByPlateAsync(plateNumber, ct);

    public Task<ParkingSessionDto> ParkVehicleAsync(
        int spotId, string plateNumber, CancellationToken ct = default) =>
        ThenNotifyAsync(sessions.ParkAsync(spotId, plateNumber, ct));

    public Task<ParkingSessionDto> ExitVehicleAsync(int sessionId, CancellationToken ct = default) =>
        ThenNotifyAsync(sessions.ExitAsync(sessionId, ct));

    public Task<SpotDto> CreateSpotAsync(string code, VehicleType vehicleType, CancellationToken ct = default) =>
        ThenNotifyAsync(spots.CreateAsync(code, vehicleType, ct));

    public Task<SpotDto> SetSpotActiveAsync(int spotId, bool isActive, CancellationToken ct = default) =>
        ThenNotifyAsync(spots.SetActiveAsync(spotId, isActive, ct));

    private async Task<T> ThenNotifyAsync<T>(Task<T> change)
    {
        var result = await change;
        // Değişiklik artık kalıcı: istemci bağlantıyı kesse bile duyuru iptal edilmez.
        await notifier.NotifyAsync(await spots.GetOccupancyAsync(CancellationToken.None));
        return result;
    }
}
