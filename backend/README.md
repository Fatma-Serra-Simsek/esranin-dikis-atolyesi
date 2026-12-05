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
