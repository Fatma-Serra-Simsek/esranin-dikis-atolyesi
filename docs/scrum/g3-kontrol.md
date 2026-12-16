# G3 kontrolü (g3-15)

- **Tarih:** 2026-12-16
- **Katılımcılar:** Bekliyor. Serra (takım lideri), Melisa, Zehra ve Esra'nın katılımı takım liderince yazılacak. 1, 3 ve 4. bölümlerdeki kontrolleri asistan çalıştırdı.
- **G4'e geçiş kararı:** **Bekliyor.** Esra'nın alan onayı (2. bölüm) ve 6. bölümdeki maddeler tamamlanınca takım lideri yazacak.

## 1. Manuel kabul

Ön yüz gerçek API'ye bağlı (`VITE_USE_MOCKS=false`), yerel PostgreSQL, seed verisi. Masaüstü 1280 px, mobil 360 px.

| Ekran | Denenen | Masaüstü | 360 px |
| --- | --- | --- | --- |
| Ana sayfa | Tanıtım alanı, öne çıkan ürünler | Düzgün | Düzgün |
| Ürün listesi | Kategori, beden, fiyat ve birleşik filtre; dört sıralama | Sonuçlar doğru | Filtre paneli ve fiyat doğrulaması çalışıyor |
| Ürün detayı | Görseller, açıklama, beden seçimi, stok, tükenen beden | Düzgün | Düzgün |
| Kumaş listesi | Tür, renk, karışım, fiyat ve birleşik filtre | Sonuçlar doğru | Düzgün |
| Kumaş detayı | Karışım, esneme, kalınlık, bakım, metre fiyatı, stok | Düzgün | Düzgün |
| Sayfalama | Ürün ve kumaş listesinde bütün sayfalar | Denenmedi | Çalışıyor |
| Boş sonuç | "Filtreleri temizle" düğmesi görünüyor | Düzgün | Düzgün |
| API kapalı | Beş katalog sayfasında hata ekranı; API açılınca "Tekrar dene" veriyi getirdi | Denenmedi | Çalışıyor |
| Olmayan kayıt | Ürün, kumaş ve sayfa için 404 ekranı | Düzgün | Düzgün |

- Hiçbir sayfada yatay taşma ya da kırık görsel yok.
- **Sayfalama:** Seed'deki 12 ürün ve 20 kumaş, 24'lük sayfaya sığdığı için sayfalama normalde görünmüyor. Denemede istekteki `pageSize` tarayıcıda 6'ya çevrildi; yanıtlar gerçek API'den geldi.

## 2. Esra ile alan kontrolü

**Bekliyor.** Seed örnek veri olduğu için değerler değil, alanlar onaylanacak.

| Konu | Sistemdeki hali | Esra'nın yanıtı |
| --- | --- | --- |
| Kumaş alanları | Tür, renk, karışım, esneme (Yok, Düşük, Orta, Yüksek), kalınlık (İnce, Orta, Kalın), bakım talimatı, metre fiyatı, stok (metre) | Bekliyor |
| Ürün alanları | Kategori, ad, açıklama, fiyat, beden ve beden başına stok, fotoğraflar | Bekliyor |
| Bedenler | XS, S, M, L, XL, XXL, 36, 38, 40, 42, 44, 46 | Bekliyor |
| Kumaş türleri | Pamuklu, Keten, Krep, Saten, Şifon, Viskon, Kadife, Denim, Penye, Yünlü | Bekliyor |
| Renkler | Beyaz, Ekru, Bej, Siyah, Gri, Lacivert, Mavi, Yeşil, Kırmızı, Bordo, Pembe, Sarı, Kahverengi, Mor, Desenli | Bekliyor |
| Üründe kumaş bilgisi | Ayrı alan yok; yalnızca açıklamada yazılabiliyor | v1.0'a bırakıldı (takım lideri, sorun 1) |

