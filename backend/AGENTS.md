# Backend kuralları (yapay zekâ asistanları için)

Kök [AGENTS.md](../AGENTS.md) dosyasındaki kurallar burada da geçerlidir. Bu dosya `backend/` için ek kuralları içerir. Komutlar `backend/` klasöründe çalıştırılır.

## Projeler ve referanslar

| Proje | Görev | Referans verebileceği projeler |
| --- | --- | --- |
| `src/EsraAtolye.Domain` | Varlıklar, değer nesneleri, iş kuralları, domain olayları | Hiçbiri; NuGet paketi de yok |
| `src/EsraAtolye.Application` | Komut ve sorgu işleyicileri, arayüzler, doğrulayıcılar | Domain |
| `src/EsraAtolye.Infrastructure` | EF Core, dış servis adapter'ları, e-posta, dosya depolama | Application |
| `src/EsraAtolye.Api` | Controller'lar, kimlik doğrulama, OpenAPI, DI kurulumu | Application, Infrastructure |
| `tests/EsraAtolye.UnitTests` | Birim testleri | Domain, Application |
| `tests/EsraAtolye.IntegrationTests` | `WebApplicationFactory<Program>` ile API testleri | Api |
| `tests/EsraAtolye.ArchitectureTests` | Katman kuralları (NetArchTest) | Hepsi |

- Bu tablodaki dışında proje referansı ekleme. Mimari testler bu kuralı CI'da denetler.
- Yeni proje (`.csproj`) açma.

## Modül klasörleri ([ADR-013](../docs/adr/0013-modul-haritasi.md))

- Domain, Application ve Infrastructure projelerinde her modülün kendi klasörü vardır: Common, Identity, Catalog, Cart, Ordering, Payments, Tailoring, Measurement, Notifications, Administration, Assistant, Learning. Kod, işin ait olduğu modülün klasörüne yazılır; namespace klasörü izler (ör. `EsraAtolye.Domain.Catalog`).
- Bir modül başka bir modülün varlıklarını, repository'lerini ya da tablolarını doğrudan kullanmaz. Modüller arası iletişim yalnızca Application'daki arayüzlerle ve domain olaylarıyla olur.
- Learning v1.0 içindir; klasörüne kod yazılmaz.

## Kod kuralları

- İş kuralı ihlalleri istisna atarak değil `Result` / `Result<T>` döndürerek bildirilir. Hata kodu biçimi `Modül.Kural` (ör. `Identity.EmailAlreadyExists`); mesaj Türkçe. `Guard` yalnızca programcı hataları içindir.
- Her kullanım senaryosu bir komut ya da sorgu ve tek bir işleyicidir; controller yalnızca `IDispatcher` çağırır ve `Result`'ı HTTP yanıtına çevirir. Doğrulama FluentValidation ile yazılır. MediatR ve AutoMapper kullanılmaz; eşleme elle yapılır.
- Veritabanına erişim Application'daki `IRepository<T, TId>` ve `IUnitOfWork` arayüzleriyle olur; işleyiciler `DbContext`'i doğrudan kullanmaz.
- Domain olayları aggregate'te `RaiseDomainEvent` ile eklenir ve `SaveChangesAsync` sonrasında yayınlanır.
- Hatalar `application/problem+json` (ProblemDetails) döner; alan hataları `errors` içinde, Türkçe.
- Uç yolları, alan adları, durum kodları ve `operationId`'ler `docs/api/openapi.yaml` ile birebir aynıdır. Her controller işleminin OpenAPI tag'i modül adıdır.
- Korumalı uçlarda roller politikayla korunur: `WorkshopOnly` (Workshop veya Admin), `AdminOnly` (yalnızca Admin).

## Veritabanı

- Tek `AppDbContext`; her tablo kendi modülünün şemasında durur (ör. `ToTable("products", "catalog")`). Tablo ve sütun adları `docs/uml/er-tablo-sozlugu.md` ile aynıdır (snake_case, tablolar çoğul).
- Tablo, sütun ya da ilişki eklemek veri modelini değiştirir: önce sözlükte yoksa dur ve sor.
- Migration'lar görevin kendi PR'ında, anlamlı bir adla eklenir (`dotnet ef migrations add <Ad> --project src/EsraAtolye.Infrastructure --startup-project src/EsraAtolye.Api`). Birleşmiş bir migration'ı düzenleme; yenisini ekle.
- Bağlantı dizesi `ConnectionStrings:Default` anahtarındadır; değeri yalnızca `dotnet user-secrets` ile girilir, `appsettings*.json` dosyalarına yazılmaz.

## Paketler ve derleme

- Paket sürümleri yalnızca `Directory.Packages.props` dosyasına yazılır; `.csproj` içinde `PackageReference` sürümsüz durur.
- `Directory.Build.props` içindeki `TreatWarningsAsErrors` açıktır: derleme uyarısız olmalıdır. Uyarıyı bastırarak değil, nedenini düzelterek geç.
- `nuget.config` yalnızca nuget.org'u kullanır; değiştirme.

## Testler

- Birim testleri `tests/EsraAtolye.UnitTests/<Modül>/` altında, entegrasyon testleri `tests/EsraAtolye.IntegrationTests/<Modül>/` altında.
- Entegrasyon testleri gerçek PostgreSQL'de, ayrı test veritabanıyla (`esra_atolye_test`) çalışır; bağlantı dizesi ortam değişkeninden (`ConnectionStrings__Default`) gelir.
- Test adları davranışı anlatır (ör. `Register_returns_409_when_email_exists`).
- Görev bitmeden `dotnet build` ve `dotnet test` yeşil olmalıdır.
