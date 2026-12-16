# G2 kontrolü (g2-15)

- **Tarih:** 2026-12-15
- **Katılımcılar:** Serra (takım lideri), Melisa, Zehra. Melisa ve Zehra'nın onayını takım lideri bildirdi.
- **G3'e geçiş kararı:** **Geçildi (2026-12-15, takım lideri).** G3'ü engellemeyen açık maddeler 5. ve 6. bölümde.

## 1. Manuel kabul

Ön yüz gerçek API'ye bağlı (`VITE_USE_MOCKS=false`), yerel PostgreSQL. Müşteri adımlarını asistan, sahte bir hesapla denedi.

| Rol | Adım | Sonuç |
| --- | --- | --- |
| Müşteri | Boş form ve uyuşmayan şifre | Alan altında Türkçe hata |
| Müşteri | Kayıt | 201, oturum açıldı |
| Müşteri | Aynı e-postayla yeniden kayıt | "Bu e-posta adresi zaten kayıtlı." |
| Müşteri | Yanlış ve doğru şifreyle giriş | Yanlışta hata mesajı; doğruda geldiği sayfaya (`/siparislerim`) döndü |
| Müşteri | Sayfa yenileme | Oturum korundu. Sunucuya ulaşılamayınca da korunuyor (sorun 1 düzeltildi) |
| Müşteri | `/panel` ve `/admin` | İkisinde de 403 ekranı |
| Müşteri | Çıkış | Token silindi; `/siparislerim` girişe yönlendirdi |
| Esra | `/panel` açılır, `/admin` 403 | Doğrulandı (girişi takım lideri yaptı) |
| Admin | `/panel` ve `/admin` açılır | Doğrulandı (girişi takım lideri yaptı) |

| Ekran | 360 px | Masaüstü |
| --- | --- | --- |
| Menü, giriş, kayıt, 403 | Taşma yok | Düzgün |
| Esra paneli | Taşma yok | Düzgün |
| Admin paneli | Taşma yok | Düzgün |

`/api/workshop/*` ve `/api/admin/*` uçları henüz yok. 403 elle yalnızca ön yüzde denendi; backend politikalarını g2-14'ün üç rol testleri kapsıyor.

## 2. Kod ve süreç

| Kontrol | Sonuç |
| --- | --- |
| G2 PR'ları (#11, #12, #15, #16, #17, #19) | Hepsi birleşti; açık PR ve çözülmemiş inceleme başlığı yok |
| `main` üzerinde CI | Yeşil (son 6 çalışma) |
| GitHub secret scanning | Açık, uyarı 0; push koruması açık |
| `appsettings*.json` ve `.env.example` | Gerçek değer yok; `.env` dosyaları git geçmişinde yok |
| Backend ve ön yüz klasörleri | Modül haritasına uygun (ADR-013) |
| Backend (yerel) | `dotnet build` 0 uyarı; 100 test geçti (51 birim, 7 mimari, 42 entegrasyon) |
| Ön yüz (yerel) | `lint`, `typecheck`, `format:check`, `build` hatasız |
| API sözleşmesi | Geçerli (6 uyarı) |

## 3. Belgeler

| Görev | Çıktı | Sonuç |
| --- | --- | --- |
| g2-09 | [Gereksinim raporu](../raporlar/gereksinim-raporu.md), 1–3. bölümler | Repoda |
| g2-10 | [Use case](../uml/use-case.puml) ve üç PNG | Repoda |
| g2-11 | [C4 bağlam](../uml/c4-context.puml) ve PNG | Repoda |
| g2-12 | [Paket diyagramı](../uml/package.puml) ve PNG | Repoda |
| g2-13 | [ADR-004](../adr/0004-frontend-yaklasimi.md), [ADR-005](../adr/0005-veritabani.md), [ADR-009](../adr/0009-kimlik-dogrulama.md) | Repoda; README listesi güncel |

Aktörler, dış sistemler, roller ve politikalar rapor, diyagramlar, ADR-009 ve kod arasında aynı.

## 4. Tema ve taslaklar

- **Tema paleti (g2-06):** Takım lideri onaylandığını bildirdi. Renk değişikliği daha sonra ele alınacak.
- **Taslak 09 (Giriş ve kayıt):** Figma'da 09a Giriş (`/giris`) ve 09b Kayıt (`/kayit`) olarak ayrıldı; kayda "Şifre tekrarı" eklendi, isteğe bağlı telefon alanı duruyor. Dört PNG yeniden dışa aktarıldı.

## 5. Bulunan sorunlar

| No | Sorun | Nasıl kapatıldı |
| --- | --- | --- |
| 1 | Sayfa yenilenirken `/api/auth/me` ağ hatası verirse ya da yarıda kesilirse ön yüz geçerli oturumu bildirim göstermeden siliyor (`SessionProvider.tsx`). API durdurulup sayfa yenilenerek doğrulandı | Takım lideri kararıyla bu dalda düzeltildi (ayrı "Hata" görevi açılmadı). Oturum yalnızca 401'de siliniyor; diğer hatalarda bildirim ve korumalı sayfalarda "Tekrar dene" ekranı çıkıyor |
| 2 | Backend hata yanıtında `code` alanı var ve ön yüz kullanıyor; sözleşmedeki `ProblemDetails`'te yok | Açık; sözleşme değişikliği süreciyle ayrı görev |
| 3 | ADR-004 ve ADR-009'da g2-05 ve g2-07 işleri "uygulanıyor" yazıyordu | Güncellendi |
| 4 | G1'den g2-15'e bırakılan maddeler | [g1-kontrol.md](g1-kontrol.md#6-kapanış-2026-12-08-güncelleme-2026-12-15) güncellendi |

Sonraki görevler için notlar:

- `AuthEndpointTests` yerelde Development ortamında açılıyor ve user-secrets'taki seed hesaplarını `esra_atolye_test` veritabanına yazıyor. Seed testi dışındakiler `Testing` ortamına alınabilir.
- JS paketi 664 KB (Vite uyarı sınırı 500 KB); `/panel` ve `/admin` tembel yüklenebilir.
- 403 ekranı `/panel` ve `/admin` adreslerinde mağaza menüsü olmadan açılıyor.

## 6. Açık kalanlar

- [x] Esra ve admin hesabıyla manuel senaryo.
- [x] Taslak 09'un Figma'da ayrılması ve PNG'leri.
- [x] Takım liderinin PR kurallarını atlama izni: kalacak (takım lideri, 2026-12-15).
- [ ] Plan tablosunda G2 görevleri "Bitti" yapılacak.
- [x] G3'e geçiş kararı.
