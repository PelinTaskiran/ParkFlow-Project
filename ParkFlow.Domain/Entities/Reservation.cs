using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Domain.Entities;

public class Reservation
{
    private Reservation() { } // EF Core için

    internal Reservation(
        int parkingSpotId, int userId, string plateNumber,
        DateTime startUtc, DateTime endUtc, decimal totalPrice, DateTime createdAtUtc)
    {
        ParkingSpotId = parkingSpotId;
        UserId = userId;
        PlateNumber = plateNumber;
        StartUtc = startUtc;
        EndUtc = endUtc;
        TotalPrice = totalPrice;
        CreatedAtUtc = createdAtUtc;
    }

    public int Id { get; private set; }
    public int ParkingSpotId { get; private set; }
    public ParkingSpot? ParkingSpot { get; private set; }
    public int UserId { get; private set; }
    public User? User { get; private set; }
    public string PlateNumber { get; private set; } = string.Empty;
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public decimal TotalPrice { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public ReservationStatus Status { get; private set; } = ReservationStatus.Active;

    /// <summary>Aynı rezervasyonun iki kez iptal edilmesini önleyen iyimser eşzamanlılık jetonu.</summary>
    public int Version { get; private set; } = 1;

    public void Cancel(DateTime nowUtc)
    {
        if (Status == ReservationStatus.Cancelled)
            throw new ConflictException("Rezervasyon zaten iptal edilmiş.");
        if (EndUtc <= nowUtc)
            throw new ConflictException("Süresi dolmuş rezervasyon iptal edilemez.");

        Status = ReservationStatus.Cancelled;
        Version++;
    }
}
