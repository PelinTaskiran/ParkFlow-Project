using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ParkFlow.Business.Models;
using ParkFlow.Business.Pricing;
using ParkFlow.Business.Services;
using ParkFlow.DataAccess;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Tests;

public sealed class FixedClock(DateTime utcNow) : TimeProvider
{
    public DateTime Now { get; set; } = utcNow;
    public override DateTimeOffset GetUtcNow() => new(Now);
}

/// <summary>Her test için ayrı, gerçek bir SQLite dosyası. Her oturum kendi DbContext'ini alır.</summary>
public sealed class TestDatabase : IDisposable
{
    public static readonly DateTime Today = new(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"parkflow-{Guid.NewGuid():N}.db");
    private readonly List<ParkFlowDbContext> _contexts = [];

    public static PricingService Pricing { get; } =
        new([new MotorcycleTariffCreator(), new CarTariffCreator(), new TruckTariffCreator()]);

    public FixedClock Clock { get; } = new(Today);
    public int UserId { get; }
    public int CarSpotId { get; }
    public int TruckSpotId { get; }

    public TestDatabase()
    {
        var context = NewContext();
        context.Database.EnsureCreated();
        var user = new User("ayse", "-", UserRole.Customer);
        var car = new ParkingSpot("A01", VehicleType.Car);
        var truck = new ParkingSpot("T01", VehicleType.Truck);
        context.AddRange(user, car, truck);
        context.SaveChanges();
        (UserId, CarSpotId, TruckSpotId) = (user.Id, car.Id, truck.Id);
    }

    public ParkFlowDbContext NewContext()
    {
        var context = new ParkFlowDbContext(
            new DbContextOptionsBuilder<ParkFlowDbContext>().UseSqlite($"Data Source={_path}").Options);
        lock (_contexts) _contexts.Add(context);
        return context;
    }

    public IUnitOfWork NewUnitOfWork() => new UnitOfWork(NewContext());

    public ReservationService NewReservations(IUnitOfWork? unitOfWork = null) => new(
        unitOfWork ?? NewUnitOfWork(),
        Pricing,
        Clock);

    public ParkingSessionService NewSessions(IUnitOfWork? unitOfWork = null) =>
        new(unitOfWork ?? NewUnitOfWork(), Pricing, Clock);

    public SpotService NewSpots(IUnitOfWork? unitOfWork = null) => new(unitOfWork ?? NewUnitOfWork(), Pricing, Clock);

    /// <summary>Bugün verilen saatler (UTC) için A01'e rezervasyon isteği.</summary>
    public CreateReservationCommand Request(int startHour, int endHour) => new(
        UserId, CarSpotId, "34 abc 123", VehicleType.Car,
        Today.Date.AddHours(startHour), Today.Date.AddHours(endHour));

    public void Dispose()
    {
        foreach (var context in _contexts) context.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }
}

/// <summary>Kayıttan hemen önce araya başka bir işlem sokar; yarış durumunu tekrarlanabilir yapar.</summary>
public sealed class InterferingUnitOfWork(IUnitOfWork inner, Func<int, Task> beforeSave) : IUnitOfWork
{
    public int SaveAttempts { get; private set; }
    public IUserRepository Users => inner.Users;
    public IParkingSpotRepository Spots => inner.Spots;
    public IReservationRepository Reservations => inner.Reservations;
    public IParkingSessionRepository Sessions => inner.Sessions;

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await beforeSave(++SaveAttempts);
        await inner.SaveChangesAsync(ct);
    }
}
