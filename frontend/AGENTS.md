# Frontend kuralları (yapay zekâ asistanları için)

Kök [AGENTS.md](../AGENTS.md) dosyasındaki kurallar burada da geçerlidir. Bu dosya `frontend/` için ek kuralları içerir. Komutlar `frontend/` klasöründe çalıştırılır.

## Klasörler ve katmanlar

```
src/
├── app/        # Uygulama kabuğu: App.tsx, router.tsx, providers.tsx
├── pages/      # Ekran katmanı: storefront (müşteri), workshop (Esra paneli), admin (admin paneli)
├── features/   # Backend modülleriyle aynı adlı özellik klasörleri
└── shared/     # ui (shadcn bileşenleri), lib, api, hooks
```

- Bağımlılık yönü: `app` → `pages` → `features` → `shared`. Ters yönde içe aktarma yapılmaz: `features` sayfalardan, `shared` feature'lardan içe aktarmaz.
- Bir feature, başka bir feature'ın yalnızca o feature'ın `index.ts` dosyasından dışa açtıklarını kullanır; iç dosyalarına erişmez.
- Sayfa bileşenleri `pages/` altında durur ve feature bileşenlerini birleştirir. İş mantığı ve form bileşenleri ilgili feature'dadır.
- Yeni üst düzey klasör ve yeni feature klasörü açılmaz ([ADR-013](../docs/adr/0013-modul-haritasi.md)). `features/learning` v1.0 içindir; dokunma.
- İçe aktarmalarda `@/` takma adı kullanılır (ör. `import { Button } from '@/shared/ui/button'`).

## Rotalar

| Adres                                              | Sayfa alanı        | Kimler                        |
| -------------------------------------------------- | ------------------ | ----------------------------- |
| `/`, `/giris`, `/kayit` ve diğer müşteri sayfaları | `pages/storefront` | Herkes (bazıları giriş ister) |
| `/panel`                                           | `pages/workshop`   | Workshop ve Admin             |
| `/admin`                                           | `pages/admin`      | Yalnızca Admin                |

Arayüzdeki rota koruması yalnızca kolaylıktır; asıl güvenlik API'deki rol politikalarıdır.

## API ile çalışma

- API tipleri ve TanStack Query hook'ları `docs/api/openapi.yaml` dosyasından orval ile üretilir (`npm run api:gen`, g2-05'ten itibaren). Üretilen dosyalar elle düzenlenmez; istek tipi ya da uç elle yazılmaz.
- Sözleşmede olmayan bir uca ya da alana ihtiyaç varsa kodu uydurma; dur ve kullanıcıya bildir (sözleşme değişikliği süreci: `docs/api/README.md`).
- Backend hazır değilken sahte API (MSW) kullanılır; `VITE_USE_MOCKS` ortam değişkeniyle açılıp kapanır.
- Ortam değişkenleri yalnızca `src/shared/lib/env.ts` üzerinden okunur; yeni bir değişken gerekiyorsa `frontend/.env.example` dosyasına sahte değeriyle eklenir.

## Arayüz

- Bileşenler shadcn/ui (`npx shadcn@latest add <bilesen>`, `src/shared/ui/` altına yazılır) ve Tailwind CSS v4 ile yazılır. Başka bir bileşen ya da CSS kütüphanesi eklenmez.
- Sınıf birleştirme için `cn` (`@/shared/lib/utils`) kullanılır.
- Renk ve yazı tipi değişkenleri `src/index.css` içindedir; bileşenlere sabit renk kodu yazılmaz.
- Formlar React Hook Form + Zod ile yazılır; doğrulama kuralları backend'deki kurallarla aynıdır, mesajlar Türkçedir.
- Arayüz 360 px genişlikten itibaren mobil uyumludur. Yalnızca ikon olan düğmelerde `aria-label` bulunur.
- Kullanıcıya görünen tüm metinler Türkçedir.

## Biçim ve kontrol

- Biçim Prettier ile (`.prettierrc`: tek tırnak, noktalı virgül, satır genişliği 100); kod denetimi oxlint ile (`.oxlintrc.json`). Kural kapatmak için yorum ekleme; nedenini düzelt.
- Paketler `npm install` ile eklenir ve `package-lock.json` commit'lenir. Kart ya da kök AGENTS.md'deki teknoloji listesinde olmayan paket sormadan eklenmez.
- Görev bitmeden `npm run lint`, `npm run typecheck`, `npm run format:check` ve `npm run build` hatasız olmalıdır.
