using ParkFlow.Business.Pricing;
using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Services;

/// <summary>Araç türüne uygun yaratıcıyı bulur. Tarifeyi üretmek yaratıcının işidir.</summary>
public class PricingService(IEnumerable<TariffCreator> creators)
{
    /// <summary>Yeri önceden ayırtmanın sabit bedeli (TL). Araç türünden ve süreden bağımsızdır.</summary>
    public const decimal ReservationFee = 150m;

    public decimal Calculate(VehicleType vehicleType, DateTime startUtc, DateTime endUtc) =>
        creators.Single(c => c.VehicleType == vehicleType).CalculatePrice(startUtc, endUtc);

    public decimal CalculateReservation(VehicleType vehicleType, DateTime startUtc, DateTime endUtc) =>
        Calculate(vehicleType, startUtc, endUtc) + ReservationFee;
}
