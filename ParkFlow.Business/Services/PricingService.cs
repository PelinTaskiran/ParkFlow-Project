using ParkFlow.Business.Pricing;
using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Services;

/// <summary>Araç türüne uygun yaratıcıyı bulur. Tarifeyi üretmek yaratıcının işidir.</summary>
public class PricingService(IEnumerable<TariffCreator> creators)
{
    public decimal Calculate(VehicleType vehicleType, DateTime startUtc, DateTime endUtc) =>
        creators.Single(c => c.VehicleType == vehicleType).CalculatePrice(startUtc, endUtc);
}
