using ParkFlow.Domain.Entities;

namespace ParkFlow.Domain.Repositories;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    void Add(T entity);
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default);
}

public interface IParkingSpotRepository : IRepository<ParkingSpot>;

public interface IReservationRepository : IRepository<Reservation>
{
    /// <summary>
    /// Yerin [startUtc, endUtc) aralığıyla kesişen aktif rezervasyonu var mı?
    /// Aralık yarı açıktır: 10:00-11:00 ile 11:00-12:00 çakışmaz.
    /// </summary>
    Task<bool> HasOverlapAsync(int spotId, DateTime startUtc, DateTime endUtc, CancellationToken ct = default);

    /// <summary>Aralıkla kesişen aktif rezervasyonu olan bütün yerlerin kimlikleri.</summary>
    Task<IReadOnlySet<int>> GetReservedSpotIdsAsync(DateTime startUtc, DateTime endUtc, CancellationToken ct = default);

    /// <summary>Süren ve gelecekteki aktif rezervasyonlar, başlangıç sırasıyla.</summary>
    Task<IReadOnlyList<Reservation>> GetUnfinishedAsync(DateTime nowUtc, CancellationToken ct = default);

    Task<bool> HasUnfinishedAsync(int spotId, DateTime nowUtc, CancellationToken ct = default);

    /// <summary><paramref name="userId"/> null ise bütün kullanıcıların rezervasyonları.</summary>
    Task<IReadOnlyList<Reservation>> GetWithSpotAsync(int? userId, CancellationToken ct = default);
}

public interface IParkingSessionRepository : IRepository<ParkingSession>
{
    /// <summary>Henüz çıkış yapmamış araçlar.</summary>
    Task<IReadOnlyList<ParkingSession>> GetOpenAsync(CancellationToken ct = default);

    Task<bool> IsSpotTakenAsync(int spotId, CancellationToken ct = default);
    Task<bool> IsPlateParkedAsync(string plateNumber, CancellationToken ct = default);
}
