using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Tests;

public sealed class ParkingSessionTests : IDisposable
{
    private readonly TestDatabase _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Park_edilen_arac_dolu_gorunur_ve_ucret_sureyle_artar()
    {
        var session = await _db.NewSessions().ParkAsync(_db.CarSpotId, "34 abc 123");

        Assert.Equal(1, (await _db.NewSpots().GetOccupancyAsync()).OccupiedSpots);
        var status = await _db.NewSessions().FindByPlateAsync("34ABC123");
        Assert.Equal(TestDatabase.Today, status.SinceUtc);
        Assert.Equal(50m, status.CurrentPrice);

        _db.Clock.Now = TestDatabase.Today.AddHours(2);
        Assert.Equal(150m, (await _db.NewSessions().FindByPlateAsync("34 abc 123")).CurrentPrice);

        var receipt = await _db.NewSessions().ExitAsync(session.Id);
        Assert.Equal(150m, receipt.Price);
        Assert.Equal(0, (await _db.NewSpots().GetOccupancyAsync()).OccupiedSpots);
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSessions().ExitAsync(session.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _db.NewSessions().FindByPlateAsync("34ABC123"));
    }

    [Fact]
    public async Task Suren_rezervasyon_da_plakayla_bulunur()
    {
        await _db.NewReservations().CreateAsync(_db.Request(10, 12));
        await Assert.ThrowsAsync<NotFoundException>(() => _db.NewSessions().FindByPlateAsync("34ABC123"));

        _db.Clock.Now = TestDatabase.Today.Date.AddHours(11);
        Assert.Equal(150m, (await _db.NewSessions().FindByPlateAsync("34ABC123")).CurrentPrice);
    }

    [Fact]
    public async Task Dolu_yere_ve_rezerve_yere_park_edilemez()
    {
        await _db.NewSessions().ParkAsync(_db.CarSpotId, "34A1");
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSessions().ParkAsync(_db.CarSpotId, "34A2"));
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewReservations().CreateAsync(_db.Request(20, 21)));
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSpots().SetActiveAsync(_db.CarSpotId, false));
        Assert.Empty(await _db.NewSpots().GetAvailableAsync(
            VehicleType.Car, TestDatabase.Today.AddHours(5), TestDatabase.Today.AddHours(6)));
    }

    [Fact]
    public async Task Rezervasyonu_olan_yere_park_edilemez()
    {
        await _db.NewReservations().CreateAsync(_db.Request(20, 21));
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSessions().ParkAsync(_db.CarSpotId, "34A1"));
    }

    [Fact]
    public async Task Ayni_plaka_iki_yere_park_edilemez_cikinca_yeniden_girebilir()
    {
        var first = await _db.NewSessions().ParkAsync(_db.CarSpotId, "34A1");
        await Assert.ThrowsAsync<ConflictException>(() => _db.NewSessions().ParkAsync(_db.TruckSpotId, "34 a1"));

        await _db.NewSessions().ExitAsync(first.Id);
        Assert.True((await _db.NewSessions().ParkAsync(_db.TruckSpotId, "34A1")).Id > first.Id);
    }

    [Fact]
    public async Task Ayni_plaka_es_zamanli_iki_yere_girerse_biri_reddedilir()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            _ => _db.NewSessions().ParkAsync(_db.TruckSpotId, "34A1"));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewSessions(unitOfWork).ParkAsync(_db.CarSpotId, "34A1"));
        Assert.Equal(1, await _db.NewContext().ParkingSessions.CountAsync());
    }

    [Fact]
    public async Task Park_ederken_araya_rezervasyon_girerse_park_reddedilir()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            _ => _db.NewReservations().CreateAsync(_db.Request(10, 12)));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewSessions(unitOfWork).ParkAsync(_db.CarSpotId, "34A1"));
        Assert.Equal(0, await _db.NewContext().ParkingSessions.CountAsync());
    }
}
