# 3D model lisansları

## mannequin.glb

|        |                                                                                                          |
| ------ | -------------------------------------------------------------------------------------------------------- |
| Ne     | Terzi mankeni: gövde, takılabilir kol, ayak ve 9 ölçünün mezurası (g6-13, 3D ölçü rehberi)               |
| Kaynak | Bu proje için özgün üretildi: https://github.com/Fatma-Serra-Simsek/esranin-dikis-atolyesi               |
| Yazar  | Esra'nın Dikiş Atölyesi proje ekibi                                                                      |
| Lisans | [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/deed.tr) (kamu malına adanmış)     |
| Üretim | Basit geometrilerden: gövde, `docs/design/ozel-dikim-prototip.html` içindeki manken kesitlerinden örülür |

- Hazır bir modelden türetilmemiştir ve gerçek bir kişiyi tasvir etmez.
- Dosyada doku, yazı tipi ve dış bağlantı yoktur.
- Düğüm adları: `body`, `outline`, `seams`, `stand`; kol için `arm`, `arm-outline`, `arm-seams`; her ölçü için `<ölçü-kodu>-tape` ve `<ölçü-kodu>-tape-ticks` (ör. `bust-tape`, `arm-length-tape`). Rehber mezuraları ve kolu bu adlarla gösterip gizler; model değişirse adlar korunur.