Sabit listeler ön yüz ile seed'de aynı. Değişiklik gerekirse G4 başlamadan ayrı küçük bir PR ile işlenir.

## 3. Kod ve süreç

| Kontrol | Sonuç |
| --- | --- |
| G3 PR'ları (#21, #22, #23) | Birleşti; çözülmemiş inceleme başlığı yok |
| Açık PR | g3-14 ve g3-15'in kendi PR'ı dışında yok |
| `main` üzerinde CI | Yeşil (son 5 çalışma) |
| GitHub secret scanning | Uyarı 0 |
| Yeni dosyalar | Modül haritasına uygun (ADR-013) |
| Backend (yerel) | `dotnet build` 0 uyarı; 125 birim ve 7 mimari test geçti |
| Entegrasyon testleri | Sonuç PR'daki CI çalışmasından alınır |
| Ön yüz (yerel) | `lint`, `typecheck`, `format:check`, `build` hatasız |
| API sözleşmesi | Geçerli (6 uyarı) |
| k6 ilk ölçümü | Hedef sağlandı: p95 1,59 ms, hata %0. Yanıtlar önbellekten geldi; ayrıntı [performans.md](../raporlar/performans.md) |

## 4. Belgeler

| Görev | Çıktı | Sonuç |
| --- | --- | --- |
| g3-11 | [Gereksinim raporu](../raporlar/gereksinim-raporu.md), 4, 6 ve 7. bölümler | Repoda |
| g3-12 | Aynı raporda 5.2, sekiz use case senaryosu | Repoda |
| g3-13 | [Sınıf diyagramı](../uml/class-domain.puml) ve PNG | Repoda |

Katalog kısmı karşılaştırıldı: Senaryo 3 (Kumaş incele) ekranlarla, sınıf diyagramındaki katalog sınıfları kodla uyumlu. Tek fark sorun 1'de.

## 5. Bulunan sorunlar

| No | Sorun | Durum |
| --- | --- | --- |
| 1 | FR-2.3 (v0.1) ürün detayında kumaş bilgisi istiyor; ürünün veri modelinde, API'de ve ekranında bu alan yok | v1.0'a bırakıldı (2026-12-17, takım lideri). FR-2.3'e not eklendi; v0.1'de alan eklenmeyecek |
| 2 | `CatalogSeederTests` seed sayılarını sabit bekliyordu | g3-14'te kapatıldı; sayılar seed dosyalarından okunuyor |
| 3 | Kumaş filtrelerinde "ı/I" tutarsız: `type` ve `color` Türkçe kurala göre, `composition` `ILIKE` ile karşılaştırılıyor. Örneğin "YAPAĞI" araması "yapağı" karışımını bulmuyordu | Takım lideri kararıyla bu dalda düzeltildi (ayrı görev açılmadı): `composition` filtresi "ı, I, i, İ" harflerini eşit sayıyor |

Sonraki görevler için notlar:

- Olmayan kayıtta 404 ekranı yaklaşık 1 saniye sonra geliyor; ön yüz 404 yanıtını da bir kez yeniden deniyor (`providers.tsx`, `retry: 1`).
- v1.0'da ürüne kumaş bilgisi eklenecek (FR-2.3): veri modeli, API sözleşmesi, ürün formu ve ürün detayı birlikte değişir.
- g10-01'de önbellekli ve önbelleksiz karşılaştırma (NFR-08) ölçülmeli.

## 6. Açık kalanlar

- [ ] Esra'nın alan ve sabit liste onayı; gerekirse değişiklik PR'ı.
- [x] Sorun 1 için karar: v1.0'a bırakıldı.
- [x] Sorun 3: bu dalda düzeltildi.
- [ ] Melisa ve Zehra'nın katılımı.
- [ ] g3-14 ve g3-15 PR'ının birleşmesi.
- [ ] Plan tablosunda G3 görevleri "Bitti" yapılacak.
- [ ] G4'e geçiş kararı.
