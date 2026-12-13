# OrderPay.Web

[OrderPay API](https://github.com/VeyselGuler/OrderPay)'sini `HttpClient` ile tüketen ASP.NET Core 8 MVC mağaza uygulaması.
Veritabanı yok; tüm veri API'den gelir. Arayüz sade Bootstrap 5.

## Özellikler

**Müşteri tarafı**
- Vitrin: arama, kategori filtresi, sıralama, ürün detay sayfası
- Görseli olmayan ürüne kategori çizimi, mobil uyumlu tasarım
- Sepet: ekle, adet güncelle, sil (session'da tutulur)
- Sipariş oluşturma → ödeme sayfası → başarı sayfası
- Kart reddedilirse sipariş kaybolmaz, başka kartla tekrar denenir

**Admin tarafı** (API'den JWT ile giriş)
- Sipariş listesi (sayfalı, ürün detaylarıyla)
- Ürün ekleme ve düzenleme, görsel yükleme, stok, satıştan kaldırma; "stok azalan" filtresi
- Düzenlerken ürün değiştiyse (ör. satıldı) uyarı: yazılanlar kaybolmaz, güncel fiyat ve stok gösterilir

## Çalıştırma

Önce API ayakta olmalı (`http://localhost:5080`):

```bash
cd ../OrderPay
docker compose up -d sqlserver redis
dotnet run --project src/OrderPay.Api
```

Sonra web uygulaması (`http://localhost:5090`):

```bash
dotnet run --project src/OrderPay.Web
```

API adresi `appsettings.json` içindeki `OrderPayApi:BaseUrl` ile değiştirilir
(ör. API Docker'da çalışıyorsa `http://localhost:8080`). Tarayıcı API'ye farklı bir adresten ulaşıyorsa
ürün görselleri için `OrderPayApi:PublicBaseUrl` ayrıca verilir.

Test kartları (API'deki sahte ödeme sağlayıcısı): herhangi bir kart başarılı,
`4111111111111129` yetersiz bakiye, `4129111111111111` kart bloke.

## Tasarım kararları

| Konu | Karar | Neden |
|---|---|---|
| HTTP istemcisi | `IHttpClientFactory` + typed client (`OrderPayApiClient`) | `new HttpClient()` ile socket tükenmesi ve DNS önbellek sorunları yaşanmaz; controller'lar HTTP detayını bilmez. |
| JWT taşıma | Token, şifreli + HttpOnly auth cookie'sinin claim'inde; `BearerTokenHandler` (DelegatingHandler) her isteğe ekler | Token tarayıcıdaki JavaScript'e açık olmaz; header ekleme tek yerde. |
| Token süresi | Cookie ömrü JWT ömrüne eşit; API 401 dönerse `ApiErrorFilter` çıkış yapıp girişe yönlendirir | Süresi dolmuş token'la sessizce hata almak yerine kullanıcı tekrar giriş yapar. |
| Ödeme tekrarı | Ödeme sayfası açılırken bir `Idempotency-Key` üretilir, form'da gizli alan olarak gider | Çift tıklama / yeniden gönderimde API ikinci kez para çekmez. Kart reddedilince yeni anahtar üretilir. |
| Çift tıklama | Buton kilitlenir. Yine de iki istek giderse API geç kalanı 409 "işleniyor" ile reddeder; web ilk isteğin bitmesini kısa süre bekler, sipariş ödendiyse başarı sayfasını gösterir | Tarayıcı son isteğin cevabını gösterir; kullanıcı ödenmiş siparişe "hata" görmemeli. |
| Fiyat | Sepette sadece ürünId → adet tutulur, fiyat her gösterimde API'den alınır | Asıl tutarı sipariş anında API hesaplar; istemciden gelen fiyata güvenilmez. |
| Sipariş erişimi | Ödeme/başarı sayfası sadece bu oturumda oluşturulan siparişler için açılır | URL'deki id'yi değiştirerek başkasının siparişini görmek engellenir. |
| Hatalar | API'nin ProblemDetails cevabı `ApiException`'a çevrilir; formda gösterilir ya da hata sayfasına düşer. API kapalıysa 503 sayfası | Kullanıcı ham hata görmez. |
| Kart verisi | Kart numarası ve CVC saklanmaz, hata sonrası sayfaya geri basılmaz | Kart verisi sadece API'ye iletilir. |
| Güvenlik | Tüm POST'larda antiforgery, giriş sonrası sadece yerel adrese yönlendirme | CSRF ve open redirect'e karşı. |

## Proje yapısı

```
src/OrderPay.Web
├── Controllers        Home (vitrin), Cart, Checkout, Account, Admin
├── Services/Api       ApiModels, IOrderPayApiClient, OrderPayApiClient, BearerTokenHandler, ApiException
├── Services/Session   CartService, MyOrdersService
├── Infrastructure     ApiErrorFilter, Format (para/tarih/durum)
├── Models             Form ve view model'leri
└── Views
```
