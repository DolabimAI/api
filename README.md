# DolApp API

DolabımAI'nin C# API'si. Mobil uygulama yalnızca bu API ile konuşur; veritabanına yalnızca bu API yazar. Python servisi (`ml` deposu) ve Open-Meteo'ya da bu API bağlanır.

## Klasör yapısı

```
api/
├── db/                         Veritabanı betikleri, şemanın tek kaynağı (bkz. db/README.md)
├── src/
│   ├── DolApp.Api/             Controller'lar, hata biçimi, token doğrulama, Program.cs
│   ├── DolApp.Application/     Use case'ler (Request, Validator, Handler, Response) ve interface'ler
│   ├── DolApp.Core/            Entity'ler (veritabanından üretilir), sabitler, hata kodları
│   └── DolApp.Infrastructure/  AppDbContext, repository'ler, dış servis istemcileri
├── tests/DolApp.Tests/
└── global.json                 Bu depo .NET 10 SDK ile derlenir
```

Bağımlılık yönü: **Api → Infrastructure → Application → Core**. Core hiçbir katmanı tanımaz.

## Gerekenler

- **.NET 10 SDK.** `dotnet --list-sdks` çıktısında `10.0.x` görünmeli. Başka sürümler de kurulu olabilir; `global.json` bu klasörde .NET 10'u seçer.
- **Ayar değerleri.** Supabase bağlantısı ve anahtarları Zehra'dan özel mesajla alınır.
- Yalnızca entity'ler yeniden üretilecekse: `dotnet tool install --global dotnet-ef --version 10.*`

## Kurulum ve çalıştırma

Komutlar deponun kök klasöründe, PowerShell'de çalıştırılır.

1. Depoyu klonla:
   ```
   git clone https://github.com/DolabimAI/api.git
   cd api
   ```
2. Örnek ayar dosyasını kopyala ve Zehra'dan aldığın değerlerle doldur:
   ```
   Copy-Item src/DolApp.Api/appsettings.Development.example.json src/DolApp.Api/appsettings.Development.json
   ```
   `appsettings.Development.json` Git'e girmez (`.gitignore`). **Bu dosyayı asla commit etme.** Bu depoda diğer depolardaki `.env.example`'ın karşılığı `appsettings.Development.example.json`'dır.
3. Derle, testleri çalıştır ve API'yi başlat:
   ```
   dotnet build
   dotnet test
   dotnet run --project src/DolApp.Api
   ```
   `dotnet test` veritabanına ve Python'a gitmez; bütün testler geçmeli.
4. Tarayıcıda Swagger'ı aç: http://localhost:5076/swagger

## Ayarlar

| Ayar | Nerede | Not |
|---|---|---|
| `ConnectionStrings:Db` | `appsettings.Development.json` | Supabase → Connect → .NET → **Session pooler** |
| `Supabase:Url`, `PublishableKey`, `SecretKey` | `appsettings.Development.json` | Gizli; depoya girmez |
| `Python:UseFake`, `Python:UseFakeRecommender` | `appsettings.Development.json` | `true` iken Python'a gidilmez: `/analyze` ve `/recommend`, `/swap` örnek cevap döner. Python kurmadan ekran denemek için. Gerçek modelle denemede `false` |
| `Admin:Key` | `appsettings.Development.json` | Dışa aktarma ucunun anahtarı; yalnızca Zehra'da. Boşsa uç kapalıdır (her isteğe 403) |
| `Study:TeamEmails`, `Study:PersonaEmails` | `appsettings.Development.json` | Ekip ve persona hesaplarının e-postaları; yalnızca dışa aktaran kişide. E-posta kişisel veri olduğu için depoya girmez |
| `Python`, `OpenMeteo`, `Model`, `Study:StartDate` | `appsettings.json` | Herkeste aynı olmalı; 7 Aralık'ta dondurulur |
| `MediatR:LicenseKey` | `appsettings.Development.json` | İsteğe bağlı; boşsa yalnızca log uyarısı çıkar |

## Ortak kurallar

