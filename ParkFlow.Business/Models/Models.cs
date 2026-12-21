using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Models;

public record CreateReservationCommand(
    int UserId, int SpotId, string PlateNumber, VehicleType VehicleType, DateTime StartUtc, DateTime EndUtc);

public record ReservationDto(
    int Id, int SpotId, string SpotCode, int UserId, string PlateNumber,
    DateTime StartUtc, DateTime EndUtc, decimal TotalPrice, ReservationStatus Status);

public record SpotDto(int Id, string Code, VehicleType VehicleType, bool IsActive);

/// <param name="ParkingPrice">Sorgulanan aralığın park ücreti.</param>
/// <param name="ReservationFee">Park ücretine eklenen sabit rezervasyon ücreti.</param>
public record AvailableSpotDto(
    int Id, string Code, VehicleType VehicleType, decimal ParkingPrice, decimal ReservationFee)
{
    public decimal TotalPrice => ParkingPrice + ReservationFee;
}

public record TimeSlot(DateTime StartUtc, DateTime EndUtc);

/// <param name="IsOccupied">Şu anda araç var veya bir rezervasyonun saati içinde.</param>
/// <param name="Reservations">Süren ve gelecekteki rezervasyonların saatleri.</param>
public record SpotOccupancy(
    int Id, string Code, VehicleType VehicleType, bool IsOccupied, IReadOnlyList<TimeSlot> Reservations);

/// <summary>Plaka sorgusunun herkese açık cevabı. Aracın nerede durduğunu bilerek içermez.</summary>
/// <param name="CurrentPrice">Araç şu an çıksa ödenecek tutar; rezervasyonda önceden belirlenen toplam.</param>
public record VehicleStatusDto(string PlateNumber, DateTime SinceUtc, decimal CurrentPrice);

public record ParkingSessionDto(
    int Id, int SpotId, string SpotCode, string PlateNumber,
    DateTime EnteredAtUtc, DateTime? ExitedAtUtc, decimal Price);

/// <summary>Canlı ekrana giden görüntü. Herkese açıktır; plaka veya kullanıcı bilgisi içermez.</summary>
public record OccupancySnapshot(
    DateTime GeneratedAtUtc, int TotalSpots, int OccupiedSpots, IReadOnlyList<SpotOccupancy> Spots);
