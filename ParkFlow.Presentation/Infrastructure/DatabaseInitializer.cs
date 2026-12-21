using ParkFlow.Business.Auth;
using ParkFlow.DataAccess;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Presentation.Infrastructure;

public static class DatabaseInitializer
{
    /// <summary>Veritabanı yoksa oluşturur; ilk yöneticiyi ve boşsa örnek park yerlerini ekler.</summary>
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ParkFlowDbContext>().Database.EnsureCreatedAsync();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var adminName = configuration["Seed:AdminUserName"];
        var adminPassword = configuration["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminName) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            adminName = adminName.Trim().ToLowerInvariant();
            if (await unitOfWork.Users.GetByUserNameAsync(adminName) is null)
            {
                var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();
                unitOfWork.Users.Add(new User(adminName, hasher.Hash(adminPassword), UserRole.Admin));
            }
        }

        if ((await unitOfWork.Spots.GetAllAsync()).Count == 0)
        {
            AddSpots("A", 16, VehicleType.Car);
            AddSpots("M", 4, VehicleType.Motorcycle);
            AddSpots("T", 2, VehicleType.Truck);
        }

        await unitOfWork.SaveChangesAsync();

        void AddSpots(string prefix, int count, VehicleType type)
        {
            for (var i = 1; i <= count; i++)
                unitOfWork.Spots.Add(new ParkingSpot($"{prefix}{i:00}", type));
        }
    }
}
