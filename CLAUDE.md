# Electricly — Proje Rehberi

Elektrik malzemeleri satan, **çok satıcılı bir pazaryeri**. Başlangıçta tek mağazalı bir
e-ticaret sitesiydi; her firmanın hem alıcı hem satıcı olabildiği bir pazaryerine dönüştürüldü.
Arayüzün tamamı Türkçedir.

## Teknoloji ve çalıştırma

ASP.NET Core MVC (.NET 10) · EF Core + PostgreSQL · ASP.NET Identity (cookie) · Bootstrap 5.
Tek proje: `src/Electricly.Web`. Ayrı bir JS derleme hattı yok; `wwwroot/css/site.css` ve
`wwwroot/js/site.js` doğrudan sunulur.

```bash
dotnet run --project src/Electricly.Web --launch-profile http   # http://localhost:5006
```

Gerekli gizli ayarlar (`dotnet user-secrets`, depoya girmez):

| Anahtar | Not |
|---|---|
| `ConnectionStrings:DefaultConnection` | Yerelde `Host=localhost;Database=electricly_dev;Username=<kullanıcı>` |
| `Payment:Provider` | `Iyzico` veya `Fake` (varsayılan `appsettings.json`'da `Fake`) |
| `Payment:Iyzico:ApiKey` / `SecretKey` | iyzico sandbox anahtarları |

Seed her açılışta çalışır ve yoksa yönetici hesabını oluşturur: `admin@electricly.com` / `Admin123!`.
**Bu parola üretime çıkmadan mutlaka değiştirilmeli.**

> **EF Core komutları için `DOTNET_ROOT` şart.** Bu makinede `dotnet-ef` aracı kurulu ama
> .NET'in konumunu bulamıyor; `export DOTNET_ROOT=~/.dotnet DOTNET_ROOT_ARM64=~/.dotnet`
> olmadan `dotnet ef` "You must install .NET" hatası verir.

## Alanlar (Areas)

`Admin` (yönetim paneli) · `Seller` (satıcı paneli) · `Identity` (hesap sayfaları).
Herkese açık sayfalar kök seviyededir.

## Ana akışlar

**Sipariş bölme.** Sepette birden fazla firmanın ürünü varsa checkout **her firma için ayrı bir
`Order`** oluşturur (`CompanyId` null olan = platformun kendi ürünleri). Kardeş siparişler ortak
bir `GroupNumber` taşır; tek firmalıysa `OrderNumber == GroupNumber`, çoklu ise `-1`, `-2` ekleri
gelir. Satıcı yalnızca kendi alt-siparişini görür ve durumunu bağımsız günceller.

**Ödeme.** `IPaymentGateway` soyutlaması sağlayıcıdan bağımsızdır (`Services/Payments/`).
`FakePaymentGateway` geliştirme için `/odeme/simulasyon` ekranına yönlendirir; `IyzicoPaymentGateway`
gerçek sandbox'a gider. Checkout sipariş oluşturup `/odeme/{groupNumber}` adresine yönlendirir;
dönüş callback'i başarılıysa `MarkGroupPaidAsync` çalışır ve kalem bazında
`OrderItem.PaymentTransactionId` kaydedilir (iade ve hakediş onayı bu numarayla yapılır).

**Stok bir rezervasyondur.** Sipariş oluşurken düşülür; ödeme başarısız olur, sipariş iptal edilir
veya iade onaylanırsa geri verilir. `Order.StockRestored` çift iadeyi engelleyen bayraktır ve stok
yalnızca `IStockService` üzerinden değiştirilir. `AbandonedOrderCleanupService` 30 dakikadır
ödenmemiş siparişlerin rezervasyonunu serbest bırakır; müşteri "Öde" ile dönerse yeniden rezerve
edilir, stok bittiyse ödeme adımına hiç girilmez.

**Hakediş.** Ödenmiş **ve** teslim edilmiş alt-siparişler üzerinden:
`TotalAmount + PlatformFundedDiscount − Σ CommissionAmount`. Komisyon oranı
`PlatformSetting.DefaultCommissionRate`, firma bazlı istisna `Company.CommissionRateOverride`.
Platform kuponunun indirimi platform tarafından karşılanır (satıcıdan düşülmez) ve
`Order.PlatformFundedDiscount` alanında tutulur; firma kuponunun indirimini satıcı üstlenir.
Ödemeler `Payout` tablosuna admin tarafından kaydedilir, kalan bakiyeyi aşamaz.

**İade.** Kargodan önce müşteri tek taraflı **iptal** edebilir (otomatik onaylanır). Teslimattan
sonra **cayma hakkı 14 gündür ve süre `Order.DeliveredAt`'ten işler** (sipariş tarihinden değil);
talep satıcı onayından geçer. Onaylanan iadede para iade edilir, stok geri döner, sipariş
`Returned` olur ve hakedişten otomatik düşer.

## Tuzaklar

**Area adı entity adıyla aynı olmamalı.** Area controller'ları
`Electricly.Web.Areas.<AreaName>.Controllers` isim alanında yaşar. Area adı bir model sınıfıyla
aynıysa derleyici çıplak tanımlayıcıyı tip yerine isim alanı olarak çözer ve
`CS0118: 'X' is a namespace but is used like a type` hatası verir. Bu yüzden entity `Company`
olmasına rağmen satıcı alanının adı **`Seller`**'dır. Yeni Area açmadan önce `Models/` altında aynı
adda sınıf var mı diye bakın.

**Rol atadıktan sonra `RefreshSignInAsync` çağırın.** `UserManager.AddToRoleAsync` o anda giriş
yapmış kullanıcının çerezini güncellemez; `[Authorize(Roles = ...)]` ve `User.IsInRole` kullanıcı
çıkıp girene kadar eski rolleri görmeye devam eder. Rol değiştiren her yerde hemen ardından
`await signInManager.RefreshSignInAsync(user)` çağrılmalı.

**`MapStaticAssets()` çalışma anında yazılan dosyaları sunmaz.** Derleme anındaki varlıklar için
çalışır; `wwwroot/uploads/` altına kaydedilen ürün görselleri `UseStaticFiles()` olmadan 404 verir.
İkisi birlikte durmalı — `UseStaticFiles()` kaldırılırsa yüklenen görseller sessizce kaybolur.

## Mevcut durum ve bilinen sınırlar

- **iyzico hesabında pazaryeri modeli kapalı.** `SubMerchant.Create` çağrısı
  `2000 "Bu servis sadece pazaryeri müşterilerine açıktır"` döner. Adaptör buna dayanıklıdır:
  alt üye işyeri yoksa ödeme normal tahsil edilir (tüm para platforma gelir) ve satıcıya Hakedişler
  ekranından manuel ödenir. Açtırmak için entegrasyon@iyzico.com. Açıldığında
  Admin → Firmalar → Düzenle'deki "Ödeme kuruluşuna kaydet" butonu yeterlidir, kod değişmez.
- iyzico sandbox'ı **mod-97 geçerli TR IBAN** ister; uydurma IBAN `2030` hatası verir.
- Alıcı TCKN'si toplanmıyor, iyzico'ya sabit `11111111111` gönderiliyor (e-fatura aşamasında
  gerçek alan eklenmeli).
- Ürün görselleri sunucu diskine yazılıyor. Bulut barındırmada disk kalıcı olmadığından buluta
  taşınmadan önce nesne depolamaya (Blob/S3/R2) geçilmeli; `IProductImageService` zaten soyut.

## Sıradaki işler

1. Teslimat onayında otomatik hakediş — iyzico `Approval.Create`, kalem işlem numaralarıyla
   (pazaryeri özelliği açılınca)
2. Bildirimler — satıcıya "yeni sipariş", müşteriye "kargoya verildi" e-postaları
3. Kargo takibi — firma seçimi, takip numarası, durum senkronizasyonu (sağlayıcı seçilmeli)
4. E-fatura — GİB onaylı entegratör (Foriba, Uyumsoft, Logo…), ücretli üçüncü taraf API
5. Kargo ücreti kavramı — şu an her sipariş ücretsiz kargo gibi davranıyor

Entegrasyon gerektiren maddelerde **sağlayıcıyı varsaymayın**, kullanıcıya hangisini istediğini
sorun; her birinin API'si ve maliyeti farklı.

## Çalışma kuralları

- Arayüz metinleri ve commit mesajları **Türkçe**.
- Şema değişikliği EF migration ile; veri taşıma gerekiyorsa migration içine `Sql(...)` ile
  backfill yazılır (örnekler `Migrations/` altında).
- Para hesabı değişen her işte (komisyon, indirim dağıtımı, hakediş, iade) sonucu veritabanından
  doğrulayın — bu alanda sessiz hatalar pahalıya mal olur.
