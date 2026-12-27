# G6 kontrolü (g6-23)

- **Tarih:** 2026-12-27 (taslak; otomatik ve belge kontrolleri). Manuel kabul ve Esra ile gözden geçirme yapılınca tarih güncellenir.
- **Katılımcılar:** Yazılacak. 1. bölümün ön denemesini ve 3., 4. bölümlerdeki kontrolleri asistan çalıştırdı.
- **G7'ye geçiş kararı:** Verilmedi. 6. bölümdeki maddeler kapanınca takım lideri yazar.

## 1. Manuel kabul (gerçek API; masaüstü ve 360 px)

Ekiple birlikte yapılacak. "Ön deneme" sütunu asistanın Chromium'da, yerel gerçek API ile yaptığı denemedir; ekip kabulünün yerine geçmez.

| Adım | Ön deneme | Masaüstü | 360 px |
| --- | --- | --- | --- |
| Elbise ile teklif talebi | Masaüstü ve 360 px'te geçti (360 px, g6-22 düzeltmesinden sonra) | | |
| Etek ile teklif talebi | Masaüstünde geçti; 360 px denenmedi | | |
| Gömlek ile teklif talebi | Masaüstünde geçti; 360 px denenmedi | | |
| Ürün sayfasından sihirbaza geçiş | Masaüstünde geçti | | |
| Kumaş sayfasından sihirbaza geçiş | 360 px'te geçti | | |
| Hatalı ölçü (aralık dışı) | Masaüstünde geçti | | |
| 3D ölçü rehberi ve değerin forma aktarılması | Masaüstünde geçti | | |
| 3D ölçü rehberi, gerçek telefonda | Denenmedi | – | |
| Ölçü profilinin dolması | Denenmedi | | |
| Talep alındı sayfası | Geçti | | |
| Sayfa yenilenince taslağın geri gelmesi | Masaüstünde geçti | | |

## 2. Esra ile gözden geçirme (en fazla 30 dakika)

| Konu | Esra'nın geri bildirimi | Sonuç |
| --- | --- | --- |
| 2D görsellerin gerçek modellere benzerliği | | |
| Seçenek adları | | |
| Ölçü aralıkları (modele göre) ve bel–göğüs 20 cm eşiği | | |
| Yazılı ölçü talimatları ve 3D rehberdeki adım metinleri | | |
| Gizli fermuarın yeri | | |

## 3. Kod ve süreç

