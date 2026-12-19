# G1 kontrolü (g1-10)

- **Tarih:** 2026-12-07
- **Katılımcılar:** Takım lideri (Serra). Melisa ve Zehra'nın ortak incelemeye katılımı bekleniyor.
- **G2'ye geçiş kararı:** **Geçildi (2026-12-08, takım lideri).** G1'in çıktıları `main`'de (PR #7–#10). G2'yi engellemeyen açık maddeler 6. bölümde yazan görevlere taşındı.

## 1. Temiz kurulum

| Kişi | Docker | Backend | Ön yüz | Sonuç |
| --- | --- | --- | --- | --- |
| Serra'nın bilgisayarı (asistan çalıştırdı) | İki servis `healthy` | `dotnet build` 0 uyarı, 8 test geçti, `/health` ve `/scalar/v1` 200 | `npm ci`, `lint`, `typecheck`, `format:check`, `build` temiz; http://localhost:5173 200 | Tamam |
| Melisa | – | – | – | Bekliyor |
| Zehra | – | – | – | Bekliyor |

Deneme `test/g1-10` dalının yeni bir klonunda, ayrı bir Docker proje adıyla (`-p g1-10-temiz`) yapıldı; var olan veritabanı verisine dokunulmadı.

## 2. CI ve dal koruması

| Kontrol | Sonuç |
| --- | --- |
| `main` üzerinde CI | Yeşil |
| `backend` ve `frontend` işleri zorunlu, en az 1 onay ve kod sahibi onayı şart | Ayarlı (`main-koruma` kuralı) |
| Onay olmadan ve CI kırmızıyken birleştirme engeli | Melisa veya Zehra'nın bir PR'ında görülecek |

Takım liderinin PR'larda kuralları atlama izni var. Tek kod sahibi olduğu için kendi PR'ını onaylayamıyor ve PR'lar bu izinle birleştiriliyor. İznin kalıp kalmayacağına karar verilmedi.

## 3. Tutarlılık

| Kontrol | Sonuç |
| --- | --- |
| ER ↔ API sözleşmesi | Düzeltildi (sorun 6) |
| Taslaklar ↔ API sözleşmesi | Düzeltildi (sorun 1–5, 7) |
| ADR-002 ↔ backend projeleri | Uyumlu |
| ADR-013 ↔ klasörler, ER paketleri, OpenAPI tag'leri | Uyumlu. Common, Notifications ve Learning'in tablosu ve ucu bu sürümde yok |
| Portlar ve adlar (5080, 5173, `esra_atolye`) | Uyumlu |
| Esra'nın taslak yorumları | Figma dosyasında yorum görünmüyor; Esra'dan bekleniyor |

## 4. Bulunan sorunlar

