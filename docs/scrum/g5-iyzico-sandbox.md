# g5-14 — Gerçek API ve iyzico sandbox deneme notu

Tarih: 18 Aralık 2026
Ortam: yerel geliştirici makinesi (Windows). Backend `http://localhost:5080`, ön yüz `http://localhost:5173` (`VITE_USE_MOCKS=false`), PostgreSQL ve Mailpit Docker Compose ile.
Not: Bu dosyada hiçbir anahtar, token, şifre ya da gerçek müşteri verisi yoktur. iyzico sandbox anahtarları yalnızca `dotnet user-secrets` ile geliştirici makinesinde tutulmuştur.

## A — Fake sağlayıcı (`Payments:Provider=Fake`)

| # | Senaryo | Sonuç |
| --- | --- | --- |
| A1 | Misafir sepeti ve girişte birleştirme | Geçti. Misafir ekleme sonrası yanıtta `X-Guest-Token` dönüyor ve CORS'ta açık (`Access-Control-Expose-Headers: X-Guest-Token`). Sayfa yenilenince sepet duruyor. Kayıt/giriş sonrası misafir sepeti hesaba birleşiyor; sonraki girişte tekrar birleşmiyor (token birleşmeden sonra silinmiş). |
| A2 | Adres, ödeme formu, başarılı ödeme | Geçti. Adres ekleme, özet, sözleşme onayı ve Fake ödeme formu çalışıyor. "Başarılı öde" → `/odeme/sonuc?status=success`, "Siparişiniz alındı", sipariş no + toplam, sepet 0. Ara toplam ≥ 1.500 TL'de kargo "Ücretsiz". |
| A3 | Siparişlerim ve detay | Geçti. Liste ve detay görünüyor; kalemler, ara toplam, kargo, toplam, teslimat adresi; takip no yokken "Kargoya verildiğinde burada görünecek". |
| A4 | Stok aşımı | Denenmedi (kurulması zor; isteğe bağlıydı). 409 akışı A ve B dışı denemelerde ayrıca doğrulanmıştı. |
| — | E-posta | Geçti. Her başarılı siparişte Mailpit'e iki e-posta düşüyor: atölyeye "Yeni sipariş: ES-…" ve müşteriye "Siparişiniz alındı: ES-…". |

## B — iyzico sandbox (`Payments:Provider=Iyzico`)

Kartlar iyzico sandbox test kartlarıdır; numaralar iyzico dokümanında herkese açıktır.

| # | Senaryo | Sonuç |
| --- | --- | --- |
| B1 | Başarısız kart (`4111 1111 1111 1129`) | Geçti. 3DS'siz denemede iyzico kendi formunda "Kart limiti yetersiz…" diyor (callback'e gitmiyor). 3DS işaretli denemede callback başarısız dönüyor ve `/odeme/sonuc?status=failed&reason=payment-failed` sayfamıza yönleniyor: "Ödeme Tamamlanamadı", "Tekrar dene" + "Sepete dön". "Tekrar dene" → `/odeme/ozet`. |
| B2 | Başarılı kart (`5451 0300 0000 0000`), 3DS kodu | Geçti. 3D Secure ekranı geldi, kod girildi, callback başarılı → `/odeme/sonuc?status=success`, sipariş no + toplam, sepet 0, Mailpit'te iki e-posta. |
| B3 | Aynı sekmede ikinci iyzico formu | Düzeltmeden sonra geçti (aşağıdaki "Bulunan uyumsuzluk"). Kart adımından özete dönüp yeniden "Ödemeye geç" denince iyzico formu ikinci kez de açılıyor. |
| B4 | Ağ ve CORS kontrolü | Geçti. Beklenen 4xx (başarısız kart) dışında hata yok; CORS hatası yok. Geri dönüş adresi `http://localhost:5173/odeme/sonuc…` (Frontend:BaseUrl). Not: iptal edilen (cancelled) `addresses` istekleri React geliştirme modunun çift çağrısından; ardından gelen preflight 204 + 200 başarılı. `envelope/?sentry_key` istekleri iyzico formunun kendi telemetrisi. |

## Bulunan uyumsuzluk ve düzeltme

iyzico formu, yüklenen betikle `window.iyziInit` global değişkenini bırakıyor. Kullanıcı kart adımından geri dönüp aynı sekmede yeniden "Ödemeye geç" dediğinde ikinci form açılmıyordu. `IyzicoCheckoutForm` kapanırken bu değişkeni temizlemek gerekiyor.

- İlk deneme `delete window.iyziInit` idi; iyzico bu değişkeni silinemez (non-configurable) tanımladığı için sandbox denemesinde `TypeError: Cannot delete property 'iyziInit' of #<Window>` fırlattı.
- Düzeltme: silmek yerine `undefined` atanıyor. İkinci form hatasız açılıyor.

Ayrıca PR #31 incelemesinde belirtilen `CartSessionSync` düzeltmesi de bu dalda: misafir token'ı yalnızca birleştirme başarılı olunca siliniyor.

## Özet

Fake sağlayıcıyla misafir sepetinden Siparişlerim'e kadar satın alma ve iki e-posta tamam. iyzico sandbox'ta başarılı, başarısız ve 3D Secure senaryoları tamam. Beklenen 4xx dışında hata ve CORS hatası yok. Sahte API dosyaları silinmedi; davranış gerçek API ile uyumlu bulundu.
