namespace ParkFlow.Domain.Repositories;

/// <summary>
/// Bir iş adımındaki tüm değişiklikleri tek transaction'da kaydeder.
/// Kayıt başarısız olursa izlenen nesneler bırakılır; sonraki okuma veritabanından taze gelir.
/// </summary>
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IParkingSpotRepository Spots { get; }
    IReservationRepository Reservations { get; }
    IParkingSessionRepository Sessions { get; }

    /// <exception cref="Exceptions.ConcurrencyException">Version uyuşmadı.</exception>
    /// <exception cref="Exceptions.ConflictException">Benzersizlik kuralı ihlal edildi.</exception>
    Task SaveChangesAsync(CancellationToken ct = default);
}
