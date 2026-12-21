using ParkFlow.Business.Models;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Business.Services;

/// <summary>Rezervasyonsuz araçların girişi ve çıkışı.</summary>
public class ParkingSessionService(IUnitOfWork unitOfWork, PricingService pricing, TimeProvider clock)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public Task<ParkingSessionDto> ParkAsync(int spotId, string plateNumber, CancellationToken ct = default)
    {
        var plate = PlateNumber.Normalize(plateNumber);

        return OptimisticRetry.ExecuteAsync(async () =>
        {
            // Rezervasyonla aynı sıra: önce yer (ve Version) okunur, sonra doluluk sorgulanır.
            var spot = await unitOfWork.Spots.GetByIdAsync(spotId, ct)
                ?? throw new NotFoundException("Park yeri bulunamadı.");
            if (await unitOfWork.Sessions.IsSpotTakenAsync(spotId, ct))
                throw new ConflictException($"{spot.Code} numaralı yer dolu.");
            // Aracın ne zaman çıkacağı bilinmez; ileri tarihli rezervasyonu da riske atmamak için yer verilmez.
            if (await unitOfWork.Reservations.HasUnfinishedAsync(spotId, UtcNow, ct))
                throw new ConflictException($"{spot.Code} numaralı yerin rezervasyonu var.");
            if (await unitOfWork.Sessions.IsPlateParkedAsync(plate, ct))
                throw new ConflictException($"{plate} plakalı araç zaten otoparkta.");

            var session = spot.Park(plate, UtcNow);
            unitOfWork.Sessions.Add(session);
            await unitOfWork.SaveChangesAsync(ct);
            return ToDto(session, spot);
        });
    }

    public Task<ParkingSessionDto> ExitAsync(int sessionId, CancellationToken ct = default) =>
        OptimisticRetry.ExecuteAsync(async () =>
        {
            var session = await unitOfWork.Sessions.GetByIdAsync(sessionId, ct)
                ?? throw new NotFoundException("Park kaydı bulunamadı.");
            var spot = (await unitOfWork.Spots.GetByIdAsync(session.ParkingSpotId, ct))!;
            var now = UtcNow;

            session.Exit(now, pricing.Calculate(spot.VehicleType, session.EnteredAtUtc, now));
            await unitOfWork.SaveChangesAsync(ct);
            return ToDto(session, spot);
        });

    public async Task<IReadOnlyList<ParkingSessionDto>> ListOpenAsync(CancellationToken ct = default) =>
        [.. (await unitOfWork.Sessions.GetOpenAsync(ct)).Select(s => ToDto(s, s.ParkingSpot!))];

    /// <summary>İçerideki aracı plakasından bulur; elle park edilenlere ve süren rezervasyonlara bakar.</summary>
    public async Task<VehicleStatusDto> FindByPlateAsync(string plateNumber, CancellationToken ct = default)
    {
        var plate = PlateNumber.Normalize(plateNumber);
        var now = UtcNow;

        var session = (await unitOfWork.Sessions.GetOpenAsync(ct)).FirstOrDefault(s => s.PlateNumber == plate);
        if (session is not null)
            return new(plate, session.EnteredAtUtc,
                pricing.Calculate(session.ParkingSpot!.VehicleType, session.EnteredAtUtc, now));

        var reservation = (await unitOfWork.Reservations.GetUnfinishedAsync(now, ct))
            .FirstOrDefault(r => r.PlateNumber == plate && r.StartUtc <= now)
            ?? throw new NotFoundException($"{plate} plakalı araç otoparkta değil.");
        return new(plate, reservation.StartUtc, reservation.TotalPrice);
    }

    private ParkingSessionDto ToDto(ParkingSession s, ParkingSpot spot) =>
        new(s.Id, spot.Id, spot.Code, s.PlateNumber, s.EnteredAtUtc, s.ExitedAtUtc,
            s.TotalPrice ?? pricing.Calculate(spot.VehicleType, s.EnteredAtUtc, UtcNow));
}