- **Hata biçimi:** Bütün hatalar `{ "code": "...", "message": "..." }` olarak döner. Kodlar `src/DolApp.Core/Errors/ErrorCodes.cs`, mesajlar `ErrorMessages.cs` içindedir. Yeni kod, onu kullanan uç yazılırken eklenir.
- **Yetki:** Bütün uçlar varsayılan olarak `Authorization: Bearer <token>` ister. Kayıt ve giriş `[AllowAnonymous]`'dır. Dışa aktarma ucu da token istemez; onun yerine `X-Admin-Key` başlığı ister. Token, Supabase'in açık anahtarıyla (ES256, JWKS) doğrulanır. Token süresi 1 haftadır; yenileme ucu yoktur.
- **Veritabanı:** Yalnızca bu API yazar. `Core/Entities` ve `Infrastructure/Data/AppDbContext.cs` elle düzenlenmez; şema değişince yeniden üretilir (bkz. `db/README.md`).
- **Görseller:** Supabase Storage'da `gorseller` bucket'ı (herkese kapalı). Yol: `<kullanıcı-id>/<rastgele-ad>.webp`. Python yazar, C# süreli bağlantı üretir.

## Uçlar

Gövde, cevap ve hata kodlarının ayrıntısı "DolabımAI C# API Uçları" belgesinde; burada yalnızca liste var. Swagger hepsini gösterir.

| Uç | Ne yapar |
|---|---|
| `POST /api/account/register`, `POST /api/account/signin` | Kayıt ve giriş (token istemez) |
| `GET /api/me`, `PATCH /api/me` | Kullanıcının bilgileri; ad, soyad ve varsayılan konumun güncellenmesi |
| `POST /api/me/onboarding` | Bilgilendirme ekranının onayı |
| `POST /api/me/password`, `DELETE /api/me` | Şifre değiştirme ve hesap silme (204) |
| `GET /api/lookups` | Açılır listeler (kategori, alt tür, renk, tarz, vakit…) |
| `GET /api/cities`, `GET /api/cities/{cityId}/districts`, `GET /api/locations/nearest?lat=&lon=` | İl, ilçe ve en yakın konum |
| `GET /api/weather?cityId=&districtId=&date=&timeOfDayId=` | Hava özeti |
| `GET /api/wardrobe/status` | Dolap durumu (kombin önermeye yetiyor mu) |
| `POST /api/clothes/analyze` | Fotoğrafı analiz eder, taslak parça açar (`multipart/form-data`, alan `image`) |
| `POST /api/clothes/{id}/approve`, `DELETE /api/clothes/{id}/draft` | Taslağı kaydetme ya da silme |
| `GET /api/clothes?subtypeId=`, `GET /api/clothes/{id}` | Dolabım listesi ve parça detayı |
| `PATCH /api/clothes/{id}`, `DELETE /api/clothes/{id}` | Etiket düzenleme ve parçayı dolaptan çıkarma |
| `POST /api/comparisons/sessions` | Kombin isteği: hava ve ilk kart |
| `POST /api/comparisons/{id}/select`, `POST /api/comparisons/{id}/reject-both` | Kartlardan birini seçme ya da "ikisi de olmaz" |
| `POST /api/comparisons/{id}/swap` | Seçilen kombinde parça ya da aksesuar değiştirme, aksesuar kaldırma (C8) |
| `POST /api/comparisons/{id}/complete` | Kararın sonu: beğendim ya da beğenmedim |
| `GET /api/admin/export` | Araştırma verisinin zip'i; yalnızca ekip için (C10, aşağıda) |

## Dışa aktarma (C10)

`GET /api/admin/export`, analiz için araştırma verisini kimliksiz CSV dosyaları hâlinde tek bir zip olarak verir. Uygulamanın ekranları bu ucu kullanmaz.

