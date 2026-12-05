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

| Değişken            | Açıklama           | Örnek                   |
| ------------------- | ------------------ | ----------------------- |
| `VITE_API_BASE_URL` | Backend API adresi | `http://localhost:5080` |

## Çalıştırma

```bash
npm run dev
```

Uygulama http://localhost:5173 adresinde açılır.

## Betikler

| Betik                  | Ne yapar                                                        |
| ---------------------- | --------------------------------------------------------------- |
| `npm run dev`          | Geliştirme sunucusunu başlatır (anlık yenileme ile).            |
| `npm run build`        | Tür kontrolü yapar ve üretim paketini `dist/` klasörüne derler. |
| `npm run preview`      | `dist/` klasöründeki üretim paketini yerelde sunar.             |
| `npm run lint`         | oxlint ile kod denetimi yapar.                                  |
| `npm run typecheck`    | TypeScript tür kontrolü yapar.                                  |
| `npm run format`       | Prettier ile tüm dosyaları biçimlendirir.                       |
| `npm run format:check` | Biçimlendirmeye uymayan dosya olup olmadığını kontrol eder.     |

## Klasör yapısı

```
src/
├── app/            # Uygulama kabuğu: App.tsx, router.tsx, providers.tsx, geçici sayfalar
├── features/       # Özellik modülleri
│   ├── auth/
│   ├── catalog/
│   ├── cart/
│   ├── checkout/
│   ├── orders/
│   ├── design/
│   ├── workshop-panel/
│   ├── admin-panel/
│   └── assistant/
├── shared/         # Özellikler arası ortak kod
│   ├── ui/         # shadcn/ui bileşenleri
│   ├── lib/        # Yardımcılar (cn, env)
│   ├── api/        # API istemcisi
│   └── hooks/      # Ortak hook'lar
├── main.tsx
└── index.css       # Tailwind ve tema değişkenleri
```

`@/` takma adı `src/` klasörünü gösterir (ör. `import { Button } from '@/shared/ui/button'`).

shadcn/ui bileşeni eklemek için: `npx shadcn@latest add <bilesen>`. Bileşenler `src/shared/ui/` altına yazılır.
