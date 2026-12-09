# ADR-013: Modül haritası

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-07
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

İlk iskelette:

- Backend ve frontend modül adları eşleşmiyordu (ör. CustomDesign / design).
- 6 aylık üründeki eğitim modülü (Learning) yoktu.
- Esra paneli ve admin paneli modül gibi ele alınıyordu.

Yeni özellikler eklendikçe bu durum karışıklık yaratırdı.

## Seçenekler

### 1. Olduğu gibi bırakmak

- **Artıları**
  - Hiç iş gerektirmez.
- **Eksileri**
  - Aynı özellik iki tarafta farklı adlarla aranır.
  - Özellik eklendikçe karışıklık ve düzeltme maliyeti artar.

### 2. Yalnızca frontend adlarını düzeltmek

- **Artıları**
  - Az değişiklikle mevcut ad uyuşmazlığını giderir.
- **Eksileri**
  - Learning modülünün eksikliğini ve panellerin modül sayılmasını çözmez.
  - 6 aylık özellikler gelince harita yeniden değişir.

### 3. İki tarafı 6 aylık kapsamı kapsayan tek bir modül haritasına bağlamak

- **Artıları**
  - Bir özelliğin yeri iki tarafta da tek bakışta bulunur.
  - 6 aylık özelliklerin yeri baştan bellidir.
- **Eksileri**
  - İki tarafta da klasörleri yeniden adlandırmak gerekir.
  - Learning gibi bazı klasörler v1.0'a kadar boş kalır.

## Karar

**Tek modül haritası** kullanılacak.

- Backend modülleri iş alanlarıdır.
- Frontend'de her modül aynı adla (kebab-case) `features/` altında bulunur. Ortak çekirdek olan Common'ın karşılığı `shared/` klasörüdür.
- Paneller modül değil, `src/pages/` altındaki ekran alanlarıdır: `storefront`, `workshop`, `admin`.

| Backend modülü | Frontend klasörü (`frontend/src/`) |
| --- | --- |
| Common | `shared/` |
| Identity | `features/identity` |
| Catalog | `features/catalog` |
| Cart | `features/cart` |
| Ordering | `features/ordering` |
| Payments | `features/payments` |
| Tailoring | `features/tailoring` |
| Measurement | `features/measurement` |
| Assistant | `features/assistant` |
| Notifications | `features/notifications` |
| Administration | `features/administration` |
| Learning | `features/learning` |

## Gerekçe

- Bir özelliğin nereye ait olduğu iki tarafta da tek bakışta bulunur.
- 6 aylık özellikler mevcut kodu değiştirmeden kendi modüllerine eklenir.
- Düzeltme iş kodu yazılmadan yapıldığı için maliyeti çok düşüktür.

## Sonuçlar

### Olumlu

- OpenAPI tag'leri backend modül adlarını kullanır; sözleşme, backend ve frontend aynı adları paylaşır.
- "Workshop" ve "Admin" yalnızca rol adı olarak kalır.

### Olumsuz

- `/api/workshop` ve `/api/admin` uçları sahibi olan modülde yazılır; bir panelin uçları tek klasörde toplanmaz.

### Takip edilecekler

- Yeni modül yalnızca yeni bir ADR ile eklenir.
