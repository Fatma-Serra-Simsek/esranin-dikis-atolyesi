# g6-22 — 2D görsel güncelleme süresi (NFR-03)

Tarih: 26 Aralık 2026
Hedef: bir seçimin 2D görsele yansıması 100 ms'nin altında olmalıdır (NFR-03, [ADR-008](../adr/0008-tasarim-gorsellestirme.md)).

**Sonuç:** Hedef sağlandı. 120 seçimin en kötüsü 4x CPU yavaşlatmasında 9,0 ms'dir.

## Yöntem

- Özelleştirme adımındaki (`CustomizeStep.tsx`) iki işaretin arası `performance.measure` ile alındı: `design-option-selected` (seçim anı) ve `design-preview-updated` (görselin katmanları değişti).
- İkinci işaret DOM güncellenince konur, ekrana çizimi kapsamaz. Bu yüzden seçimden sonraki ilk karenin bitişine kadar geçen süre de ayrıca alındı ("Ekrana çizim" sütunları).
- Her modelde 20 seçim yapıldı; seçenek grupları sırayla gezildi ve her seçim görseli değiştirdi.
- Ortam: ön yüzün üretim derlemesi (`vite build`), yerel gerçek API, 1440×900 pencere, Chromium 159 (ekransız), 4 çekirdekli Intel Xeon 2,30 GHz bulut makinesi. Yavaşlatma tarayıcının CPU yavaşlatmasıyla (4x) yapıldı.
- Seçimler geçici bir betikle yapıldı; betik repoda değildir.

## Sonuçlar (ms)

| Ortam | Model | Seçim | Güncelleme, ortalama | Güncelleme, en kötü | Ekrana çizim, ortalama | Ekrana çizim, en kötü |
| --- | --- | --- | --- | --- | --- | --- |
| Masaüstü | Elbise | 20 | 1,5 | 2,2 | 12,9 | 15,6 |
| Masaüstü | Etek | 20 | 1,0 | 1,3 | 12,1 | 17,9 |
| Masaüstü | Gömlek | 20 | 1,5 | 2,0 | 15,2 | 31,2 |
| 4x yavaşlatma | Elbise | 20 | 6,6 | 9,0 | 60,1 | 95,1 |
| 4x yavaşlatma | Etek | 20 | 5,1 | 7,0 | 29,0 | 37,7 |
| 4x yavaşlatma | Gömlek | 20 | 6,2 | 8,0 | 61,4 | 69,5 |

## Notlar

- Ekrana çizim süresi bir karelik beklemeyi (yaklaşık 16 ms) de içerir. Elbisede 4x yavaşlatmada en kötü değer 95,1 ms ile sınıra yakındır; v1.0'da görsele yeni katman eklenirse ölçüm yinelenmelidir.
- CPU yavaşlatması gerçek telefonun yerine geçmez. Gerçek telefondaki deneme g6-23 kontrolünde yapılır.
