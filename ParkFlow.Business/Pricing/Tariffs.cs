namespace ParkFlow.Business.Pricing;

/// <summary>Başlayan her saat 20 TL.</summary>
public class MotorcycleTariff : ITariff
{
    private const decimal HourlyRate = 20m;

    public decimal Calculate(TimeSpan duration) => (decimal)Math.Ceiling(duration.TotalHours) * HourlyRate;
}

/// <summary>
/// Kademeli: süre hangi kademeye giriyorsa o ücret alınır (ör. 2 saat, 3 saatlik kademeden 150 TL).
/// 24 saati aşan sürede her tam gün 700 TL, kalan süre yeniden kademeden hesaplanır.
/// </summary>
public class CarTariff : ITariff
{
    private static readonly (int UpToHours, decimal Price)[] Tiers =
        [(1, 50m), (3, 150m), (6, 270m), (12, 450m), (24, 700m)];

    private static readonly decimal DailyPrice = Tiers[^1].Price;

    public decimal Calculate(TimeSpan duration)
    {
        var fullDays = duration.Days;
        var rest = duration - TimeSpan.FromDays(fullDays);
        if (fullDays > 0 && rest == TimeSpan.Zero) return fullDays * DailyPrice;

        return fullDays * DailyPrice + Tiers.First(tier => rest <= TimeSpan.FromHours(tier.UpToHours)).Price;
    }
}

/// <summary>Başlayan her saat 100 TL, en az 2 saat ücretlendirilir.</summary>
public class TruckTariff : ITariff
{
    private const decimal HourlyRate = 100m;
    private const int MinimumHours = 2;

    public decimal Calculate(TimeSpan duration) =>
        Math.Max((decimal)Math.Ceiling(duration.TotalHours), MinimumHours) * HourlyRate;
}