Sözleşme kararlarının ayrıntısı: [docs/api/README.md](../api/README.md#gözden-geçirme-kararları).

| No | Sorun | Nasıl kapatıldı |
| --- | --- | --- |
| 1 | 05, 06: kargo ve toplam sepet yanıtında yok | `Cart`'a `shippingFee` ve `total` eklendi |
| 2 | 08a, 17a, 18, 23: liste alanları eksik | Yanıtlara eklendi |
| 3 | 18: özel dikimde "Tümü" listelenemiyor | `status` çok değerli; verilmezse tüm durumlar |
| 4 | 07: "Tekrar dene" tanımsız | `checkout` kuralları yazıldı |
| 5 | 20: teklif süresi ve asistan ayarını yalnızca admin okuyabiliyor | Sunucu hesaplar; asistan kapalıyken 503 |
| 6 | Ret nedeni ve durum notunun ER'de karşılığı yok | Sözleşmeden çıkarıldı |
| 7 | 15: formda `slug` ve şablon alanı yok | `slug` isteğe bağlı; şablon alanı taslağa eklendi |
| 8 | Taslaklarda teklif süresi 14 gün | 3 gün yapıldı (08b, 20); 17b'den geçerlilik alanı kaldırıldı |
| 9 | Üst menüde "Siparişlerim" ile "Giriş yap" birlikte | Girişli ekranlarda "Hesabım"; girişsiz ekranlarda "Siparişlerim" yok |
| 10 | Mimari testlerde iki kural eksik | Infrastructure → Api ve MediatR/AutoMapper yasakları eklendi |
| 11 | Mailpit sürümü sabit değil, portlar ağa açık | `v1.34.1`; portlar yalnızca `127.0.0.1` |
| 12 | `main`'deki CI çalıştırmaları iptal edilebiliyor | İptal yalnızca PR'larda |
| 13 | `PaymentStatus` şeması kullanılmıyor | Silindi |
| 14 | ADR-013 atıfları eksik | Geri eklendi |
| 15 | oxlint kararı ADR değil | [ADR-014](../adr/0014-on-yuz-kod-denetimi.md) yazıldı |
| 16 | README'de backend ve ön yüz adımları yok | Eklendi |
| 17 | `frontend/.gitignore` ve `EsraAtolye.UnitTests.csproj` temizliği | Yapıldı |

## 5. Açık kalanlar

2026-12-08 itibarıyla durumları 6. bölümde. Bu liste ilk kontrol günündeki haliyle duruyor.

- [ ] Melisa ve Zehra temiz kurulumu tamamlasın.
- [ ] Melisa ve Zehra sözleşme değişikliklerini onaylasın; ekip 45 dakikalık ortak incelemeyi yapsın.
- [ ] Esra taslaklara yorum yapsın, yorumlar okunsun.
- [ ] Dal korumasının engellediği Melisa veya Zehra'nın bir PR'ında görülsün; takım liderinin atlama iznine karar verilsin.
- [ ] Ödeme kuralları (sorun 4): iptal edilmiş eski siparişin ödemesi geç başarılı olursa ve son ürünü iki kişi aynı anda öderse ne olacağına karar verilsin.
- [x] G2'ye geçiş kararı yazılsın, ClickUp'ta g1-10 kapatılsın.

## 6. Kapanış (2026-12-08, güncelleme 2026-12-15)

| Madde | Durum | Nerede kapanacak |
| --- | --- | --- |
| Melisa'nın temiz kurulumu | Backend tamam: PR #11'de `dotnet build` uyarısız, 50 test geçti. Ön yüz tamam (takım lideri bildirdi, 2026-12-15) | Kapandı (g2-15) |
| Zehra'nın temiz kurulumu | Ön yüz tamam: PR #15'te `lint`, `typecheck`, `format:check`, `build` hatasız. Backend tamam (takım lideri bildirdi, 2026-12-15) | Kapandı (g2-15) |
| Sözleşme 0.1.2 onayı ve ortak inceleme | PR #10 GitHub'da Melisa ve Zehra onayı olmadan birleşti. g2-05 (PR #15) onay beklenmeden sözleşmeden kod üretti. Onaylar PR #15'te verildi: Melisa yorumda, Zehra PR açıklamasında | Kapandı (PR #15) |
| Esra'nın taslak yorumları | Alındı (takım lideri bildirdi, 2026-12-15) | Kapandı (g2-15) |
| Dal koruması | Çalışıyor: Melisa'nın PR #11'i onay gelene kadar "blocked" kaldı | Kapandı |
| Takım liderinin atlama izni | Kalacak; tek kod sahibi olduğu için kendi PR'ını onaylayamıyor (takım lideri, 2026-12-15) | Kapandı (g2-15) |
| Ödeme kuralları (sorun 4) | Karar G5 Görev Kartları'ndaki ortak kararlarda verildi: stok ödeme başarılı olunca düşer; son ürünü iki kişi aynı anda öderse geç kalanın ödemesi iade edilir, sipariş Cancelled olur (4a); iptal edilmiş siparişe gelen ödeme iade edilir (4b). g5-06'da uygulandı (PR #30), g5-19 testleriyle doğrulandı (4a testi 10 kez arka arkaya geçti) | Kapandı (G5) |
| G2'ye geçiş, ClickUp'ta g1-10 | Geçildi; g1-10 kapatıldı | Kapandı |
| Backend CI (2026-12-10) | `Microsoft.Bcl.Cryptography` 10.0.2 için NU1903 güvenlik uyarısı `main` dahil bütün PR'larda `restore` adımını kırdı. Paket yamalı 10.0.16 sürümüne sabitlendi | Kapandı (PR #16) |
