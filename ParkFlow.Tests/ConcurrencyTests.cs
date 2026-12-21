using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Tests;

public sealed class ConcurrencyTests : IDisposable
{
    private readonly TestDatabase _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Araya_farkli_saatte_rezervasyon_girerse_ikinci_deneme_basarili_olur()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(), async attempt =>
        {
            if (attempt == 1) await _db.NewReservations().CreateAsync(_db.Request(14, 16));
        });

        var result = await _db.NewReservations(unitOfWork).CreateAsync(_db.Request(10, 12));

        Assert.True(result.Id > 0);
        Assert.Equal(2, unitOfWork.SaveAttempts);
        Assert.Equal(2, await _db.NewContext().Reservations.CountAsync());
        Assert.Equal(3, (await _db.NewContext().ParkingSpots.SingleAsync(s => s.Id == _db.CarSpotId)).Version);
    }

    [Fact]
    public async Task Araya_cakisan_rezervasyon_girerse_ikinci_denemede_cakisma_bulunur()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            _ => _db.NewReservations().CreateAsync(_db.Request(11, 13)));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewReservations(unitOfWork).CreateAsync(_db.Request(10, 12)));

        Assert.Equal(1, unitOfWork.SaveAttempts); // ikinci tur kayda ulaşmadan aralık kontrolünde durdu
        Assert.Equal(1, await _db.NewContext().Reservations.CountAsync());
    }

    [Fact]
    public async Task Ikinci_deneme_de_cakisirsa_ucuncu_kez_denenmez()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            attempt => _db.NewReservations().CreateAsync(_db.Request(12 + attempt, 13 + attempt)));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewReservations(unitOfWork).CreateAsync(_db.Request(10, 12)));

        Assert.Equal(2, unitOfWork.SaveAttempts);
    }

    [Fact]
    public async Task Ayni_anda_gelen_yirmi_istekten_yalnizca_biri_kaydedilir()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
        {
            try
            {
                await _db.NewReservations().CreateAsync(_db.Request(10, 12));
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        })));

        Assert.Equal(1, results.Count(success => success));
        Assert.Equal(1, await _db.NewContext().Reservations.CountAsync());
    }

    [Fact]
    public async Task Rezervasyon_sirasinda_yer_kapatilirsa_rezervasyon_reddedilir()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            _ => _db.NewSpots().SetActiveAsync(_db.CarSpotId, false));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewReservations(unitOfWork).CreateAsync(_db.Request(10, 12)));

        Assert.Equal(0, await _db.NewContext().Reservations.CountAsync());
    }

    [Fact]
    public async Task Yer_kapatilirken_rezervasyon_gelirse_yer_acik_kalir()
    {
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(),
            _ => _db.NewReservations().CreateAsync(_db.Request(10, 12)));

        await Assert.ThrowsAsync<ConflictException>(
            () => _db.NewSpots(unitOfWork).SetActiveAsync(_db.CarSpotId, false));

        Assert.True((await _db.NewContext().ParkingSpots.SingleAsync(s => s.Id == _db.CarSpotId)).IsActive);
    }

    [Fact]
    public async Task Ayni_rezervasyon_es_zamanli_iki_kez_iptal_edilemez()
    {
        var id = (await _db.NewReservations().CreateAsync(_db.Request(10, 12))).Id;
        var unitOfWork = new InterferingUnitOfWork(_db.NewUnitOfWork(), _ => _db.NewReservations().CancelAsync(id));

        await Assert.ThrowsAsync<ConflictException>(() => _db.NewReservations(unitOfWork).CancelAsync(id));
    }
}
