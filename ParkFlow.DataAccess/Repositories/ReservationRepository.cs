using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess.Repositories;

public class ReservationRepository(ParkFlowDbContext context)
    : Repository<Reservation>(context), IReservationRepository
{
    private IQueryable<Reservation> Active =>
        Set.AsNoTracking().Where(r => r.Status == ReservationStatus.Active);

    public Task<bool> HasOverlapAsync(
        int spotId, DateTime startUtc, DateTime endUtc, CancellationToken ct = default) =>
        Overlapping(startUtc, endUtc).AnyAsync(r => r.ParkingSpotId == spotId, ct);

    public async Task<IReadOnlySet<int>> GetReservedSpotIdsAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken ct = default) =>
        await Overlapping(startUtc, endUtc).Select(r => r.ParkingSpotId).ToHashSetAsync(ct);

    public async Task<IReadOnlyList<Reservation>> GetUnfinishedAsync(DateTime nowUtc, CancellationToken ct = default) =>
        await Active.Where(r => r.EndUtc > nowUtc).OrderBy(r => r.StartUtc).ToListAsync(ct);

    public Task<bool> HasUnfinishedAsync(int spotId, DateTime nowUtc, CancellationToken ct = default) =>
        Active.AnyAsync(r => r.ParkingSpotId == spotId && r.EndUtc > nowUtc, ct);

    public async Task<IReadOnlyList<Reservation>> GetWithSpotAsync(int? userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Include(r => r.ParkingSpot)
            .Where(r => userId == null || r.UserId == userId)
            .OrderByDescending(r => r.StartUtc)
            .ToListAsync(ct);

    // İki yarı açık aralık ancak her biri diğeri bitmeden başlıyorsa kesişir.
    private IQueryable<Reservation> Overlapping(DateTime startUtc, DateTime endUtc) =>
        Active.Where(r => r.StartUtc < endUtc && startUtc < r.EndUtc);
}