| Kontrol | Sonuç |
| --- | --- |
| G6 PR'ları | #38, #39, #40, #41 ve #43 birleşti; çözülmemiş satır yorumu yok. #36 birleşmeden kapandı, yerine #39 geldi |
| Diğer açık PR'lar | Bu PR dışında yok. #42 (3D rehberin 9 ölçüye genişletilmesi), #44 (geliştirme sayfasındaki 3D manken düzeltmesi) ve #46 (10d, 11 ve 11b tasarımları) birleşti |
| `main` üzerinde CI | Yeşil (`4fdca5b`, #42, #43, #44 ve #46 dahil) |
| GitHub secret scanning | Asistan erişemedi; takım lideri GitHub'da Security > Secret scanning sayfasından bakmalı |
| ER sözlüğü | Güncel |
| Sözleşme eklemeleri | Ölçü kodları açıklaması ve `optionIds` `minItems: 1`, [docs/api/README.md](../api/README.md)'de kayıtlı |
| API sözleşmesi (`docs/api/openapi.yaml`) | Geçerli (6 uyarı, 0 hata) |
| 3D modelin lisans kaydı | Repoda: `frontend/public/models/LICENSE.md` |
| Backend (yerel, #43 birleşmeden önce; CI'da yeniden geçti) | `dotnet build` 0 uyarı; 15 mimari, 414 birim, 227 entegrasyon testi geçti (PostgreSQL ile) |
| Ön yüz (yerel, #42 ve #43 birlikte) | `lint`, `typecheck`, `format:check`, `build` hatasız |

## 4. Belgeler

| Görev | Çıktı | Sonuç |
| --- | --- | --- |
| g6-17 | [activity-custom-order.puml](../uml/activity-custom-order.puml) | Adım adları sihirbazla aynı; 3D rehber dalı bu kontrolde güncellendi (5. bölüm) |
| g6-18 | [state-custom-order.puml](../uml/state-custom-order.puml) | Kodla aynı |
| g6-19 | [class-tailoring.puml](../uml/class-tailoring.puml) | Üyeler kodla aynı; eksik `GarmentTemplateId` notu bu kontrolde eklendi (5. bölüm) |
| g6-20 | [ADR-007](../adr/0007-siparis-yasam-dongusu.md), [ADR-008](../adr/0008-tasarim-gorsellestirme.md), [ADR-011](../adr/0011-3d-ve-simulasyon-teknolojisi.md) | Repoda; ADR-008'e ölçüm sonucu eklendi |
| g6-21 | [docs/design/](../design/README.md) (`g7-prototip.html`, `ozel-dikim-prototip.html` ve PNG'leri) | Repoda; 10d, 11 ve 11b 9 ölçülü rehbere göre güncel (#46) |
| g6-22 | [g6-2d-olcum.md](g6-2d-olcum.md) | Repoda. 4x yavaşlatmada en kötü 9,0 ms (hedef 100 ms) |

## 5. Bulunan sorunlar ve nasıl kapatıldıkları

- **360 px'te kumaş adımı ekrandan taşıyordu:** bölüm 851 px genişliğe çıkıyor, "Ölçülere devam et" düğmesi görünmüyordu. #43'te düzeltildi.
- **Mobilde 2D görsel alanı saydamdı:** kaydırınca arkadaki seçenekler görünüyordu. #43'te düzeltildi.
- **Ölçü mankeninde Kol ve Bel yazıları üst üste biniyordu.** #43'te düzeltildi.
- **Eksik testler:** modül mimari kuralı ile gömlek ve kalça oran sınırları test edilmiyordu. #43'te eklendi.
- **Teslimat adresi:** gereksinim raporundaki Senaryo 5 ve 10e tasarımı adresi hâlâ teklif talebinde istiyordu; 20 Aralık kararına göre adres ödemede seçilir. Rapor bu kontrolde, tasarım #43'te düzeltildi.
- **3D rehberin kapsamı:** #42 ile rehber 9 ölçünün hepsinde açılıyor; aktivite diyagramı, Senaryo 5 ve gereksinim raporundaki FR-6.4 yalnızca göğüs çevresini anlatıyordu; FR-6.5 v1.0'da görünüyordu. Üçü de bu kontrolde güncellendi: FR-6.5'in 9 ölçülük kısmı v0.1'de, en az 10 ölçü ile kadın ve erkek manken v1.0'da.
- **Sınıf diyagramı (g6-19):** Catalog'daki `GarmentTemplateId` bağını anlatan not yoktu; eklendi ve PNG yeniden üretildi.

## 6. Açık kalanlar

- [ ] 1. bölümdeki manuel kabul (ekip), 3D rehberin gerçek telefonda denenmesi dahil.
- [ ] 2. bölümdeki Esra geri bildirimi.
- [ ] GitHub secret scanning sonucunun 3. bölüme yazılması.
- [ ] Bu PR'ın birleşmesi.
- [ ] #42'de yazılan 8 ölçünün adım metinlerini Esra'nın kontrol etmesi.
- [ ] Gereksinim raporundaki Senaryo 7 hâlâ "Öde" düğmesini anlatıyor; onaylanan teklif artık sepete eklenir (17 Aralık kararı). G7'de düzeltilmeli.
- [ ] G7'den önce netleşmesi gereken tasarım konuları ([docs/design/README.md](../design/README.md)).
- [ ] Katılımcıların yazılması.
- [ ] Plan tablosunda G6 görevlerinin "Bitti" yapılması.
- [ ] G7'ye geçiş kararı.
