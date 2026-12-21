namespace ParkFlow.Business.Pricing;

/// <summary>Factory Method'un ürünü (Product).</summary>
public interface ITariff
{
    decimal Calculate(TimeSpan duration);
}
