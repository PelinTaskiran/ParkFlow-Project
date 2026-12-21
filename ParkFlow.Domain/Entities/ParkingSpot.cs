using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Domain.Entities;

/// <summary>
/// Park yeri. Eşzamanlılık jetonu (<see cref="Version"/>) burada durur: aynı yere gelen iki istek
/// iki AYRI rezervasyon satırı ekler, yani yalnızca rezervasyondaki bir jeton çakışmayı göremez.
/// İki isteğin ortak güncellediği tek satır park yeridir.
/// </summary>
public class ParkingSpot
{
    private ParkingSpot() { } // EF Core için

    public ParkingSpot(string code, VehicleType vehicleType)
    {
        Code = code;
        VehicleType = vehicleType;
    }

    public int Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public VehicleType VehicleType { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; } = 1;

    /// <summary>
    /// Rezervasyon oluşturmanın tek yolu. Version burada arttığı için artırmayı unutmak mümkün değildir.
    /// Zaman aralığı kontrolü çağırandan önce yapılmış olmalıdır.
    /// </summary>
    public Reservation Reserve(
        int userId, string plateNumber, DateTime startUtc, DateTime endUtc, decimal totalPrice, DateTime createdAtUtc)
    {
        EnsureActive();
        Version++;
        return new Reservation(Id, userId, plateNumber, startUtc, endUtc, totalPrice, createdAtUtc);
    }

    /// <summary>Rezervasyonsuz aracı yere alır. Version arttığı için aynı anda gelen rezervasyonla da çakışır.</summary>
    public ParkingSession Park(string plateNumber, DateTime enteredAtUtc)
    {
        EnsureActive();
        Version++;
        return new ParkingSession(Id, plateNumber, enteredAtUtc);
    }

    public void SetActive(bool isActive)
    {
        if (IsActive == isActive) return;
        IsActive = isActive;
        Version++;
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new ConflictException($"{Code} numaralı park yeri kullanıma kapalı.");
    }
}
