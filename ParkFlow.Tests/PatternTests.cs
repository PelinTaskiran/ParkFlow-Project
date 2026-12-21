using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Models;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Presentation.Realtime;

namespace ParkFlow.Tests;

public sealed class PatternTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly RecordingNotifier _notifier = new();
    public void Dispose() => _db.Dispose();

    // --- Katman kuralı
    [Fact]
    public void Business_DataAccess_ve_EFCore_bilmez() =>
        Assert.DoesNotContain(typeof(ParkingFacade).Assembly.GetReferencedAssemblies(),
            a => a.Name!.Contains("DataAccess") || a.Name.Contains("EntityFrameworkCore"));

    // --- Factory Method
    [Theory]
    [InlineData(VehicleType.Motorcycle, 61, 40)]
    [InlineData(VehicleType.Car, 0, 50)]              // park eder etmez ilk kademe
    [InlineData(VehicleType.Car, 60, 50)]
    [InlineData(VehicleType.Car, 61, 150)]
    [InlineData(VehicleType.Car, 3 * 60, 150)]
    [InlineData(VehicleType.Car, 6 * 60, 270)]
    [InlineData(VehicleType.Car, 12 * 60, 450)]
    [InlineData(VehicleType.Car, 24 * 60, 700)]
    [InlineData(VehicleType.Car, 25 * 60, 750)]       // tam gün + ilk kademe
    [InlineData(VehicleType.Car, 48 * 60, 1400)]
    [InlineData(VehicleType.Truck, 30, 200)]          // en az 2 saat
    public void Her_yaratici_kendi_tarifesini_uygular(VehicleType type, int minutes, int expected)
    {
        var start = TestDatabase.Today;

        var price = TestDatabase.Pricing.Calculate(type, start, start.AddMinutes(minutes));

        Assert.Equal((decimal)expected, price);
    }

    // --- Facade
    [Fact]
    public async Task Facade_kayittan_sonra_guncel_dolulugu_duyurur()
    {
        await NewFacade().CreateReservationAsync(_db.Request(8, 10));

        Assert.Equal(1, Assert.Single(_notifier.Snapshots).OccupiedSpots);
    }

    [Fact]
    public async Task Facade_basarisiz_kayitta_duyuru_yapmaz()
    {
        await Assert.ThrowsAsync<ValidationException>(() => NewFacade().CreateReservationAsync(_db.Request(10, 9)));

        Assert.Empty(_notifier.Snapshots);
    }

    // --- Protection Proxy
    [Fact]
    public async Task Proxy_oturumsuz_kullaniciya_yalnizca_acik_islemlere_izin_verir()
    {
        var proxy = NewProxy(null, null);

        Assert.Equal(2, (await proxy.GetOccupancyAsync()).TotalSpots);
        await Assert.ThrowsAsync<UnauthenticatedException>(() => proxy.CreateReservationAsync(_db.Request(10, 12)));
        await Assert.ThrowsAsync<UnauthenticatedException>(() => proxy.CancelReservationAsync(1));
        await Assert.ThrowsAsync<UnauthenticatedException>(() => proxy.ListReservationsAsync(null));
    }

    [Fact]
    public async Task Proxy_baskasinin_rezervasyonunu_korur_yoneticiye_izin_verir()
    {
        var id = (await NewProxy(_db.UserId, UserRole.Customer).CreateReservationAsync(_db.Request(10, 12))).Id;
        var stranger = NewProxy(_db.UserId + 1, UserRole.Customer);

        await Assert.ThrowsAsync<AccessDeniedException>(() => stranger.GetReservationAsync(id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => stranger.CancelReservationAsync(id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => stranger.CreateReservationAsync(_db.Request(14, 15)));
        await Assert.ThrowsAsync<AccessDeniedException>(() => stranger.ListReservationsAsync(_db.UserId));

        var cancelled = await NewProxy(999, UserRole.Admin).CancelReservationAsync(id);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Proxy_yonetici_islemlerini_musteriye_kapatir()
    {
        var customer = NewProxy(_db.UserId, UserRole.Customer);

        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.CreateSpotAsync("A02", VehicleType.Car));
        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.SetSpotActiveAsync(_db.CarSpotId, false));
        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.ListReservationsAsync(null));
        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.ParkVehicleAsync(_db.CarSpotId, "34ABC123"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.ExitVehicleAsync(1));
        await Assert.ThrowsAsync<AccessDeniedException>(() => customer.ListParkedVehiclesAsync());
    }

    // --- Adapter
    [Fact]
    public async Task Adapter_cagriyi_SignalR_mesajina_cevirir()
    {
        var hub = new FakeHub();
        var snapshot = new OccupancySnapshot(TestDatabase.Today, 2, 1, []);

        await new SignalROccupancyNotifier(hub, NullLogger<SignalROccupancyNotifier>.Instance).NotifyAsync(snapshot);

        Assert.Equal("occupancyChanged", hub.Method);
        Assert.Same(snapshot, Assert.Single(hub.Arguments!));
    }

    [Fact]
    public async Task Adapter_SignalR_hatasini_disari_tasirmaz()
    {
        var hub = new FakeHub { Fails = true };

        await new SignalROccupancyNotifier(hub, NullLogger<SignalROccupancyNotifier>.Instance)
            .NotifyAsync(new OccupancySnapshot(TestDatabase.Today, 0, 0, []));
    }

    private ParkingFacade NewFacade() => new(_db.NewReservations(), _db.NewSessions(), _db.NewSpots(), _notifier);

    private ParkingFacadeProtectionProxy NewProxy(int? userId, UserRole? role) =>
        new(NewFacade(), new FakeUser(userId, role));

    private sealed record FakeUser(int? UserId, UserRole? Role) : ICurrentUser;

    private sealed class RecordingNotifier : IOccupancyNotifier
    {
        public List<OccupancySnapshot> Snapshots { get; } = [];

        public Task NotifyAsync(OccupancySnapshot snapshot)
        {
            Snapshots.Add(snapshot);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeHub : IHubContext<OccupancyHub>, IHubClients, IClientProxy
    {
        public bool Fails { get; init; }
        public string? Method { get; private set; }
        public object?[]? Arguments { get; private set; }

        public IHubClients Clients => this;
        public IGroupManager Groups => throw new NotSupportedException();
        public IClientProxy All => this;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => this;
        public IClientProxy Client(string connectionId) => this;
        IClientProxy IHubClients<IClientProxy>.Clients(IReadOnlyList<string> connectionIds) => this;
        public IClientProxy Group(string groupName) => this;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => this;
        IClientProxy IHubClients<IClientProxy>.Groups(IReadOnlyList<string> groupNames) => this;
        public IClientProxy User(string userId) => this;
        public IClientProxy Users(IReadOnlyList<string> userIds) => this;

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            if (Fails) throw new InvalidOperationException("SignalR kapalı");
            (Method, Arguments) = (method, args);
            return Task.CompletedTask;
        }
    }
}
