# ParkFlow ders sunumu özeti

## Desenler

| Desen | Nerede | Neden bu desen | Neden başkası değil |
|---|---|---|---|
| Factory Method | `Business/Pricing/TariffCreators.cs` | Her araç türünün ücret kuralı farklı. Hangi tarifenin üretileceğine alt sınıf karar verir; yeni tür için mevcut hesap kodu değişmez. | **Abstract Factory** birbiriyle uyumlu ürün aileleri üretir; burada tek ürün var. |
| Facade | `Business/Facade/ParkingFacade.cs` | Rezervasyon, araç girişi, park yeri ve duyuru alt sistemlerini tek arayüzde toplar. "Değişiklikten sonra duyur" kuralı tek yerdedir. | **Mediator** nesnelerin karşılıklı konuşmasını yönetir; burada akış tek yönlüdür. |
| Protection Proxy | `Business/Facade/ParkingFacadeProtectionProxy.cs` | Facade ile aynı arayüzü uygular, rol ve sahipliği çağrıdan önce denetler. İş kuralı ile yetki kuralı ayrılır. | **Decorator** yapıca benzer ama davranış ekler. Buradaki amaç erişimi denetlemektir. |
| Adapter | `Presentation/Realtime/SignalROccupancyNotifier.cs` | Business'ın `IOccupancyNotifier` arayüzünü SignalR'ın `IHubContext` arayüzüne çevirir. Business SignalR'ı tanımaz. | **Bridge** iki hiyerarşiyi baştan ayırmak içindir. Burada hazır ve değiştiremediğimiz bir arayüz var. |

Repository ve UnitOfWork, projenin verilen katman yapısının parçasıdır.

## Eşzamanlı rezervasyon

1. Park yeri `Version` değeriyle okunur.
2. Zaman aralığı kontrol edilir: `mevcut.Başlangıç < yeni.Bitiş` ve `yeni.Başlangıç < mevcut.Bitiş`. Bitişik aralıklar çakışmaz.
3. Rezervasyon eklenir ve yerin `Version` değeri artırılır. İkisi tek transaction'dadır.
4. `Version` bu arada değiştiyse adımlar bir kez baştan yapılır. Aralık dolmuşsa veya yine çakışırsa 409 Conflict döner.

**Version neden rezervasyonda değil, park yerinde?** İki istek iki ayrı rezervasyon satırı ekler ve bu satırlar birbirini görmez. İkisinin de güncellediği tek satır park yeridir. Rezervasyondaki `Version` yalnızca aynı kaydın iki kez iptalini önler.

**Neden kötümser kilit değil?** Çakışma seyrektir. Kilit, her isteği bekletir; iyimser yöntem bedeli yalnızca çakışan isteğe ödetir.

**Elle park edilen araç da aynı korumadan geçer.** `Park()` da yerin `Version` değerini artırır; aynı anda gelen rezervasyonla park işlemi birlikte kaydedilemez.

## Canlı gösterim

1. `park.html` sayfasında yönetici olarak girin. Ana sayfayı ikinci bir pencerede yan yana açın.
2. Arabayı boş bir yere sürükleyin. Ana sayfada yer, yenileme yapmadan kırmızı "Dolu" olur.
3. Ana sayfanın sağındaki kutuya aracın plakasını yazın: süre işler, o anki ücret görünür.
4. Aynı plakayı başka bir yere park etmeyi deneyin: 409 Conflict.
5. **Çıkış yap** düğmesine basın. Yer ana sayfada yeniden boşalır.

Rezervasyon için: `rezervasyon.html` sayfasında yeni hesap açın, saatleri ve boş bir yeri seçin. Yer üç sayfada da mavi "Rezerve edildi" olur ve saatleri yazar. Park ücretine 150 TL rezervasyon ücreti eklenir. Aynı yer aynı saatlerde ikinci kez seçilemez.

## Gelebilecek sorular

- **Factory Method, Strategy gibi görünmüyor mu?** `ITariff` nesneleri gerçekten birbirinin yerine geçebilir. Ancak tarife dışarıdan seçilip bir bağlama takılmaz; onu yaratıcının `CreateTariff()` metodu üretir. Vurgulanan, nesnenin nasıl üretildiğidir.
- **Observer neden listede yok?** Yayınla-abone ol işini SignalR yapar. Biz bir Observer yazmadık, hazır altyapıya Adapter ile bağlandık.
- **Yetki neden `[Authorize(Roles)]` ile yapılmadı?** Controller yalnızca geçerli token ister. "Rezervasyon bu kullanıcının mı?" sorusu veriye bağlıdır ve HTTP dışından gelen çağrılar için de geçerlidir; bu yüzden Business'taki Proxy'dedir.
- **Canlı ekran saat gelince nasıl değişiyor?** Rezervasyonun başlaması bir istek üretmez. `OccupancyRefreshWorker` her 5 saniyede doluluğu hesaplar ve değiştiyse duyurur.
