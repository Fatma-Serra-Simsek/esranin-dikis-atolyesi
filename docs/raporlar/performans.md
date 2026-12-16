# Performans ölçümleri

Katalog uçlarının k6 yük testi sonuçları. Hedef NFR-01: 200 eşzamanlı kullanıcıda API yanıtı p95 < 500 ms ([gereksinim raporu](gereksinim-raporu.md#6-fonksiyonel-olmayan-gereksinimler)). Son ölçüm g10-01'de aynı betikle alınacak.

## Özet

| Ölçüm | Tarih | p95 | Hata oranı | Sonuç |
| --- | --- | --- | --- | --- |
| İlk ölçüm (g3-14) | 2026-12-16 | 1,59 ms | %0 (23.980 istekte 0) | Hedef sağlandı |

## İlk ölçüm (g3-14)

### Ortam

Release derlemesi, Development ortamı, Warning log düzeyi, yerel PostgreSQL (Docker), seed verisi.

| Alan | Değer |
| --- | --- |
| Makine | Intel Core i5-13420H (12 mantıksal işlemci), 16 GB bellek, Windows 11 Home |
| Yazılım | .NET SDK 10.0.404, PostgreSQL 17, k6 2.4.0 |
| Veri | 4 kategori, 12 ürün, 20 kumaş |
| Betik | [`backend/tests/load/catalog.js`](../../backend/tests/load/catalog.js) |
| Yük | 30 sn artış, 2 dk sabit 200 sanal kullanıcı, 10 sn iniş; istekler arasında 1 sn bekleme |

k6, API ve veritabanı aynı makinede çalıştı. Eşikler ve aşağıdaki süreler yalnızca sabit yük aşamasını kapsar. Betik ölçümden önce API'nin hazır olmasını bekler ve bütün uçları üçer kez çağırarak ısıtır.

### Sonuç

| Uç | İstek | Ortalama | p95 | p99 | En uzun |
| --- | --- | --- | --- | --- | --- |
| `/api/categories` | 4.796 | 0,53 ms | 1,54 ms | 2,49 ms | 11,71 ms |
| `/api/products` (farklı filtrelerle) | 4.796 | 0,56 ms | 1,64 ms | 2,41 ms | 10,66 ms |
| `/api/products/{id}` | 4.796 | 0,52 ms | 1,56 ms | 2,38 ms | 11,71 ms |
| `/api/fabrics` (farklı filtrelerle) | 4.796 | 0,56 ms | 1,64 ms | 2,38 ms | 8,22 ms |
| `/api/fabrics/{id}` | 4.796 | 0,53 ms | 1,54 ms | 2,39 ms | 11,71 ms |
| **Toplam** | **23.980** | **0,54 ms** | **1,59 ms** | **2,42 ms** | **11,71 ms** |

Testin tamamında (artış ve iniş dahil) saniyede yaklaşık 174 istek işlendi.

### Sonucu okurken

- **Yanıtlar önbellekten geldi.** Isıtma bütün adresleri önbelleğe alıyor ve test, 5 dakikalık önbellek süresinden kısa sürüyor. Sonuç, veritabanı sorgularının yük altındaki süresini göstermez.
- **Veri az.** Gerçek katalog büyüdüğünde süreler değişebilir.
- **Ağ gecikmesi yok.** İstekler aynı makineden geldi.

g10-01 için öneri: NFR-08'in istediği önbellekli ve önbelleksiz karşılaştırma bu ölçümde yok; son ölçümde eklenmeli.

## Ölçümü tekrarlama

k6 geliştirici makinesine bir kez kurulur; repoya paket eklenmez:

```powershell
winget install --id GrafanaLabs.k6 --exact
```

`docker compose up -d` ile veritabanını başlatın. `backend/` klasöründe bir terminalde API'yi açın (bağlantı dizesi user-secrets'tan okunur):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Serilog__MinimumLevel__Default = "Warning"
dotnet run -c Release --project src/EsraAtolye.Api -- --Serilog:MinimumLevel:Override:EsraAtolye.Infrastructure.Catalog.CatalogCache=Warning
```

`backend/` klasöründe ikinci bir terminalde testi çalıştırın:

```powershell
k6 run tests/load/catalog.js
```

API başka bir adresteyse `-e BASE_URL=http://localhost:5081` ekleyin. Eşiklerden biri aşılırsa k6 hata koduyla çıkar.
