using ParkFlow.Business.Models;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Business.Services;

public class ReservationService(
    IUnitOfWork unitOfWork, PricingService pricing, TimeProvider clock)
{
    private static readonly TimeSpan PastTolerance = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromDays(30);

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public Task<ReservationDto> CreateAsync(CreateReservationCommand command, CancellationToken ct = default)
    {
        ValidateRange(command.StartUtc, command.EndUtc);
        if (command.StartUtc < UtcNow - PastTolerance)
            throw new ValidationException("Başlangıç zamanı geçmişte olamaz.");
        var plate = PlateNumber.Normalize(command.PlateNumber);

        return OptimisticRetry.ExecuteAsync(async () =>
        {
            // SIRA ÖNEMLİ: önce yer (ve Version) okunur, sonra çakışma sorgulanır. Araya giren bir rezervasyon
            // ya sorguda görünür ya da Version'ı değiştirdiği için kayıtta yakalanır. Tersi sırada kaçabilir.
            var spot = await unitOfWork.Spots.GetByIdAsync(command.SpotId, ct)
                ?? throw new NotFoundException("Park yeri bulunamadı.");

            if (spot.VehicleType != command.VehicleType)
                throw new ValidationException($"{spot.Code} numaralı yer bu araç türüne uygun değil.");
            if (await unitOfWork.Users.GetByIdAsync(command.UserId, ct) is null)
                throw new NotFoundException("Kullanıcı bulunamadı.");
            if (await unitOfWork.Reservations.HasOverlapAsync(spot.Id, command.StartUtc, command.EndUtc, ct))
                throw new ConflictException($"{spot.Code} numaralı yer seçilen saatlerde dolu.");
            if (await unitOfWork.Sessions.IsSpotTakenAsync(spot.Id, ct))
                throw new ConflictException($"{spot.Code} numaralı yerde çıkış saati belli olmayan bir araç var.");

            var price = pricing.CalculateReservation(spot.VehicleType, command.StartUtc, command.EndUtc);
            var reservation = spot.Reserve(
                command.UserId, plate, command.StartUtc, command.EndUtc, price, UtcNow);

            unitOfWork.Reservations.Add(reservation);
            await unitOfWork.SaveChangesAsync(ct);
            return ToDto(reservation, spot);
        });
    }

    public Task<ReservationDto> CancelAsync(int reservationId, CancellationToken ct = default) =>
        OptimisticRetry.ExecuteAsync(async () =>
        {
            var reservation = await FindAsync(reservationId, ct);
            reservation.Cancel(UtcNow);
            await unitOfWork.SaveChangesAsync(ct);
            return await ToDtoAsync(reservation, ct);
        });

    public async Task<ReservationDto> GetAsync(int reservationId, CancellationToken ct = default) =>
        await ToDtoAsync(await FindAsync(reservationId, ct), ct);

    public async Task<IReadOnlyList<ReservationDto>> ListAsync(int? userId, CancellationToken ct = default) =>
        [.. (await unitOfWork.Reservations.GetWithSpotAsync(userId, ct)).Select(r => ToDto(r, r.ParkingSpot!))];

    internal static void ValidateRange(DateTime startUtc, DateTime endUtc)
    {
        if (endUtc <= startUtc)
            throw new ValidationException("Bitiş zamanı başlangıçtan sonra olmalı.");
        if (endUtc - startUtc > MaxDuration)
            throw new ValidationException("Rezervasyon en fazla 30 gün olabilir.");
    }

    private async Task<Reservation> FindAsync(int id, CancellationToken ct) =>
        await unitOfWork.Reservations.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Rezervasyon bulunamadı.");

    private async Task<ReservationDto> ToDtoAsync(Reservation reservation, CancellationToken ct) =>
        ToDto(reservation, (await unitOfWork.Spots.GetByIdAsync(reservation.ParkingSpotId, ct))!);

    private static ReservationDto ToDto(Reservation r, ParkingSpot spot) =>
        new(r.Id, spot.Id, spot.Code, r.UserId, r.PlateNumber, r.StartUtc, r.EndUtc, r.TotalPrice, r.Status);
}
