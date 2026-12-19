# 2D kıyafet çizimleri (g6-09)

`skirt.svg`, `dress.svg` ve `shirt.svg` özel dikim sihirbazının 2D görselidir (FR-4.3, ADR-008). Çizimler teknik çizim tarzındadır ve terzi mankeni üzerindedir: önden görünüm büyük, arkadan görünüm küçüktür (g5-18 tasarım kararları 2–5). `docs/design/ozel-dikim-prototip.html` içindeki yer tutucu elbise örnek alınarak ekip için özgün çizilmiştir.

- Üç dosyada da aynı `viewBox` (`52 2 440 638`) vardır. Önden görünüm `<g data-view="front">`, arkadan görünüm `<g data-view="back">` içindedir.
- Dosyalarda script, dış bağlantı, gömülü yazı tipi ve metin yoktur. "Arka" yazısı `GarmentPreview` bileşeninin HTML'idir.
- Dosyalar SVGO ile küçültülür; her biri 60 KB'ın altındadır.

## Katmanlar

Her seçenek ayrı bir katmandır: `<g data-group="sleeve" data-option="long-sleeve">`. `data-option` değerleri seed'deki (g6-02) seçenek kodlarıyla birebir aynıdır. `GarmentPreview` seçili olmayan katmanlara `hidden` özniteliğini koyar; SVG bir kez yerleştirilir.

| Model          | Grup    | Katmanlar (ilk seçenek varsayılan)               |
| -------------- | ------- | ------------------------------------------------ |
| Etek (SKIRT)   | length  | mini, midi, maxi                                 |
|                | pocket  | no-pocket, side-pocket                           |
|                | closure | zipper (yalnızca arkada), buttons                |
| Elbise (DRESS) | collar  | round-neck, v-neck, square-neck                  |
|                | sleeve  | short-sleeve, long-sleeve, sleeveless            |
|                | length  | mini, midi, maxi                                 |
|                | pocket  | no-pocket, side-pocket                           |
|                | closure | zipper (gizli fermuar, yalnızca arkada), buttons |
| Gömlek (SHIRT) | collar  | classic-collar, mandarin-collar, camp-collar     |
|                | sleeve  | short-sleeve, three-quarter-sleeve, long-sleeve  |
|                | length  | regular, cropped, tunic                          |
|                | pocket  | no-pocket, chest-pocket                          |
|                | closure | buttons, hidden-placket                          |

- Bir seçeneğin çizimi başka bir grubun seçimine bağlıysa katman iç içe yazılır. Örnek: elbisedeki düğme patı yakaya göre başlar ve boya göre biter; bu yüzden `closure/buttons` katmanının içinde `collar/*` ve `length/*` katmanları vardır. İç katman yalnızca iki seçim de doğruysa görünür.
- Hiçbir şey çizilmeyen seçenek (ör. `no-pocket`) yine boş bir katman olarak durur.
- Manken ve ayak `class="mannequin"` grubundadır ve her zaman görünür.

## Sınıflar

Renkler `src/index.css` içindeki `.garment-preview` kurallarındadır; dosyada renk yoktur.

| Sınıf                  | Ne                                                                                                                   |
| ---------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `fabric`               | Kumaş giydirilecek alan (yalnızca dolgu). Dolgu, kumaşın görselini kullanan bir `<pattern>`'dır; kumaş yoksa düz gri |
| `ol`                   | Kenar çizgisi; kumaş dolgusundan sonra gelir, desen çizgiyi örtmez                                                   |
| `se`, `fo`, `st`       | Dikiş, kıvrım ve çıtçıt (kesikli) çizgileri                                                                          |
| `bt`, `dot`            | Düğme                                                                                                                |
| `fm`, `fl`, `wd`, `in` | Manken gövdesi, manken çizgileri, ayak ve yakadan görünen iç                                                         |

## Yeni seçenek ekleme

1. Seed'e (g6-02) seçeneği ekle; kodu küçük harf ve kısa çizgili olsun.
2. İlgili SVG'de, grubun öteki katmanlarının yanına aynı biçimde yeni bir `<g data-group="…" data-option="…">` ekle. Önde ve arkada görünüyorsa iki görünüme de ekle. Kumaşlı alanı `fabric` (çizgisiz), kenarını hemen ardından `ol` ile çiz.
3. Seçeneğin küçük resmi farklı bir bölge gerektiriyorsa `labels.ts` içindeki `GARMENT_CROPS` kutusunu güncelle; Türkçe adını `OPTION_NAMES`'e, kodu `GARMENT_OPTION_CODES`'a ekle.
4. Dosyayı SVGO ile küçült. Grupları ve boş katmanları silmeyen ayar: `collapseGroups`, `removeEmptyContainers`, `mergePaths`, `moveElemsAttrsToGroup`, `moveGroupAttrsToElems` ve `cleanupIds` kapalı, `removeUnknownsAndDefaults` için `keepDataAttrs: true`.
5. `npm run dev` ile `/_gelistirme/kaliplar` sayfasını aç ve bütün kombinasyonları kontrol et.
