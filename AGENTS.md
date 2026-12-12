# Yapay zekâ asistanları için proje kuralları

Bu dosya Cursor, Antigravity ve AGENTS.md okuyan diğer asistanlar içindir. Asistan bu repoda çalışırken buradaki kurallara uyar. İnsanlar için süreç kuralları [CONTRIBUTING.md](CONTRIBUTING.md) dosyasındadır; ikisi çelişmez.

## Önce oku

- `backend/` altında bir dosyayı değiştireceksen önce [backend/AGENTS.md](backend/AGENTS.md) dosyasını oku.
- `frontend/` altında bir dosyayı değiştireceksen önce [frontend/AGENTS.md](frontend/AGENTS.md) dosyasını oku.
- API ile ilgili her işte [docs/api/openapi.yaml](docs/api/openapi.yaml) ve [docs/api/README.md](docs/api/README.md) esastır.
- Veriyle ilgili her işte [docs/uml/er-tablo-sozlugu.md](docs/uml/er-tablo-sozlugu.md) esastır.

## Proje

Esra'nın Dikiş Atölyesi: hazır ürün satışı, özel dikim (2D tasarım, ölçü, Esra'dan teklif), Esra paneli, admin paneli ve yapay zekâ asistanı olan bir web platformu. Üç kişilik öğrenci ekibi 10 günlük bir prototip (v0.1) geliştiriyor; 6 aylık ürün (v1.0) daha sonra gelecek. Mimari: modüler monolit, Clean Architecture; asistan ayrı bir Python servisidir.

