using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Pricing;

/// <summary>
/// Factory Method'un yaratıcısı (Creator). Ücret hesabı hangi tarifenin üretildiğini bilmez;
/// kararı <see cref="CreateTariff"/> metodunu ezen alt sınıf verir.
/// </summary>
public abstract class TariffCreator
{
    public abstract VehicleType VehicleType { get; }

    protected abstract ITariff CreateTariff(); // factory method

    public decimal CalculatePrice(DateTime startUtc, DateTime endUtc) =>
        CreateTariff().Calculate(endUtc - startUtc);
}

public class MotorcycleTariffCreator : TariffCreator
{
    public override VehicleType VehicleType => VehicleType.Motorcycle;
    protected override ITariff CreateTariff() => new MotorcycleTariff();
}

public class CarTariffCreator : TariffCreator
{
    public override VehicleType VehicleType => VehicleType.Car;
    protected override ITariff CreateTariff() => new CarTariff();
}

public class TruckTariffCreator : TariffCreator
{
    public override VehicleType VehicleType => VehicleType.Truck;
    protected override ITariff CreateTariff() => new TruckTariff();
}
