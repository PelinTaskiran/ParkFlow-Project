using ParkFlow.Business.Models;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Business.Services;

public class SpotService(IUnitOfWork unitOfWork, PricingService pricing, TimeProvider clock)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<OccupancySnapshot> GetOccupancyAsync(CancellationToken ct = default)
    {
        var now = UtcNow;
        var reservations = (await unitOfWork.Reservations.GetUnfinishedAsync(now, ct)).ToLookup(r => r.ParkingSpotId);
        var parked = (await unitOfWork.Sessions.GetOpenAsync(ct)).Select(s => s.ParkingSpotId).ToHashSet();
        var spots = (await unitOfWork.Spots.GetAllAsync(ct))
            .Where(s => s.IsActive)
            .OrderBy(s => s.Code, StringComparer.Ordinal)
            .Select(s => new SpotOccupancy(
                s.Id, s.Code, s.VehicleType,
                parked.Contains(s.Id) || reservations[s.Id].Any(r => r.StartUtc <= now),
                [.. reservations[s.Id].Select(r => new TimeSlot(r.StartUtc, r.EndUtc))]))
            .ToList();

        return new OccupancySnapshot(now, spots.Count, spots.Count(s => s.IsOccupied), spots);
    }

    public async Task<IReadOnlyList<AvailableSpotDto>> GetAvailableAsync(
        VehicleType vehicleType, DateTime startUtc, DateTime endUtc, CancellationToken ct = default)
    {
        ReservationService.ValidateRange(startUtc, endUtc);
        var reserved = await unitOfWork.Reservations.GetReservedSpotIdsAsync(startUtc, endUtc, ct);
        var taken = (await unitOfWork.Sessions.GetOpenAsync(ct)).Select(s => s.ParkingSpotId).ToHashSet();

        var price = pricing.Calculate(vehicleType, startUtc, endUtc);

        return [.. (await unitOfWork.Spots.GetAllAsync(ct))
            .Where(s => s.IsActive && s.VehicleType == vehicleType && !reserved.Contains(s.Id) && !taken.Contains(s.Id))
            .OrderBy(s => s.Code, StringComparer.Ordinal)
            .Select(s => new AvailableSpotDto(s.Id, s.Code, s.VehicleType, price, PricingService.ReservationFee))];
    }

    public async Task<SpotDto> CreateAsync(string code, VehicleType vehicleType, CancellationToken ct = default)
    {
        code = code.Trim().ToUpperInvariant();
        if (code.Length is < 1 or > 10)
            throw new ValidationException("Park yeri kodu 1-10 karakter olmalı.");

        var spot = new ParkingSpot(code, vehicleType);
        unitOfWork.Spots.Add(spot);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(spot);
    }

    public Task<SpotDto> SetActiveAsync(int spotId, bool isActive, CancellationToken ct = default) =>
        OptimisticRetry.ExecuteAsync(async () =>
        {
            // Rezervasyonla aynı sıra: önce Version okunur, sonra kontrol yapılır.
            var spot = await unitOfWork.Spots.GetByIdAsync(spotId, ct)
                ?? throw new NotFoundException("Park yeri bulunamadı.");
            if (!isActive && await unitOfWork.Reservations.HasUnfinishedAsync(spotId, UtcNow, ct))
                throw new ConflictException($"{spot.Code} numaralı yerin bitmemiş rezervasyonu var, kapatılamaz.");
            if (!isActive && await unitOfWork.Sessions.IsSpotTakenAsync(spotId, ct))
                throw new ConflictException($"{spot.Code} numaralı yerde araç var, kapatılamaz.");

            spot.SetActive(isActive);
            await unitOfWork.SaveChangesAsync(ct);
            return ToDto(spot);
        });

    private static SpotDto ToDto(ParkingSpot s) => new(s.Id, s.Code, s.VehicleType, s.IsActive);
}