- **Çağırma:** Swagger'da ucu aç, `X-Admin-Key` kutusuna anahtarı yaz. Başlık yoksa, anahtar yanlışsa ya da `Admin:Key` ayarı boşsa 403 `forbidden` döner.
- **İçerik:** 11 dosya: `participants`, `comparison_sessions`, `comparisons`, `outfit_changes`, `clothes`, `model_predictions`, `label_changes` ve liste tabloları `methods`, `categories`, `learned_pick_modes`, `result_statuses`. Ömer'in analiz kodu (`ml`, `analysis/`) bu zip'i doğrudan okur.
- **Kimlik yok:** Ad, soyad, e-posta, doğum tarihi, görsel yolu ve kullanıcı kimliği dosyalara yazılmaz. Her kullanıcı kayıt sırasına göre bir kodla (K1, K2…) görünür; kodlar her dışa aktarımda aynı kalır. Yaş, çalışma başlangıcındaki (`Study:StartDate`) yaştır.
- **Katılımcı türü:** E-posta `Study:PersonaEmails`'te ise `persona`, `Study:TeamEmails`'te ise `ekip`, değilse `gercek`.
- **Silinmiş hesaplar** da `is_deleted = true` ile ve yaşları boş olarak dışa aktarılır.
- **Ekip ve persona hesapları çalışma bitene kadar silinmez.** Silinen hesabın e-postası boşaldığı için uç onu artık ekip ya da persona olarak tanıyamaz, `gercek` sayar.
- Zip'i depo klasörünün dışına aç; içindeki dosyalar commit edilmez.

## Çalışma düzeni

- **Branch:** `api/<görev-kodu>-<kısa-ad>`, ör. `api/C2-account`
- **Commit:** Görev koduyla başlar, ör. `C2: kayıt ucu eklendi`
- **PR:** `main` korumalıdır; değişiklik PR ile girer.

## Sık karşılaşılan sorunlar

| Belirti | Sebep ve çözüm |
|---|---|
| Açılışta `ConnectionStrings:Db boş` | `appsettings.Development.json` yok ya da boş. Adım 2'yi yap. |
| Scaffold veritabanına bağlanamıyor | Ortam Development değil. Önce `$env:ASPNETCORE_ENVIRONMENT = "Development"` çalıştır. |
| `NU1107` sürüm çakışması | Paketi .NET 10 serisiyle ekle: `--version 10.*` |
| Her istek `401 unauthorized` | Token yok, süresi dolmuş ya da başka bir Supabase projesine ait. |
| Kombin uçları `502 recommendation_failed` | Python servisi kapalı ya da 30 saniyede cevap vermedi. Python'u başlat ya da `Python:UseFakeRecommender: true` ile taklit modunda çalış. |
| Dışa aktarma `403 forbidden` | `X-Admin-Key` başlığı yok ya da yanlış, ya da `Admin:Key` ayarı boş. Konsoldaki uyarı satırı hangisi olduğunu söyler. |

## Telefondan bağlanma (T-43)

Telefondaki uygulama, bilgisayarda çalışan API'ye yerel ağ üzerinden bağlanır. Telefon ve bilgisayar aynı Wi-Fi'da olmalı.

1. Bilgisayarın IP adresi: `ipconfig` → "Wireless LAN adapter Wi-Fi" (Türkçe: "Kablosuz LAN bağdaştırıcısı Wi-Fi") → **IPv4 Address** (örn. `192.168.1.13`). Adres ağ değişince değişir.
2. Ağ profili **Özel** olmalı: `Get-NetConnectionProfile` → `NetworkCategory: Private`.
   Değilse: Ayarlar → Ağ ve İnternet → Wi-Fi → ağın adı → Ağ profili türü → Özel ağ.
3. Güvenlik duvarı izni (bir kez). Başlat'ta `powershell` yaz → sağ tık → **Yönetici olarak çalıştır** (komut satırı `C:\WINDOWS\system32` olmalı):
   `New-NetFirewallRule -DisplayName "DolApp API 5076" -Direction Inbound -Protocol TCP -LocalPort 5076 -Action Allow -Profile Private`
4. API'yi ağa açık çalıştır:
   `dotnet run --project src/DolApp.Api --urls http://0.0.0.0:5076`
   Bu komutla `http://localhost:5076` de çalışmaya devam eder.
5. Telefonun tarayıcısında `http://<IP>:5076/api/lookups` → `{"code":"unauthorized",...}` görünüyorsa bağlantı tamam.

Uygulamadaki API adresi `http://<IP>:5076` olur. IP ağ değiştikçe değiştiği için adres kodda sabit yazılmamalı, ayardan okunmalı.

Kampüs ya da misafir ağları cihazların birbirini görmesini engelleyebilir. Bu durumda telefonun erişim noktası açılır, bilgisayar ona bağlanır ve 1. adımdaki IP yeniden alınır.

Telefon gerekmiyorsa `--urls` olmadan çalıştırılır; API yalnızca `localhost`'ta açık kalır.