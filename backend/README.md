# Backend

Esra'nın Dikiş Atölyesi'nin .NET 10 Web API'si. Katmanlı yapı:

| Proje | Görev | Referanslar |
| --- | --- | --- |
| `src/EsraAtolye.Domain` | Varlıklar ve iş kuralları | — |
| `src/EsraAtolye.Application` | Kullanım senaryoları | Domain |
| `src/EsraAtolye.Infrastructure` | Veritabanı ve dış servisler | Application |
| `src/EsraAtolye.Api` | HTTP uç noktaları | Application, Infrastructure |
| `tests/EsraAtolye.UnitTests` | Birim testleri | Domain, Application |
| `tests/EsraAtolye.IntegrationTests` | API uçtan uca testleri | Api |
| `tests/EsraAtolye.ArchitectureTests` | Katman bağımlılık kuralları | Domain, Application, Infrastructure, Api |

## Modüller

`Domain`, `Application` ve `Infrastructure` projelerinde her modülün kendi klasörü vardır. Modül adları frontend'deki `features/` klasörleriyle birebir eşleşir ([ADR-013](../docs/adr/0013-modul-haritasi.md)):

| Modül | Kapsam | Frontend karşılığı |
| --- | --- | --- |
| `Common` | Modüller arası ortak kod | `shared/` |
| `Identity` | Kullanıcı, giriş, roller | `features/identity` |
| `Catalog` | Ürünler ve kumaşlar | `features/catalog` |
| `Cart` | Sepet | `features/cart` |
| `Ordering` | Ödeme adımları, siparişler, adresler | `features/ordering` |
| `Payments` | Ödemeler | `features/payments` |
| `Tailoring` | Şablonlar, 2D tasarım, özel sipariş, teklif | `features/tailoring` |
| `Measurement` | Ölçü profili, 3D ölçü rehberi | `features/measurement` |
| `Assistant` | Yapay zekâ asistanı | `features/assistant` |
| `Notifications` | Bildirimler | `features/notifications` |
| `Administration` | Yönetim işlemleri | `features/administration` |
| `Learning` | Eğitim içerikleri (v1.0; şimdilik boş) | `features/learning` |

"Workshop" ve "Admin" modül değil rol adlarıdır; modül klasörü olarak açılmaz.

Paket sürümleri merkezi olarak `Directory.Packages.props` dosyasında, ortak derleme ayarları `Directory.Build.props` dosyasında tutulur. Projelere paket eklerken sürümü `.csproj` dosyasına değil `Directory.Packages.props` dosyasına yazın.

`nuget.config` yalnızca nuget.org'u paket kaynağı olarak kullanır; bilgisayarınızdaki başka kaynaklar (ör. DevExpress) derlemeyi etkilemez.

## Gereksinimler

- .NET 10 SDK

## Çalıştırma

Komutları `backend/` klasöründe çalıştırın:

```bash
dotnet build
dotnet test
dotnet run --project src/EsraAtolye.Api
```

API çalışırken:

- Sağlık kontrolü: http://localhost:5080/health
- API dokümantasyonu (Scalar, yalnızca Development): http://localhost:5080/scalar/v1
- OpenAPI belgesi (yalnızca Development): http://localhost:5080/openapi/v1.json

## Veritabanı bağlantısı

Bağlantı dizesi `ConnectionStrings:Default` anahtarındadır. `appsettings.json` içinde boş durur; değer repoya yazılmaz, `dotnet user-secrets` ile **kendi makinenizde** girilir. Önce kökteki `docker compose up -d` ile PostgreSQL'i başlatın (değerler kökteki `.env` dosyasından gelir), sonra `backend/` klasöründe:

```bash
dotnet user-secrets init --project src/EsraAtolye.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=esra_atolye;Username=<kullanici>;Password=<sifre>" --project src/EsraAtolye.Api
```

`<kullanici>` ve `<sifre>` yerine `.env` dosyanızdaki `POSTGRES_USER` ve `POSTGRES_PASSWORD` değerlerini yazın.

Development ortamında API açılışta bekleyen migration'ları uygular (`Database.MigrateAsync`); diğer ortamlarda otomatik uygulanmaz. `/health` veritabanını da denetler; veritabanı kapalıysa `Unhealthy` (503) döner.

## Migration (EF Core)

`dotnet-ef` aracı bir kez kurulur:

```bash
dotnet tool install --global dotnet-ef --version 10.*
```

Komutlar `backend/` klasöründe çalıştırılır:

```bash
# yeni migration
dotnet ef migrations add <Ad> --project src/EsraAtolye.Infrastructure --startup-project src/EsraAtolye.Api --output-dir Common/Persistence/Migrations

# veritabanına uygula
dotnet ef database update --project src/EsraAtolye.Infrastructure --startup-project src/EsraAtolye.Api

# son migration'ı geri al (henüz uygulanmamışsa)
dotnet ef migrations remove --project src/EsraAtolye.Infrastructure --startup-project src/EsraAtolye.Api
```

Birleşmiş bir migration düzenlenmez; yenisi eklenir.

## Entegrasyon testleri

Entegrasyon testleri gerçek PostgreSQL'de, ayrı `esra_atolye_test` veritabanıyla çalışır. Bağlantı dizesi ortam değişkeninden okunur (PowerShell):

