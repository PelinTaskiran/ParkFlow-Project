# ParkFlow

Katmanlı mimariyle yazılmış otopark yönetim sistemi: rezervasyon, JWT ile yetkilendirme ve SignalR ile canlı doluluk ekranı.

## Çalıştırma

.NET 9 SDK gerekir.

```
dotnet test
dotnet run --project ParkFlow.Presentation --launch-profile http
```

- Dolu yerler ve plaka sorgulama: http://localhost:5195
- Rezervasyon: http://localhost:5195/rezervasyon.html (müşteri hesabı ister, sayfadan açılır)
- Araç park etme: http://localhost:5195/park.html (yönetici girişi ister)
- Örnek istekler: `ParkFlow.Presentation/ParkFlow.Presentation.http`
- Geliştirme yöneticisi: `admin` / `Admin123!` (`appsettings.Development.json`)

Veritabanı (`parkflow.db`) ilk açılışta 22 örnek yerle (16 otomobil, 4 motosiklet, 2 kamyon) oluşturulur. Şema `EnsureCreated` ile kurulur; modeli değiştirirseniz dosyayı silip yeniden başlatın.

Development dışında `Jwt__Key` ortam değişkeni (en az 32 bayt) zorunludur. İlk yönetici için `Seed__AdminUserName` ve `Seed__AdminPassword` verin.

## Otomobil ücreti

| Süre | Ücret |
|---|---|
| 1 saate kadar | 50 TL |
| 3 saate kadar | 150 TL |
| 6 saate kadar | 270 TL |
| 12 saate kadar | 450 TL |
| 24 saate kadar | 700 TL |

Rezervasyonda park ücretine sabit 150 TL rezervasyon ücreti eklenir (`PricingService.ReservationFee`).

24 saatten sonra her tam gün 700 TL, kalan süre yeniden tablodan hesaplanır. Kural `Tariffs.cs` içindedir.

## Katmanlar

| Proje | Sorumluluk | Referansları |
|---|---|---|
| Domain | Varlıklar, hatalar, repository ve UnitOfWork arayüzleri | yok |
| DataAccess | EF Core + SQLite uygulamaları | Domain |
| Business | İş kuralları, Factory Method, Facade, Protection Proxy | Domain |
| Presentation | Web API, JWT, SignalR Adapter, canlı ekran, tüm DI kayıtları | hepsi |

## API

| İstek | Yetki |
|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | herkes |
| `GET /api/spots/occupancy`, `GET /api/spots/available`, `GET /api/sessions/by-plate?plate=` | herkes |
| `POST /api/reservations`, `GET /api/reservations` | giriş yapan |
| `GET /api/reservations/{id}`, `POST /api/reservations/{id}/cancel` | sahibi veya yönetici |
| `GET /api/reservations?all=true` | yönetici |
| `GET /api/sessions`, `POST /api/sessions`, `POST /api/sessions/{id}/exit` | yönetici |
| `POST /api/spots`, `PUT /api/spots/{id}/active` | yönetici |

Tasarım desenlerinin gerekçeleri: [docs/DERS_OZETI.md](docs/DERS_OZETI.md)
