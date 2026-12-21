using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Auth;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Pricing;
using ParkFlow.Business.Services;
using ParkFlow.DataAccess;
using ParkFlow.Domain.Repositories;
using ParkFlow.Presentation.Auth;
using ParkFlow.Presentation.Realtime;

namespace ParkFlow.Presentation.Infrastructure;

/// <summary>Composition root: arayüzlerin gerçek sınıflara bağlandığı tek yer.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddParkFlow(this IServiceCollection services, IConfiguration configuration)
    {
        // DataAccess
        services.AddDbContext<ParkFlowDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("ParkFlow")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Business
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<PasswordHasher>();
        services.AddScoped<AuthService>();
        services.AddScoped<ReservationService>();
        services.AddScoped<ParkingSessionService>();
        services.AddScoped<SpotService>();
        services.AddSingleton<PricingService>();

        // Factory Method: yeni araç türü = yeni tarife + yaratıcı + buraya bir satır
        services.AddSingleton<TariffCreator, MotorcycleTariffCreator>();
        services.AddSingleton<TariffCreator, CarTariffCreator>();
        services.AddSingleton<TariffCreator, TruckTariffCreator>();

        // Facade + Protection Proxy: IParkingFacade isteyen herkes proxy'yi alır.
        services.AddScoped<ParkingFacade>();
        services.AddScoped<IParkingFacade>(provider => new ParkingFacadeProtectionProxy(
            provider.GetRequiredService<ParkingFacade>(),
            provider.GetRequiredService<ICurrentUser>()));
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        // Adapter: Business'ın duyuru arayüzü -> SignalR
        services.AddSingleton<IOccupancyNotifier, SignalROccupancyNotifier>();
        services.AddHostedService<OccupancyRefreshWorker>();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtSettings>();
        if (jwt is null || Encoding.UTF8.GetByteCount(jwt.Key ?? "") < 32)
            throw new InvalidOperationException(
                "Jwt:Key en az 32 bayt olmalı. Development dışında Jwt__Key ortam değişkeniyle verin.");

        services.AddSingleton(jwt);
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();
        services.AddAuthorization();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = jwt.SigningKey,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30)
            };
        });

        return services;
    }
}