```powershell
docker exec esra-postgres psql -U <kullanici> -d postgres -c "CREATE DATABASE esra_atolye_test"
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=esra_atolye_test;Username=<kullanici>;Password=<sifre>"
dotnet test
```

Olay yayını testi, aynı sunucuda kendi geçici `esra_atolye_test_events` veritabanını kurar ve testten sonra siler.

## Kimlik ve gizli anahtarlar (user-secrets)

JWT imza anahtarı (en az 32 bayt) ve Development seed hesapları `appsettings.json` dosyasına yazılmaz; `dotnet user-secrets` ile tanımlanır (`backend/` klasöründe):

```bash
dotnet user-secrets set "Jwt:SigningKey" "<en-az-32-baytlik-gizli-anahtar>" --project src/EsraAtolye.Api
dotnet user-secrets set "Seed:WorkshopEmail" "<esra-eposta>" --project src/EsraAtolye.Api
dotnet user-secrets set "Seed:WorkshopPassword" "<esra-sifre>" --project src/EsraAtolye.Api
dotnet user-secrets set "Seed:AdminEmail" "<admin-eposta>" --project src/EsraAtolye.Api
dotnet user-secrets set "Seed:AdminPassword" "<admin-sifre>" --project src/EsraAtolye.Api
```

Seed değerleri tanımlı değilse Development açılışında seed atlanır ve uyarı loglanır.

## Örnek katalog verisi (seed) ve yerel görseller

Geliştirme ortamında mağaza ve testlerin gerçekçi veriyle çalışması için başlangıçta örnek katalog verisi (4 kategori, 12 ürün, 20 kumaş ve düz renkli 800×800 WebP yer tutucu görseller) yüklenir. Bu kayıtlar **örnek veridir**; Esra'nın gerçek ürün ve kumaş kataloğu G4 sonrasında atölye panelinden girilecektir.

- **Ne zaman çalışır:** Yalnızca `Seed:Catalog` ayarı `true` olduğunda (`appsettings.Development.json`'da `true`, `appsettings.json`'da ve entegrasyon testlerinde `false`) ve `catalog.categories` tablosu boşken, migration'lardan hemen sonra çalışır. API sonraki açılışlarda mevcut kayıtları çoğaltmaz.
- **Görsel sunumu:** Seed görselleri `Storage:LocalRoot` klasörüne (varsayılan `src/EsraAtolye.Api/storage`, `.gitignore`'da) kopyalanır ve `/uploads` adresinden sunulur (ör. `http://localhost:5080/uploads/products/keten-yazlik-elbise-1.webp`).
- **Yerel katalog verisini yeniden yükleme:** Örnek veriyi sıfırdan yeniden yüklemek isterseniz yerel `esra_atolye` veritabanındaki katalog tablolarını kendiniz temizleyip API'yi tekrar başlatabilirsiniz:

```powershell
docker exec esra-postgres psql -U <kullanici> -d esra_atolye -c "TRUNCATE TABLE catalog.product_images, catalog.product_variants, catalog.products, catalog.categories, catalog.fabric_images, catalog.fabrics;"
```

## Asistan (G8)

Sohbet ucu (`POST /api/assistant/chat`) soruyu ayrı Python servisine (`assistant/`, kök README'deki "Asistan servisi") `PythonAssistantAdapter` ile iletir ve yanıtı Server-Sent Events olarak aktarır. Servis kapalıysa ya da 10 saniye içinde ilk parçayı göndermezse ziyaretçiye 200 ile yedek mesaj (`event: fallback`) gider; sitenin geri kalanı etkilenmez.

| Ayar | Varsayılan | Açıklama |
| --- | --- | --- |
| `Assistant:Enabled` | `true` | `false` ise uç 503 "Asistan şu an kapalı." döner. G9'da site ayarlarına taşınır. |
| `Assistant:BaseUrl` | `http://127.0.0.1:8001` | Python servisinin adresi |
| `Assistant:FirstChunkTimeoutSeconds` | `10` | İlk parçanın en geç geleceği süre |
| `Assistant:RateLimit:PermitLimit` / `WindowSeconds` | `10` / `60` | Dakikada 10 mesaj; girişli kullanıcıda kullanıcıya, misafirde IP'ye göre. Aşılınca 429 ve `Retry-After` |

- **SSS seed'i:** `assistant.assistant_faqs` tablosu boşsa Development açılışında `Infrastructure/Assistant/Seed/faqs.json` (20 kayıt) yüklenir (`Seed:Assistant`, varsayılan `true`). Bu kayıtlar başlangıç verisidir; G9'da admin panelinden yönetilir.
- **Akışı denemek:** Python servisi açıkken `curl -N -X POST http://localhost:5080/api/assistant/chat -H "Content-Type: application/json" -d '{"message":"Keten elbise nasıl yıkanır?"}'`. Parçalar ayrı ayrı gelmelidir.
- IP adresi `HttpContext.Connection.RemoteIpAddress`'tan okunur. Uygulama ileride bir ters vekil sunucunun arkasına konursa forwarded headers ayarı gerekir (v1.0 notu).
