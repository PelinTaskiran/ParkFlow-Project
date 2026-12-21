using ParkFlow.Domain.Enums;

namespace ParkFlow.Presentation.Contracts;

public record CredentialsRequest(string UserName, string Password);

/// <param name="UserId">Boşsa isteği yapan kullanıcı. Başkası adına yalnızca yönetici rezervasyon açabilir.</param>
/// <param name="StartTime">Saat dilimiyle gönderin: 2026-12-21T15:00:00+03:00</param>
public record CreateReservationRequest(
    int SpotId, string PlateNumber, VehicleType VehicleType,
    DateTimeOffset StartTime, DateTimeOffset EndTime, int? UserId = null);

public record ParkVehicleRequest(int SpotId, string PlateNumber);

public record CreateSpotRequest(string Code, VehicleType VehicleType);

public record SetSpotActiveRequest(bool IsActive);
