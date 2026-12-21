using ParkFlow.Business.Models;
using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Facade;

/// <summary>Presentation'ın otopark işlemleri için tek giriş noktası. Facade ve onu saran Proxy uygular.</summary>
public interface IParkingFacade
{
    Task<OccupancySnapshot> GetOccupancyAsync(CancellationToken ct = default);

    Task<IReadOnlyList<AvailableSpotDto>> GetAvailableSpotsAsync(
        VehicleType vehicleType, DateTime startUtc, DateTime endUtc, CancellationToken ct = default);

    Task<ReservationDto> CreateReservationAsync(CreateReservationCommand command, CancellationToken ct = default);
    Task<ReservationDto> GetReservationAsync(int reservationId, CancellationToken ct = default);

    /// <summary><paramref name="userId"/> null ise herkesin rezervasyonları.</summary>
    Task<IReadOnlyList<ReservationDto>> ListReservationsAsync(int? userId, CancellationToken ct = default);

    Task<ReservationDto> CancelReservationAsync(int reservationId, CancellationToken ct = default);
    Task<VehicleStatusDto> FindVehicleAsync(string plateNumber, CancellationToken ct = default);

    /// <summary>Aracı şimdi yere alır; süre bu andan itibaren işler.</summary>
    Task<ParkingSessionDto> ParkVehicleAsync(int spotId, string plateNumber, CancellationToken ct = default);

    Task<ParkingSessionDto> ExitVehicleAsync(int sessionId, CancellationToken ct = default);
    Task<IReadOnlyList<ParkingSessionDto>> ListParkedVehiclesAsync(CancellationToken ct = default);

    Task<SpotDto> CreateSpotAsync(string code, VehicleType vehicleType, CancellationToken ct = default);
    Task<SpotDto> SetSpotActiveAsync(int spotId, bool isActive, CancellationToken ct = default);
}
