using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ParkFlow.Domain.Entities;

namespace ParkFlow.DataAccess;

public class ParkFlowDbContext(DbContextOptions<ParkFlowDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ParkingSpot> ParkingSpots => Set<ParkingSpot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // SQLite DateTime.Kind bilgisini saklamaz; okunan değerleri UTC olarak işaretle.
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(user =>
        {
            user.Property(u => u.UserName).HasMaxLength(50);
            user.HasIndex(u => u.UserName).IsUnique();
            user.Property(u => u.Role).HasConversion<string>();
        });

        model.Entity<ParkingSpot>(spot =>
        {
            spot.Property(s => s.Code).HasMaxLength(10);
            spot.HasIndex(s => s.Code).IsUnique();
            spot.Property(s => s.VehicleType).HasConversion<string>();
            // UPDATE ... WHERE Id = @id AND Version = @okunanVersion
            spot.Property(s => s.Version).IsConcurrencyToken();
        });

        model.Entity<Reservation>(reservation =>
        {
            reservation.Property(r => r.PlateNumber).HasMaxLength(12);
            reservation.Property(r => r.Status).HasConversion<string>();
            reservation.Property(r => r.Version).IsConcurrencyToken();
            reservation.HasIndex(r => new { r.ParkingSpotId, r.StartUtc, r.EndUtc });
            reservation.HasOne(r => r.ParkingSpot).WithMany()
                .HasForeignKey(r => r.ParkingSpotId).OnDelete(DeleteBehavior.Restrict);
            reservation.HasOne(r => r.User).WithMany()
                .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ParkingSession>(session =>
        {
            session.Property(s => s.PlateNumber).HasMaxLength(12);
            session.Property(s => s.Version).IsConcurrencyToken();
            // Bir plaka aynı anda tek yerde olabilir. Farklı yerlere gelen iki istek ayrı Version'lara
            // baktığı için bunu Version değil, bu indeks korur.
            session.HasIndex(s => s.PlateNumber).IsUnique().HasFilter("\"ExitedAtUtc\" IS NULL");
            session.HasOne(s => s.ParkingSpot).WithMany()
                .HasForeignKey(s => s.ParkingSpotId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
