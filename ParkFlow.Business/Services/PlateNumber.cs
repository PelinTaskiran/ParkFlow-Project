using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Business.Services;

internal static class PlateNumber
{
    public static string Normalize(string plateNumber)
    {
        var plate = plateNumber.Replace(" ", "").ToUpperInvariant();
        if (plate.Length is < 2 or > 12 || !plate.All(char.IsLetterOrDigit))
            throw new ValidationException("Plaka 2-12 harf veya rakamdan oluşmalı.");
        return plate;
    }
}
