using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess.Repositories;

public class ParkingSessionRepository(ParkFlowDbContext context)
    : Repository<ParkingSession>(context), IParkingSessionRepository
{
    private IQueryable<ParkingSession> Open => Set.AsNoTracking().Where(s => s.ExitedAtUtc == null);

    public async Task<IReadOnlyList<ParkingSession>> GetOpenAsync(CancellationToken ct = default) =>
        await Open.Include(s => s.ParkingSpot).OrderBy(s => s.EnteredAtUtc).ToListAsync(ct);

    public Task<bool> IsSpotTakenAsync(int spotId, CancellationToken ct = default) =>
        Open.AnyAsync(s => s.ParkingSpotId == spotId, ct);

    public Task<bool> IsPlateParkedAsync(string plateNumber, CancellationToken ct = default) =>
        Open.AnyAsync(s => s.PlateNumber == plateNumber, ct);
}
