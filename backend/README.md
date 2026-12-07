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
