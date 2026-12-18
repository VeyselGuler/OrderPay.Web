# OrderPay.Web

[![CI](https://github.com/VeyselGuler/OrderPay.Web/actions/workflows/ci.yml/badge.svg)](https://github.com/VeyselGuler/OrderPay.Web/actions/workflows/ci.yml)

[OrderPay API](https://github.com/VeyselGuler/OrderPay)'sini `HttpClient` ile tüketen ASP.NET Core 8 MVC mağaza uygulaması.
Veritabanı yok; tüm veri API'den gelir. Arayüz sade Bootstrap 5.

![Vitrin](docs/images/vitrin.png)

| Siparişlerim | Sepet |
|---|---|
| ![Siparişlerim](docs/images/siparislerim.png) | ![Sepet](docs/images/sepet.png) |
| **Ürün detayı** | **Ürün yönetimi** |
| ![Ürün detayı](docs/images/urun-detay.png) | ![Ürün yönetimi](docs/images/urun-yonetimi.png) |
| **Sipariş takibi** | **Ödeme** |
| ![Sipariş takibi](docs/images/siparis-takip.png) | ![Ödeme](docs/images/odeme.png) |
| **Yönetim özeti** | **Sipariş e-postası** |
| ![Yönetim özeti](docs/images/yonetim-ozeti.png) | ![Sipariş e-postası](docs/images/eposta.png) |

## Özellikler

**Müşteri tarafı**
- Vitrin: arama, kategori filtresi, sıralama, ürün detay sayfası
- Görseli olmayan ürüne kategori çizimi, mobil uyumlu tasarım
- Sepet: ekle, adet güncelle, sil (session'da tutulur)
- Sipariş oluşturma → ödeme sayfası → başarı sayfası
- Sepette kupon kodu; kupon geçersizleşirse sepetten çıkar ve nedeni yazar
- Teslimat adresi (üyenin son adresi hazır gelir), sipariş takibi, iptal ve 14 gün içinde iade isteği
- Üyelik: kayıt, giriş, "Siparişlerim", yarım kalan ödemeyi tamamlama. Üye olmadan da alışveriş yapılabilir
- API'de iyzico açıksa ödeme iyzico'nun sayfasında yapılır (3D Secure dahil), kapalıysa deneme için kart formu çıkar
- Şifremi unuttum: e-postayla gelen bağlantıdan yeni şifre
- E-postadaki "Siparişi görüntüle" bağlantısı misafir siparişini başka cihazda da açar; anahtar session'a alınıp adresten silinir
- Kart reddedilirse sipariş kaybolmaz, başka kartla tekrar denenir

**Admin tarafı** (aynı giriş sayfası, Admin rolü)
- Özet: son 7/30/90 günün cirosu, günlük ciro grafiği (kütüphanesiz, CSS), en çok satanlar, stoğu azalanlar ve bekleyen işler
- Sipariş listesi (duruma göre filtreli); hazırla, kargoya ver, teslim et, iptal, iade onayı, bekleyen para iadesini tekrar deneme
- Kuponlar: oluşturma, açma, kapatma, kullanım sayısı ve satış ortağı komisyonları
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
| Token süresi | JWT 15 dakikada biter; `UserSession` bitmeden refresh token ile yeniler. Yenilenemezse kullanıcı girişe yönlendirilir | Çalınan JWT kısa süre işe yarar, kullanıcı ise 14 gün boyunca tekrar giriş yapmaz. |
| Aynı anda yenileme | Aynı refresh token için tek istek atılır, sonucu 1 dakika paylaşılır | Token tek kullanımlık. İki sekme aynı anda yenilerse API bunu hırsızlık sayıp oturumu kapatırdı. |
| Çıkış | Cookie silinir, API'deki refresh token iptal edilir, session temizlenir | Kopyalanmış bir cookie en fazla 15 dakika kadar daha çalışır; JWT'nin geri alınamamasının bedeli. |
| Ödeme tekrarı | Ödeme sayfası açılırken bir `Idempotency-Key` üretilir, form'da gizli alan olarak gider | Çift tıklama / yeniden gönderimde API ikinci kez para çekmez. Kart reddedilince yeni anahtar üretilir. |
| iyzico'dan dönüş | iyzico müşteriyi `POST /odeme/donus` ile gönderir; burada iş yapılmaz, `GET /odeme/sonuc`'a yönlendirilir | Başka siteden gelen POST'ta tarayıcı `SameSite=Lax` cookie'leri göndermez, misafir siparişini göremezdi. Antiforgery sadece bu uçta kapalı: token yalnızca "sonucu sor" demektir, sonucu API iyzico'dan alır. |
| Çift tıklama | Formlar ilk gönderimde kilitlenir (çift sipariş de oluşmaz). Yine de iki istek giderse API geç kalanı 409 "işleniyor" ile reddeder; web ilk isteğin bitmesini kısa süre bekler, sipariş ödendiyse başarı sayfasını gösterir | Tarayıcı son isteğin cevabını gösterir; kullanıcı ödenmiş siparişe "hata" görmemeli. |
| Fiyat | Sepette sadece ürünId → adet tutulur, fiyat her gösterimde API'den alınır | Asıl tutarı sipariş anında API hesaplar; istemciden gelen fiyata güvenilmez. |
| Sipariş erişimi | Siparişin kime ait olduğuna API karar verir: üye token'ıyla, misafir session'daki erişim anahtarıyla erişir | URL'deki id'yi değiştirerek başkasının siparişini görmek engellenir. |
| Hatalar | API'nin ProblemDetails cevabı `ApiException`'a çevrilir; formda gösterilir ya da hata sayfasına düşer. API kapalıysa 503 sayfası | Kullanıcı ham hata görmez. |
| Kart verisi | Kart numarası ve CVC saklanmaz, hata sonrası sayfaya geri basılmaz | Kart verisi sadece API'ye iletilir. |
| Güvenlik | Tüm POST'larda antiforgery, giriş sonrası sadece yerel adrese yönlendirme; giriş, kayıt ve ödemede IP başına dakikada 10 deneme | CSRF, open redirect ve şifre denemelerine karşı. Proxy arkasında gerçek IP için `UseForwardedHeaders` gerekir. |

## Proje yapısı

```
src/OrderPay.Web
├── Controllers        Home (vitrin), Cart, Checkout, Account, Admin
├── Services/Api       ApiModels, IOrderPayApiClient, OrderPayApiClient, BearerTokenHandler, ApiException
├── Services/Session   CartService, MyOrdersService
├── Infrastructure     ApiErrorFilter, UserSession (oturum yenileme), RateLimits, Format (para/tarih/durum)
├── Models             Form ve view model'leri
└── Views
```
