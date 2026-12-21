using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ParkFlow.DataAccess.Repositories;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess;

public class UnitOfWork(ParkFlowDbContext context) : IUnitOfWork
{
    private const int SqliteUniqueConstraint = 2067;

    public IUserRepository Users { get; } = new UserRepository(context);
    public IParkingSpotRepository Spots { get; } = new ParkingSpotRepository(context);
    public IReservationRepository Reservations { get; } = new ReservationRepository(context);
    public IParkingSessionRepository Sessions { get; } = new ParkingSessionRepository(context);

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Bayat nesneler bırakılmazsa yeniden deneme yine eski Version'ı kullanır.
            context.ChangeTracker.Clear();
            throw new ConcurrencyException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            context.ChangeTracker.Clear();
            throw new ConflictException("Aynı ada, koda veya plakaya sahip bir kayıt zaten var.", ex);
        }
    }
}
