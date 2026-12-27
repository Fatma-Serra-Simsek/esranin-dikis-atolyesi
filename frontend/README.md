# Frontend

Esra'nın Dikiş Atölyesi'nin web arayüzü: React + TypeScript + Vite, Tailwind CSS v4 ve shadcn/ui.

## Gereksinimler

- Node.js güncel LTS (Vite için en az 20.19 veya 22.12)
- npm (Node.js ile gelir)

## Kurulum

Komutları `frontend/` klasöründe çalıştırın:

```bash
npm ci
cp .env.example .env   # Windows PowerShell: Copy-Item .env.example .env
```

`.env` dosyası git'e girmez; örnek değerler `.env.example` dosyasındadır.

| Değişken            | Açıklama                                                    | Örnek                   |
| ------------------- | ----------------------------------------------------------- | ----------------------- |
| `VITE_API_BASE_URL` | Backend API adresi                                          | `http://localhost:5080` |
| `VITE_USE_MOCKS`    | Geliştirme modunda MSW sahte API'sini açar (`true`/`false`) | `true`                  |

## Çalıştırma

```bash
npm run dev
```

Uygulama http://localhost:5173 adresinde açılır.

## Betikler

| Betik                  | Ne yapar                                                                                                       |
| ---------------------- | -------------------------------------------------------------------------------------------------------------- |
| `npm run dev`          | Geliştirme sunucusunu başlatır (anlık yenileme ile).                                                           |
| `npm run build`        | Tür kontrolü yapar ve üretim paketini `dist/` klasörüne derler.                                                |
| `npm run preview`      | `dist/` klasöründeki üretim paketini yerelde sunar.                                                            |
| `npm run lint`         | oxlint ile kod denetimi yapar.                                                                                 |
| `npm run typecheck`    | TypeScript tür kontrolü yapar.                                                                                 |
| `npm run format`       | Prettier ile tüm dosyaları biçimlendirir.                                                                      |
| `npm run format:check` | Biçimlendirmeye uymayan dosya olup olmadığını kontrol eder.                                                    |
| `npm run api:gen`      | `docs/api/openapi.yaml` sözleşmesinden API tiplerini, TanStack Query hook'larını ve MSW handler'larını üretir. |

## API istemcisi ve sahte API (MSW)

- API tipleri ve sorgu hook'ları `src/shared/api/generated/` altına, MSW handler'ları `src/shared/api/mocks/generated/` altına `orval` ile üretilir ve repoya commit'lenir.
- `docs/api/openapi.yaml` değiştiğinde `npm run api:gen` komutunu çalıştırın; üretilen dosyaları elle düzenlemeyin.
- Geliştirme ortamında `VITE_USE_MOCKS=true` iken MSW devreye girer (`false` iken istekler `VITE_API_BASE_URL` adresine gider). Üretim paketine MSW dahil edilmez.
- Yalnızca sahte API (MSW) geliştirme denemeleri için tanımlı hesaplar: `musteri@ornek.test` (Customer), `esra@ornek.test` (Workshop), `admin@ornek.test` (Admin) — şifre `Deneme123`.

## Asistan sohbeti (G8)

Sohbet düğmesi ve penceresi `features/assistant` altındadır ve yalnızca mağaza sayfalarında (`StorefrontLayout`) görünür. Yanıt `POST /api/assistant/chat` ucundan Server-Sent Events olarak `fetch` + `ReadableStream` ile okunur (orval istemcisi akışı parça parça vermez); istek tipi orval'ın ürettiği `ChatRequest`'tir. Konuşma `sessionStorage`'da (`esra.assistant.chat`) tutulur.

**Sahte API ile** (`VITE_USE_MOCKS=true`): mesajda "fiyat" geçerse yönlendirme, "yedek" geçerse otomatik mesaj, "kapalı" geçerse 503, "sınır" geçerse 429 (5 sn), "kesil" geçerse yarıda kesilen yanıt döner.

**Gerçek API ile** (`VITE_USE_MOCKS=false`): backend'i ve asistan servisini (kök README, "Asistan servisi") açın, sonra şunları deneyin:

1. Üç örnek soru ve bir fiyat sorusu: yanıt parça parça gelir, fiyat sorusunda Esra'ya yönlendirir.
2. Asistan servisini kapatın: "Otomatik mesaj" etiketli yedek mesaj gelir; diğer sayfalar çalışır.
3. Bir dakikada 11 mesaj: uyarı çıkar, mesaj kutuda kalır, Gönder `Retry-After` süresi kadar pasif kalır.
4. Backend'i `Assistant__Enabled=false` ile açın: giriş alanının yerinde "Asistan şu an kapalı." yazar.
5. Girişli ve misafir kullanıcıyla ayrı ayrı; yanıt sürerken pencereyi kapatınca isteğin ağ sekmesinde iptal edildiği görülür.

## Klasör yapısı

```
src/
├── app/                  # Uygulama kabuğu: App.tsx, router.tsx, providers.tsx
├── pages/                # Ekran katmanı (role göre)
│   ├── storefront/       # Müşteri ekranları
│   ├── workshop/         # Esra'nın atölye paneli
│   └── admin/            # Admin paneli
├── features/             # Backend modülleriyle birebir eşleşen özellik modülleri
│   ├── identity/
│   ├── catalog/
│   │   ├── products/
│   │   └── fabrics/
│   ├── cart/
│   ├── ordering/         # Ödeme adımları, siparişler, adresler
│   ├── payments/
│   ├── tailoring/        # Şablonlar, 2D tasarım, özel sipariş, teklif
│   ├── measurement/      # Ölçü profili, 3D ölçü rehberi
│   ├── assistant/
│   ├── notifications/
│   ├── administration/
│   └── learning/         # v1.0 (şimdilik boş)
├── shared/               # Backend'deki Common modülünün karşılığı
│   ├── ui/               # shadcn/ui bileşenleri
│   ├── lib/              # Yardımcılar (cn, env)
│   ├── api/              # API istemcisi
│   └── hooks/            # Ortak hook'lar
├── main.tsx
└── index.css             # Tailwind ve tema değişkenleri
```

`features/` klasörleri backend modüllerinin karşılığıdır ([ADR-013](../docs/adr/0013-modul-haritasi.md)). "Workshop" ve "Admin" modül değil rol adlarıdır; yalnızca `pages/` altında ekran katmanı olarak yer alırlar.

`@/` takma adı `src/` klasörünü gösterir (ör. `import { Button } from '@/shared/ui/button'`).

shadcn/ui bileşeni eklemek için: `npx shadcn@latest add <bilesen>`. Bileşenler `src/shared/ui/` altına yazılır.
