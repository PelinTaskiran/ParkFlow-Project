using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Models;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Business.Facade;

/// <summary>
/// Protection Proxy: gerçek Facade ile aynı arayüzü uygular, çağrıyı ancak yetki varsa iletir.
/// İş kuralı içermez. Rol ve sahiplik kuralları yalnızca buradadır.
/// </summary>
public class ParkingFacadeProtectionProxy(IParkingFacade inner, ICurrentUser currentUser) : IParkingFacade
{
    // Herkese açık
    public Task<OccupancySnapshot> GetOccupancyAsync(CancellationToken ct = default) =>
        inner.GetOccupancyAsync(ct);

    public Task<IReadOnlyList<AvailableSpotDto>> GetAvailableSpotsAsync(
        VehicleType vehicleType, DateTime startUtc, DateTime endUtc, CancellationToken ct = default) =>
        inner.GetAvailableSpotsAsync(vehicleType, startUtc, endUtc, ct);

    public Task<VehicleStatusDto> FindVehicleAsync(string plateNumber, CancellationToken ct = default) =>
        inner.FindVehicleAsync(plateNumber, ct);

    // Sahibi veya yönetici
    public async Task<ReservationDto> CreateReservationAsync(
        CreateReservationCommand command, CancellationToken ct = default)
    {
        RequireOwnerOrAdmin(command.UserId);
        return await inner.CreateReservationAsync(command, ct);
    }

    public async Task<ReservationDto> GetReservationAsync(int reservationId, CancellationToken ct = default)
    {
        RequireLogin();
        var reservation = await inner.GetReservationAsync(reservationId, ct);
        RequireOwnerOrAdmin(reservation.UserId);
        return reservation;
    }

    public async Task<ReservationDto> CancelReservationAsync(int reservationId, CancellationToken ct = default)
    {
        await GetReservationAsync(reservationId, ct); // sahiplik kontrolü
        return await inner.CancelReservationAsync(reservationId, ct);
    }

    public async Task<IReadOnlyList<ReservationDto>> ListReservationsAsync(
        int? userId, CancellationToken ct = default)
    {
        if (userId is { } ownerId) RequireOwnerOrAdmin(ownerId);
        else RequireAdmin();
        return await inner.ListReservationsAsync(userId, ct);
    }

    // Yalnızca yönetici
    public async Task<ParkingSessionDto> ParkVehicleAsync(
        int spotId, string plateNumber, CancellationToken ct = default)
    {
        RequireAdmin();
        return await inner.ParkVehicleAsync(spotId, plateNumber, ct);
    }

    public async Task<ParkingSessionDto> ExitVehicleAsync(int sessionId, CancellationToken ct = default)
    {
        RequireAdmin();
        return await inner.ExitVehicleAsync(sessionId, ct);
    }

    public async Task<IReadOnlyList<ParkingSessionDto>> ListParkedVehiclesAsync(CancellationToken ct = default)
    {
        RequireAdmin();
        return await inner.ListParkedVehiclesAsync(ct);
    }

    public async Task<SpotDto> CreateSpotAsync(string code, VehicleType vehicleType, CancellationToken ct = default)
    {
        RequireAdmin();
        return await inner.CreateSpotAsync(code, vehicleType, ct);
    }

    public async Task<SpotDto> SetSpotActiveAsync(int spotId, bool isActive, CancellationToken ct = default)
    {
        RequireAdmin();
        return await inner.SetSpotActiveAsync(spotId, isActive, ct);
    }

    private void RequireLogin()
    {
        if (currentUser.UserId is null)
            throw new UnauthenticatedException("Bu işlem için giriş yapmalısınız.");
    }

    private void RequireAdmin()
    {
        RequireLogin();
        if (currentUser.Role != UserRole.Admin)
            throw new AccessDeniedException("Bu işlem için yönetici yetkisi gerekir.");
    }

    private void RequireOwnerOrAdmin(int ownerId)
    {
        RequireLogin();
        if (currentUser.UserId != ownerId && currentUser.Role != UserRole.Admin)
            throw new AccessDeniedException("Başka bir kullanıcının rezervasyonuna erişemezsiniz.");
    }
}
