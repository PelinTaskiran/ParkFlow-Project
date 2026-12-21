using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Tests;

public sealed class ReservationTests : IDisposable
{
    private readonly TestDatabase _db = new();
    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData(10, 12, true)]  // aynı aralık
    [InlineData(9, 11, true)]   // başından taşar
    [InlineData(11, 13, true)]  // sonundan taşar
    [InlineData(9, 13, true)]   // tamamen kapsar
    [InlineData(12, 14, false)] // bitişik, sonra
    [InlineData(8, 10, false)]  // bitişik, önce
    public async Task Zaman_araligi_kontrolu(int startHour, int endHour, bool conflicts)
    {
        await _db.NewReservations().CreateAsync(_db.Request(10, 12));
        var second = () => _db.NewReservations().CreateAsync(_db.Request(startHour, endHour));

        if (conflicts) await Assert.ThrowsAsync<ConflictException>(second);
        else Assert.True((await second()).Id > 0);
    }

    [Fact]
    public async Task Iptal_edilen_aralik_yeniden_rezerve_edilebilir()
    {
        var first = await _db.NewReservations().CreateAsync(_db.Request(10, 12));
        await _db.NewReservations().CancelAsync(first.Id);

        Assert.True((await _db.NewReservations().CreateAsync(_db.Request(10, 12))).Id > first.Id);
    }

    [Fact]
    public async Task Gecersiz_istekler_reddedilir()
    {
        var service = _db.NewReservations();
        var valid = _db.Request(10, 12);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(_db.Request(12, 10)));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(_db.Request(6, 10)));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(valid with { PlateNumber = "!" }));
        await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateAsync(valid with { VehicleType = VehicleType.Truck }));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(valid with { SpotId = 999 }));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(valid with { UserId = 999 }));
    }

    [Fact]
    public async Task Doluluk_rezervasyon_saatine_gore_degisir()
    {
        await _db.NewReservations().CreateAsync(_db.Request(10, 12));

        Assert.Equal(0, (await _db.NewSpots().GetOccupancyAsync()).OccupiedSpots);
        _db.Clock.Now = TestDatabase.Today.Date.AddHours(10);
        Assert.Equal(1, (await _db.NewSpots().GetOccupancyAsync()).OccupiedSpots);
        _db.Clock.Now = TestDatabase.Today.Date.AddHours(12);
        Assert.Equal(0, (await _db.NewSpots().GetOccupancyAsync()).OccupiedSpots);
    }

    [Fact]
    public async Task Okunan_tarihler_UTC_ve_plaka_duzenlenmis_gelir()
    {
        var created = await _db.NewReservations().CreateAsync(_db.Request(10, 12));
        var read = await _db.NewReservations().GetAsync(created.Id);

        Assert.Equal(DateTimeKind.Utc, read.StartUtc.Kind);
        Assert.Equal("34ABC123", read.PlateNumber);
    }

    [Fact]
    public async Task Musait_yerler_dolu_ve_farkli_turdeki_yerleri_icermez()
    {
        var day = TestDatabase.Today.Date;
        Assert.Single(await _db.NewSpots().GetAvailableAsync(VehicleType.Car, day.AddHours(10), day.AddHours(12)));

        await _db.NewReservations().CreateAsync(_db.Request(10, 12));

        Assert.Empty(await _db.NewSpots().GetAvailableAsync(VehicleType.Car, day.AddHours(11), day.AddHours(13)));
        Assert.Single(await _db.NewSpots().GetAvailableAsync(VehicleType.Car, day.AddHours(12), day.AddHours(13)));
    }

    [Fact]
    public async Task Ayni_kodla_ikinci_yer_acilamaz() =>
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSpots().CreateAsync("a01", VehicleType.Car));
}
