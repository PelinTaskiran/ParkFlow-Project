using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Domain.Entities;

/// <summary>Rezervasyonsuz giriş. Çıkış saati belli olmadığından araç çıkana kadar yer dolu sayılır.</summary>
public class ParkingSession
{
    private ParkingSession() { } // EF Core için

    internal ParkingSession(int parkingSpotId, string plateNumber, DateTime enteredAtUtc)
    {
        ParkingSpotId = parkingSpotId;
        PlateNumber = plateNumber;
        EnteredAtUtc = enteredAtUtc;
    }

    public int Id { get; private set; }
    public int ParkingSpotId { get; private set; }
    public ParkingSpot? ParkingSpot { get; private set; }
    public string PlateNumber { get; private set; } = string.Empty;
    public DateTime EnteredAtUtc { get; private set; }
    public DateTime? ExitedAtUtc { get; private set; }
    public decimal? TotalPrice { get; private set; }

    /// <summary>Aynı aracın iki kez çıkış yapmasını önleyen iyimser eşzamanlılık jetonu.</summary>
    public int Version { get; private set; } = 1;

    public void Exit(DateTime exitedAtUtc, decimal totalPrice)
    {
        if (ExitedAtUtc is not null)
            throw new ConflictException("Bu araç zaten çıkış yapmış.");

        ExitedAtUtc = exitedAtUtc;
        TotalPrice = totalPrice;
        Version++;
    }
}
