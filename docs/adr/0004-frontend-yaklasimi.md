# ADR-004: Frontend yaklaşımı

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-12
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Backend ayrı bir ASP.NET Core Web API'dir (ADR-003); ön yüz bu API'yi OpenAPI sözleşmesi (`docs/api/openapi.yaml`) üzerinden kullanır.
- Ekipte React ve TypeScript deneyimi var.
- Müşteri ekranları mobil uyumlu olmalı; 2D özelleştirme ekranında bir seçimin görsele yansıması 100 ms'nin altında kalmalı (NFR-03, NFR-14).
- Prototip 10 günde çıkacak; sayfaların çoğu giriş gerektiren etkileşimli ekranlar (sepet, özel dikim sihirbazı, Esra ve admin panelleri).
- Arama motoru görünürlüğü (SEO) ürün sayfaları için ileride önemli olabilir, ama prototipte bir ölçüt değil.

## Seçenekler

### 1. React SPA (React + TypeScript + Vite)

- **Artıları**
  - Ekip React ve TypeScript biliyor; öğrenme maliyeti yok.
  - Ön yüz API'den bağımsız geliştirilir ve dağıtılır; tek bağı OpenAPI sözleşmesidir.
  - OpenAPI'den tip güvenli istemci (orval) ve sahte API (MSW) üretilir; backend hazır olmadan ön yüz ilerler.
  - Vite ile geliştirme sunucusu hızlıdır; çıktı statik dosyadır, ayrı sunucu çalıştırmak gerekmez.
  - SVG + React (2D tasarım) ve React Three Fiber (3D ölçü rehberi) için doğal ortamdır.
- **Eksileri**
  - Sayfalar tarayıcıda oluşur; SEO için ek iş (ön oluşturma) gerekir.
  - İlk yükleme, sunucuda oluşturulan sayfalara göre daha yavaştır.
  - Yönlendirme, veri önbelleği ve form gibi kararlar ayrıca verilmelidir (React Router, TanStack Query, React Hook Form + Zod).

### 2. Next.js

- **Artıları**
  - Sunucu tarafında oluşturma ve statik oluşturma sayesinde SEO ve ilk yükleme güçlüdür.
  - Yönlendirme ve veri çekme çatıyla birlikte gelir.
- **Eksileri**
  - Ayrı bir Node.js sunucusu gerekir; backend'in yanında ikinci bir sunucu katmanı ve dağıtım oluşur.
  - API rotaları ve sunucu bileşenleri, iş mantığının .NET API ile ön yüz arasında bölünmesine yol açabilir.
  - Sunucu ve istemci bileşeni ayrımı 10 günlük prototipte ek öğrenme ve hata kaynağıdır.

### 3. Blazor (WebAssembly)

- **Artıları**
  - Ön yüz de C# ile yazılır; backend ile tipler paylaşılabilir.
  - Tek dil, ekibin backend bilgisinden yararlanır.
- **Eksileri**
  - Ekipte Blazor deneyimi yok.
  - İndirme boyutu büyüktür; mobilde ilk açılış yavaştır.
  - Bileşen kütüphaneleri (shadcn/ui benzeri) ve 3D (Three.js) desteği React ekosistemine göre zayıftır.

## Karar

**React + TypeScript + Vite ile tek sayfalık uygulama (SPA)** kullanılacak.

## Gerekçe

- Ekip React ve TypeScript biliyor; 10 günlük süre yeni bir çatı öğrenmeye elvermez.
- Ön yüz API'den ayrı ve bağımsızdır; iki taraf yalnızca OpenAPI sözleşmesiyle bağlıdır.
- orval ile sözleşmeden tip güvenli istemci üretilir; sözleşme değişince ön yüzdeki uyumsuzluk derleme anında görünür.
- SEO ihtiyacı bu aşamada düşüktür; ekranların çoğu giriş gerektiren, etkileşimli ekranlardır.

## Sonuçlar

### Olumlu

- Ön yüz ve backend paralel geliştirilir; ön yüz sahte API (MSW) ile backend'i beklemeden başlar.
- Çıktı statik dosya olduğu için dağıtımı basittir.
- Ön yüz yapısı backend modül haritasıyla aynı adları kullanır (`features/`, ADR-013); kod denetimi oxlint ve Prettier ile yapılır (ADR-014).

### Olumsuz

- API ayrı bir kökenden (origin) çağrıldığı için backend'de CORS ayarı gerekir.
- Sayfalar tarayıcıda oluştuğu için arama motorları ürün sayfalarını sınırlı görür.

### Takip edilecekler

- SEO gerekirse v1.0'da ürün ve kumaş sayfaları için ön oluşturma (prerender) düşünülür.
- orval ile istemci üretimi g2-05'te uygulanıyor (`feature/g2-05-06-07-08` dalı); dal `main`'e birleşince bu ADR'nin karşılığı repoda tamamlanır.
