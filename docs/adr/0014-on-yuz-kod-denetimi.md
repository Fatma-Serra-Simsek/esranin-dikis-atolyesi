# ADR-014: Ön yüz kod denetimi

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-07
- **Karar verenler:** Takım lideri

Karar g1-03 incelemesinde (PR #3) alındı; bu belge onu kaydeder.

## Bağlam

- Ön yüz kodu her PR'da CI'da denetlenir.
- Vite'ın güncel `react-ts` şablonu ESLint yerine oxlint ile gelir.
- Biçimlendirme Prettier ile yapılır; denetleyici onunla çakışmamalıdır.

## Seçenekler

### 1. oxlint

- **Artıları**
  - Şablonla hazır gelir, ek kurulum gerektirmez.
  - Biçim kuralı içermediği için Prettier ile çakışmaz.
- **Eksileri**
  - Eklenti ve kural sayısı ESLint'ten azdır.

### 2. ESLint

- **Artıları**
  - Eklenti ve kaynak sayısı fazladır, yaygın bilinir.
- **Eksileri**
  - Şablonun denetleyicisini değiştirmek ve ek paketler kurmak gerekir.
  - Prettier ile çakışmaması için ayrıca `eslint-config-prettier` gerekir.

## Karar

Ön yüzde **oxlint** kullanılacak. Biçimlendirme Prettier'da kalır.

## Gerekçe

- Şablonun denetleyicisini korumak ek paket ve ayar gerektirmez.
- oxlint ile Prettier'ın görevleri ayrıdır, çakışma ayarı gerekmez.

## Sonuçlar

### Olumlu

- `npm run lint` tek araçla çalışır ve CI'da her PR'da denetlenir.

### Olumsuz

- Yalnızca ESLint eklentisi olarak bulunan kurallar kullanılamaz.

### Takip edilecekler

- `src/shared/ui/**` için `only-export-components` kuralı kapalıdır; shadcn/ui bileşenleri varyant fonksiyonlarını da dışa aktarır.