| Alan | Seçim |
| --- | --- |
| Backend | C# 14, .NET 10, ASP.NET Core Web API, EF Core + Npgsql, FluentValidation, Serilog, xUnit, NetArchTest, OpenAPI + Scalar |
| Frontend | React + TypeScript + Vite, Tailwind CSS v4, shadcn/ui, React Router, TanStack Query, React Hook Form + Zod, oxlint, Prettier |
| Veritabanı | PostgreSQL 17 (Docker Compose) |
| Asistan | Python 3.12 + FastAPI (`assistant/`, G8'de gelecek) |
| Yerel ortam | API http://localhost:5080, ön yüz http://localhost:5173, Mailpit http://localhost:8025, veritabanı `esra_atolye` |

## Modül haritası ([ADR-013](docs/adr/0013-modul-haritasi.md))

Backend modülleri iş alanlarıdır. Frontend'de her modülün aynı adlı (kebab-case) bir `features/` klasörü vardır. OpenAPI tag'i backend modülünün adıdır; veritabanı şeması modül adının snake_case halidir.

| Backend modülü | Frontend | Kapsam |
| --- | --- | --- |
| Common | `shared/` | Ortak çekirdek |
| Identity | `features/identity` | Giriş, kayıt, roller, kullanıcı yönetimi |
| Catalog | `features/catalog` (`products/`, `fabrics/`) | Kategori, ürün, kumaş |
| Cart | `features/cart` | Sepet |
| Ordering | `features/ordering` | Ödeme adımları, siparişler, adresler, Esra paneli özeti |
| Payments | `features/payments` | iyzico ödemesi |
| Tailoring | `features/tailoring` | Şablonlar, 2D tasarım, özel sipariş, teklif |
| Measurement | `features/measurement` | Ölçü profili, 3D ölçü rehberi |
| Notifications | `features/notifications` | E-posta bildirimleri |
| Administration | `features/administration` | Site ayarları, işlem kaydı, sistem durumu |
| Assistant | `features/assistant` | Asistan sohbeti, SSS yönetimi |
| Learning | `features/learning` | v1.0; şimdilik boş, dokunma |

- "Workshop" (Esra paneli) ve "Admin" modül değil, **rol** adıdır. Ekranları `frontend/src/pages/workshop` ve `frontend/src/pages/admin` altındadır; backend'de modül klasörü olarak açılmaz.
- `/api/workshop/*` ve `/api/admin/*` uçlarının kodu, işin ait olduğu modülde yazılır (ör. `/api/admin/users` → Identity, `/api/admin/categories` → Catalog, `/api/admin/faqs` → Assistant, `/api/workshop/summary` → Ordering).
- Yeni modül açılmaz. Bir iş hiçbir modüle sığmıyorsa dur ve takım liderine sor.

## Roller

| Rol | Kim | Erişim |
| --- | --- | --- |
| `Customer` | Müşteri | Mağaza, sepet, özel dikim, kendi siparişleri |
| `Workshop` | Esra (atölye yöneticisi) | Esra paneli (`/panel`, `/api/workshop/*`) |
| `Admin` | Sistem yöneticisi (takım lideri) | Admin paneli (`/admin`, `/api/admin/*`) ve Esra paneli |

Politikalar: `WorkshopOnly` (Workshop veya Admin), `AdminOnly` (yalnızca Admin).

## Görevle çalışma kuralları

Her iş bir ClickUp görev kartına bağlıdır. Kart; Amaç, Açıklama, Kapsam ve kabul kriterleri, Bağımlılıklar bölümlerinden oluşur. Kullanıcı kartı sohbete yapıştırır.

1. **Önce plan.** Kod yazmadan önce kartı oku, hangi dosyaları oluşturup değiştireceğini ve sırayı kısa bir plan olarak yaz; kullanıcının onayını bekle.
2. **Yalnızca kartın kapsamı.** Yalnızca kartın "Açıklama" ve "Kapsam içinde" bölümlerindekini yap. "Kapsam dışı" maddelere ve başka görevlerin işine girme. Gerekli gördüğün ek bir iş varsa yapma; "sonraki görev için not" olarak yaz.
3. **Önkoşullar.** Kartın "Önce bitmesi gerekenler" görevlerinin çıktıları repoda yoksa ya da karttan farklıysa varsayım yapma; dur ve sor.
4. **Adlar birebir.** Dosya yolları, sınıf, uç ve alan adları kartta, API sözleşmesinde ve bu dosyada nasılsa öyle kullanılır.
5. **Paket ekleme.** Kartta ya da teknoloji listesinde adı geçmeyen bir paket gerçekten gerekiyorsa, eklemeden önce gerekçesiyle sor. MediatR ve AutoMapper hiçbir koşulda kullanılmaz (ticari lisans). Paket sürümü uydurma; kurulumu resmi komutlarla yaptır (`dotnet add package`, `npm install`).
6. **Sözleşme önce gelir.** Kod ile `docs/api/openapi.yaml` uyuşmuyorsa sözleşmeyi kendi başına değiştirme. Farkı kullanıcıya bildir; değişiklik [docs/api/README.md](docs/api/README.md) içindeki süreçle yapılır.
7. **Çelişki.** Kart ile bu dosya, sözleşme ya da repodaki kod çelişirse tahmin etme; çelişkiyi açıkça yaz ve kullanıcıya sor.
8. **Bitiş raporu.** İş bitince kartın kabul kriterlerini tek tek "sağlandı / sağlanmadı" olarak raporla ve çalıştırılması gereken kontrol komutlarını yaz.
9. Açıklamaları ve kullanıcıya görünen metinleri Türkçe yaz. Kod (sınıf, değişken, uç, tablo adları) İngilizce kalır.

## Güvenlik (repo public)

- Şifre, API anahtarı, JWT imza anahtarı, bağlantı dizesi ve gerçek müşteri verisi **asla** bir dosyaya, koda, teste ya da commit'e yazılmaz.
- Backend sırları `dotnet user-secrets` ile, Docker değişkenleri kökteki `.env` ile, ön yüz değişkenleri `frontend/.env` ile tutulur. `.env` dosyaları git'e girmez; yalnızca sahte değerli `.env.example` dosyaları commit'lenir.
- CI'da yalnızca CI'a özel test değerleri kullanılır.
- Sır gerektiren bir adımda değeri kullanıcıdan isteme; kullanıcıya hangi komutu kendi makinesinde çalıştıracağını yaz.

## Git ve GitHub

- Görev `main`'den açılan bir dalda yapılır. Dal adı yalnızca tür ve görev ID'sidir, kısa ad yazılmaz: `feature/<görev-id>`, `fix/<görev-id>`, `docs/<görev-id>` veya `test/<görev-id>` (ör. `feature/g3-04`). `test/` yalnızca kartında "Tür: Test" yazan görevler içindir (ör. `test/g2-14`).
- Kullanıcı isterse aynı gruptaki birbirine bağlı birkaç görev tek dalda yapılır; dal adında ID'ler grup önekiyle bir kez yazılır: `feature/g2-05-06-07-08`. Görevleri kullanıcının verdiği sırayla yap; bir görevin önce bitmesi gereken görevi ne dalda ne `main`'de yoksa başlama, kullanıcıya söyle.
- Commit mesajı görev ID'siyle başlar: `g2-01: Result ve Error siniflari eklendi`. Tek dalda birkaç görev varsa her commit tek bir göreve aittir ve o görevin ID'siyle başlar.
- `main`'e doğrudan push, force push, dal silme, PR birleştirme ve geçmişi yeniden yazma yapma ve önerme.
- PR, `.github/pull_request_template.md` şablonuyla açılır; PR açıklamasını yazmak istenirse şablonun bölümlerini doldur.
- Veri silen komutları (ör. `docker compose down -v`, veritabanını düşürme) kullanıcı açıkça istemedikçe çalıştırma.

## Kontrol komutları

| Alan | Komut (klasöründe) |
| --- | --- |
| Backend | `dotnet build` (uyarısız), `dotnet test` |
| Frontend | `npm run lint`, `npm run typecheck`, `npm run format:check`, `npm run build` |
| API sözleşmesi | `npx @redocly/cli lint docs/api/openapi.yaml` (repo kökünde) |
| Docker | `docker compose up -d`, `docker compose ps` |

CI bu kontrollerin aynısını her PR'da çalıştırır; kırmızı CI ile PR birleştirilmez.

## Belgeler

- Mimari kararlar: `docs/adr/NNNN-baslik.md` (şablon: Başlık, Durum, Tarih, Bağlam, Seçenekler, Karar, Gerekçe, Sonuçlar).
- Diyagramlar: `docs/uml/*.puml` (PlantUML) ve dışa aktarılmış PNG.
- Ekip notları ve grup kontrolleri: `docs/scrum/`.
- Kullanıcı için hazır istem şablonları: [docs/ai/istem-sablonlari.md](docs/ai/istem-sablonlari.md).
