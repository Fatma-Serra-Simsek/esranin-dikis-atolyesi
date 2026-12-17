# G4 kontrolü (g4-10)

- **Tarih:** 2026-12-17
- **Katılımcılar:** Serra (takım lideri), Esra. Esra'nın onayını takım lideri bildirdi. Melisa ve Zehra'nın katılımı henüz yazılmadı. 2. bölümdeki yerel kontrolleri asistan çalıştırdı.
- **G5'e geçiş kararı:** **Geçilir (2026-12-17, takım lideri); koşul: GitHub secret scanning sonucunun temiz çıkması.** Açık maddeler 5. bölümde.

## 1. Esra ile kabul denemesi

**Onaylandı (2026-12-17, takım lideri bildirdi).** Gerçek API, takım liderinin bilgisayarında, `Development` ortamında, Esra'nın `Workshop` hesabıyla denendi. Değişiklik istenmedi.

| Adım | Denenen | Sonuç |
| --- | --- | --- |
| 2 ürün ekleme | Fotoğraf yükleme, en az 3 beden ve stok; mağazada görünüm | Onaylandı |
| 2 kumaş ekleme | Bütün alanlar ve fotoğraf; mağazada görünüm | Onaylandı |
| Düzenleme | Fiyat, stok ve görsel sırası güncelleme; mağazada görünüm | Onaylandı |
| Pasife alma | Bir kaydı pasif yapma; mağazada görünüm | Onaylandı |
| Gizlilik | Fotoğraflarda müşteri/tanınabilir kişi yok; kayıtlar yerel veritabanında, repoya girmedi | Uygun |

- **Esra'nın notları ve düzeltmeler:** Onaylandı; metin, etiket, sıra veya iş akışında değişiklik istenmedi.
- **Görsel kimlik (g4-09):** Esra pudra ve adaçayı renk paletini, yazı tiplerini (Playfair Display, Plus Jakarta Sans) ve logoyu onayladı (2026-12-17, takım lideri bildirdi). Değişiklik istenmedi.

## 2. Kod ve süreç

| Kontrol | Sonuç |
| --- | --- |
| G4 PR'ları (#25, #26, #27, #28) | Birleşti; çözülmemiş inceleme yorumu yok |
| Açık PR | Yok (asistan kontrol etti) |
| `main` üzerinde CI | Yeşil — backend ve frontend (PR #28 birleştirme commit'i `6bf9757`) |
| GitHub secret scanning | |
| Yeni dosyalar | Modül haritasına uygun (ADR-013) |
| API sözleşmesi (`docs/api/openapi.yaml`) | Geçerli (6 uyarı, 0 hata); `413 PayloadTooLarge` tanımı mevcut |
| Backend (yerel) | `dotnet build` 0 uyarı; 125 birim ve 7 mimari test geçti |
| Entegrasyon testleri | 168 test `main` CI'da geçti (`6bf9757`) |
| Ön yüz (yerel) | `lint` (0 uyarı, 0 hata), `typecheck`, `format:check`, `build` hatasız |

## 3. Tasarım ve belgeler

| Kontrol | Çıktı | Sonuç |
| --- | --- | --- |
| Taslak 15 / Ürün yönetimi ekranı | [15-Urun-yonetimi-Masaustu.png](../design/15-Urun-yonetimi-Masaustu.png) | 15 numaralı ekranın tasarımı `docs/design/`'da güncel (g4-09, PR #28) |
| `g4-09` ekran tasarımları | [docs/design/](../design/README.md) (`00`, `01`–`09b`, `14`–`16`) | Tasarımlar Figma'da ve PNG'leri repoda; görsel kimlik Esra tarafından onaylandı (1. bölüm) |

## 4. Bulunan sorunlar ve düzeltmeler

- Esra kabul denemesinde ve yerel kontrollerde düzeltme gerektiren sorun çıkmadı.

## 5. Açık kalanlar

- [x] Esra ile kabul denemesi: onaylandı, değişiklik istenmedi.
- [x] Esra'nın görsel kimlik onayı (g4-09): onaylandı.
- [x] Açık PR ve `main` CI kontrolü: açık PR yok, CI yeşil (`6bf9757`).
- [ ] GitHub secret scanning sonucunun kontrol edilip 2. bölümdeki tabloya yazılması (G5'e geçiş bu sonuca bağlı).
- [ ] Melisa ve Zehra'nın katılımının yazılması (gerekirse).
- [ ] `docs/g4-10` PR'ının birleşmesi.
- [ ] Plan tablosunda G4 görevlerinin "Bitti" yapılması.
- [x] G5'e geçiş kararı (secret scanning temiz çıkarsa).
