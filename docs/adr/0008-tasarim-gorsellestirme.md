# ADR-008: Tasarım görselleştirme (2D)

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-20
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Özel dikim sihirbazında müşteri model seçer, yaka, kol, boy, cep ve kapama seçeneklerini değiştirir ve atölye kumaşını seçer. Her seçim görselde anında görünmelidir (FR-4.3) ve kumaş görsele desen olarak giydirilmelidir (FR-4.4).
- Hedef: bir seçimin görsele yansıması 100 ms'nin altında olmalıdır (NFR-03).
- Prototipte üç model vardır (etek, elbise, gömlek); v1.0'da en az sekiz model olacaktır (FR-4.1). Kıyafetin 3D önizlemesi v1.0'dadır (FR-4.8).
- Çizimler ekip içinde, bir tasarım aracıyla hazırlanabilmeli ve repoda gözden geçirilebilmelidir.

## Seçenekler

### 1. 2D SVG, seçenek başına katman

Her model tek bir SVG dosyasıdır; her seçenek bir `<g>` katmanıdır. Seçim değişince yalnızca katmanların görünürlüğü değişir.

- **Artıları**
  - Güncelleme çok ucuzdur: çizim yeniden üretilmez, yalnızca öznitelik değişir.
  - Vektördür; her ekran boyutunda keskindir, dosyalar küçüktür.
  - Kumaş, SVG `<pattern>` ile desen olarak giydirilir.
  - Ekranda okunur metin ve erişilebilir ad vermek kolaydır.
- **Eksileri**
  - Her yeni seçenek için yeni bir katman çizilmelidir.
  - Kumaş düz bir desen olarak görünür; kıvrım ve gölge yoktur.

### 2. 2D Canvas

Seçimlere göre görsel her değişiklikte JavaScript ile yeniden çizilir.

- **Artıları**
  - Piksel düzeyinde efektler mümkündür.
- **Eksileri**
  - Çizim kodla yazılır; tasarım aracında hazırlanıp repoda incelenemez.
  - Erişilebilirlik ve keskinlik için ek iş gerekir.

### 3. 3D (Three.js)

Kıyafet bir 3D modelde gösterilir.

- **Artıları**
  - En gerçekçi sonuç; döndürülebilir.
- **Eksileri**
  - Her model ve seçenek için 3D varlık üretmek prototip süresine sığmaz.
  - Paket boyutu ve düşük güçlü telefonlarda performans riski.

## Karar

**Prototipte 2D SVG; kıyafetin 3D önizlemesi sonraki sürümde (FR-4.8).**

- Çizimler `frontend/src/features/tailoring/garments` altındadır: `skirt.svg`, `dress.svg`, `shirt.svg` (her biri 25 KB'ın altında), önden ve arkadan görünüm aynı dosyada.
- Kural: **seçenek kodu = katman kimliği.** Katman `<g data-group="sleeve" data-option="long-sleeve">` biçimindedir; `data-option` seed'deki (g6-02) seçenek koduyla birebir aynıdır.
- `GarmentPreview` SVG'yi bir kez yerleştirir; seçim değişince yalnızca seçili olmayan katmanlara `hidden` koyar. Kumaş, ilk görselinden üretilen bir `<pattern>` ile `fabric` sınıflı alanlara giydirilir.
- Aynı bileşen sihirbazın bütün adımlarında, özet ve "talep alındı" sayfasında kullanılır; G7'de Esra'nın teklif ekranında da kullanılacaktır.

## Gerekçe

- Katman göster/gizle yöntemi, 100 ms hedefinin (NFR-03) çok altında kalması beklenen en ucuz güncellemedir. Ölçüm g6-22'de tarayıcının Performance API'siyle yapılacak ve `docs/scrum/g6-2d-olcum.md`'ye yazılacaktır; o zamana kadar 100 ms bir hedeftir.
- Dosyalar küçüktür, ilk açılışta ek paket indirilmez.
- Çizim bir tasarım aracında yapılır ve metin dosyası olarak incelenebilir.
- 3D varlık üretmek prototip süresine sığmaz; 3D yalnızca ölçü rehberindeki küçük bir kesitte kullanılır (ADR-011).

## Sonuçlar

- **Olumlu:** Gerçek API'deki bütün seçenek kodlarının SVG'de karşılığı vardır (g6-16 kontrolü). Görsel sihirbaz dışında da yeniden kullanılır.
- **Olumsuz:** Yeni bir seçenek yeni bir katman ister; çizim ve seed birlikte güncellenmelidir. Kumaş düz desen olarak görünür.
- **Takip edilecekler:** NFR-03 ölçümü (g6-22); v1.0'da yeni modeller için aynı katman kuralı; kıyafetin 3D önizlemesi (FR-4.8).
