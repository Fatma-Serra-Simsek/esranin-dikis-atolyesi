# Ekran tasarımları (g4-09, g5-18, g6-21, g7-15)

**Figma:** [Esra Atolye – Wireframes](https://www.figma.com/design/3s1OpZhG8PodpbWuvqUXar/) → `Tasarım sistemi` ve `Tasarımlar` sayfaları

- **19 Aralık 2026 kararı:** Bundan sonra bütün tasarımların kaynağı HTML prototiptir. Figma dosyası dondurulmuştur; yeni ekranlar ve değişen ekranlar Figma'da değil, bu klasördeki HTML prototip dosyalarında yapılır.
- 10a–12 ekranlarının (özel dikim) kaynağı [ozel-dikim-prototip.html](ozel-dikim-prototip.html) dosyasıdır. Dosya indirilip tarayıcıda açılır ve tıklanarak gezilir. PNG'leri bu dosyadan 1x alınır. Prototip dosyaları tasarım kaynağıdır, uygulama kodu olarak kullanılmaz.
- 05, 06b, 07b, 08a, 08b, 14, 17a, 17b, 18 ve 25 ekranlarının kaynağı [g7-prototip.html](g7-prototip.html) dosyasıdır (g6-21; G7'deki değişiklikler g7-15'te işlendi). Dosya ekran listesiyle açılır; `#17b` gibi bir adres ilgili ekranı doğrudan gösterir.
- 13 (sohbet penceresi) ekranının kaynağı [g8-prototip.html](g8-prototip.html) dosyasıdır (g7-15). Pencerede soru yazılabilir; yanıtlar hazır ve sahtedir. Durumların metinleri prototipin ekran listesindeki tasarım notundadır.
- g7-15'in PNG'leri [png-al.mjs](png-al.mjs) betiğiyle alınır (betiğin başında nasıl çalıştırılacağı yazar). Betik listedeki her ekranı README'deki adla `docs/design/`'a yazar. 13 numaralı ekranlar ekran boyutunda, diğerleri sayfanın tamamı alınır.
- 00–04b, 05b, 06a, 06c, 07, 09a, 09b, 15 ve 16 ekranlarının PNG'leri Figma'dan alınmıştır. Bu ekranlardan biri değişirse HTML prototipte yeniden çizilir ve PNG'si prototipten alınır; Figma'daki karşılığı güncellenmez.
- Tasarımı yapılan ekranın tek kaynağı tasarımdır; o ekranın `docs/wireframes/` altındaki taslağı artık güncellenmez.
- Masaüstü çerçeveleri 1440×900 (içerik en fazla 1280 px), mobil çerçeveleri 360×800'dür. Panel ekranları ayrıca 1024×768'de alınır (`-1024` eki). İçeriği daha uzun olan ekranların PNG'si sayfanın tamamını gösterir. 10a–10e mobil PNG'leri sayfanın tamamını gösterdiği için daha uzundur; alttaki düğme çubuğu gerçekte ekranın altına sabittir. Tasarım sistemi sayfası 1440 px genişliğindedir.
- Figma'daki `05b Mini sepet — tasarım / Mobil` çerçevesi burada `05b-Mini-sepet-Mobil.png` adını alır (wireframe'lerdeki adlandırmayla aynı; Türkçe karakterler ve boşluklar sadeleştirilir).
- Görsellerde gerçek kişi ya da müşteri verisi yoktur; ürün görselleri düz renktir.

## Renk paleti: pudra ve adaçayı

Ayrıntılar ve kontrast oranları `00-Tasarim-sistemi.png`'dedir. Metin ve zemin çiftlerinin hepsi WCAG AA'yı (en az 4,5:1) geçer. g5-08 bu değerleri `frontend/src/index.css`'e (oklch) taşır.

| Değişken | Hex | Kullanım |
| --- | --- | --- |
| `--primary` | `#B8456E` | Ana butonlar, fiyat ve bağlantı vurgusu (beyaz yazıyla 5,1:1) |
| `--primary-hover` | `#9A3A5D` | Ana buton üzerine gelindi |
| `--secondary` | `#F6DCE4` | Pudra: vitrin, sepet rozeti, ikincil buton (üzerinde `#3E5646` 6,2:1) |
| `--secondary-hover` | `#EFC7D3` | İkincil buton üzerine gelindi (üzerinde `#3E5646` 5,2:1) |
| `--accent` | `#E4EDE5` | Açık adaçayı: bilgi rozetleri ve şeritleri (üzerinde `#3E5646` 6,6:1) |
| `--secondary-foreground`, `--accent-foreground` | `#3E5646` | Pudra ve adaçayı zeminlerdeki yazı |
| `--success` | `#4A6652` | Adaçayı: başarı, stokta (beyaz yazıyla 6,3:1) |
| `--foreground` | `#22302A` | Ana metin ve alt bilgi zemini |
| `--muted-foreground` | `#57625B` | Soluk metin (zeminde 6,2:1, pudra üzerinde 4,9:1) |
| `--background` | `#FFFDFC` | Sayfa zemini |
| `--card` | `#FFFFFF` | Kart yüzeyi |
| `--muted` | `#F3EFE9` | Yumuşak yüzey |
| `--sidebar` | `#FAF7F5` | Panel yan menü |
| `--border`, `--input` | `#EADFE2` | Kenarlık ve giriş alanları |
| `--warning` | `#9A5B04` | Uyarı (beyaz yazıyla 5,4:1) |
| `--destructive` | `#B42318` | Hata ve tehlike (beyaz yazıyla 6,5:1) |
| `--destructive-hover` | `#911B12` | Tehlike butonu üzerine gelindi |

- v0.1'de koyu tema tasarlanmadı; bu tabloda yalnızca açık temanın değerleri vardır (`index.css`'teki `.dark` bloğu için değer yok).
- `--primary-hover`, `--secondary-hover`, `--destructive-hover` ve `--warning` şu an `index.css`'te tanımlı değildir.

## Ekran listesi

| No | Ekran | Mobil | Masaüstü |
| --- | --- | --- | --- |
| 00 | Tasarım sistemi | – | Var |
| 01 | Ana sayfa | Var | Var |
| 02 | Ürün listesi | Var | Var |
| 03 | Ürün detayı | Var | Var |
| 04a | Kumaş listesi | Var | Var |
| 04b | Kumaş detayı | Var | Var |
| 05 | Sepet (özel dikim satırıyla) | Var | Var |
| 05b | Mini sepet | Var | Var |
| 06a | Ödeme: adres | Var | Var |
| 06b | Ödeme: özet, gönderim seçeneği ve sözleşme onayı | Var | Var |
| 06c | Ödeme: ödeme formu | Var | Var |
| 07 | Sipariş sonucu, başarılı | Var | Var |
| 07b | Sipariş sonucu, başarısız (dört sonuç tek ekranda) | Var | Var |
| 08a | Siparişlerim (ayrıca Özel Dikim sekmesi) | Var | Var |
| 08b | Sipariş detayı, hazır ürün (ayrıca iptal hali) | Var | Var |
| 08b | Özel sipariş detayı: teklif, onaylandı, hazırlanıyor, teklifin süresi doldu | Var | Var |
| 09a | Giriş | Var | Var |
| 09b | Kayıt | Var | Var |
| 10a | Özel dikim: model | Var | Var |
| 10b | Özel dikim: özelleştir | Var | Var |
| 10c | Özel dikim: kumaş | Var | Var |
| 10d | Özel dikim: ölçü (ayrıca hata hali) | Var | Var |
| 10e | Özel dikim: özet ve teklif isteme | Var | Var |
| 11 | 3D ölçü kesiti penceresi (ölçü adımından) | Var | Var |
| 11b | Ölçü rehberi (üst menüden) | Var | Var |
| 12 | Teklif talebi alındı | Var | Var |
| 13 | Sohbet penceresi: düğme, ilk açılış, konuşma, yazıyor, yanıt akıyor, yedek mesaj, gönderilemedi, mesaj sınırı, uzun mesaj, asistan kapalı | Var | Var |
| 14 | Esra paneli özeti (mobilde açılır menü) | Var | Var, 1024 |
| 15 | Ürün yönetimi | – | Var |
| 16 | Kumaş yönetimi | – | Var |
| 17a | Teklif talepleri: bekleyenler, verilen teklifler | – | Var, 1024 |
| 17b | Talep detayı ve fiyat formu; teklifi yenileme; ödenmiş özel siparişin salt okunur ayrıntısı | – | Var, 1024 |
| 18 | Siparişler: hazır ürün, özel dikim, takip no diyaloğu, iptal onayı, sipariş ayrıntısı (yan panel) | – | Var, 1024 |
| 25 | Kargo ayarları (taslağı yoktur) | – | Var, 1024 |

## Özel dikim ekranlarında alınan kararlar (g5-18)

Taslaklardan (`docs/wireframes/` 10a–12) ayrılan ya da taslakta belirsiz kalan noktalar:

| Konu | Karar |
| --- | --- |
| Kıyafet çizimi | Teknik çizim tarzı, terzi mankeni üzerinde. 10b, 10c, 10e ve 12'de ön görünüş büyük, arka görünüş küçüktür |
| 2D görselin yeri | Masaüstünde solda, genişliğin %56'sı. Mobilde adım göstergesinin altında 256 px; 10b ve 10c'de kaydırınca üstte sabit kalır |
| Fermuar | Gizli fermuardır; yalnızca arka görünüşte ince dikiş çizgisi ve çekme ucuyla görünür |
| Kumaş | Seçilen kumaş 10c, 10e ve 12'de elbisenin üzerinde gösterilir. Metre fiyatı bilgi içindir; tahmini dikim fiyatı gösterilmez (BR-01) |
| Boy ölçüsü | "Elbise boyu" yerine "Boy": omuzdan ayak bileğine. Elbisenin uzunluğu 10b'deki mini, midi, maxi seçiminden gelir |
| Ölçü sınırları | Göğüs 76–134, bel 58–118, kalça 82–144 cm (beden tablosunun uçlarına 10 cm pay). Omuz 30–55 ve boy 110–165 cm tahmindir; Esra'nın onayı gerekir. Gereksinim raporundaki BR-09 gereği sınırlar modele göre tanımlanır (19 Aralık kararı); bu değerler başlangıç değeridir ve model bazlı tablo G6 Görev Kartları'nın ortak kararlarındadır |
| Oran kuralı | Bel, göğüsten 20 cm'den fazla büyükse hata verilir (BR-09). Eşik öneridir |
| "Nasıl ölçülür?" | Her ölçüde tek cümlelik açıklama ve "Nasıl ölçülür?" bağlantısı vardır; bağlantı 3D rehberi o ölçüyle açar (26 Aralık kararı, us-201; önceden yalnızca göğüs çevresindeydi) |
| Ölçü rehberi | Üst menüden de açılır, giriş gerektirmez. Menüden açılınca yalnızca anlatır; 9 ölçüden biri "Başka bir ölçü seçin" listesinden seçilir ve pencere yeniden açılınca son seçim korunur. Ölçü adımında açılınca değeri forma aktarır |
| Rehberdeki manken | Her ölçü, mezuranın göründüğü açıyla açılır. Takılabilir kol yalnızca kol boyunda görünür; etek, gömlek boyu ve boyda manken uzaklaşır |

Etek ve gömlek yalnızca 10a'da çizilidir; seçenek ekranları elbise üzerinden tasarlandı. Son SVG çizimleri g6-09'da, gerçek 3D manken G6'da yapılır; buradaki çizimler yer tutucudur. Prototipte `#rehber-<ölçü>` adresi rehberi o ölçüyle açar: `gogus`, `bel`, `kalca`, `omuz`, `kol`, `boyun`, `etekboyu`, `boy`, `gomlekboyu`. Rehberdeki adım metinleri taslaktır; Esra kontrol eder.

## G7 ekranlarında alınan kararlar (g6-21)

| Konu | Karar |
| --- | --- |
| Fiyat yazımı | Bütün yeni ve değişen ekranlarda "2.150,00 TL" biçimindedir. Ücretsiz kargo rozetinde sınır tutarı yazmaz: "Ücretsiz kargo uygulandı" |
| Teslimat adresi | Teklif talebinde (10e) sorulmaz, ödemede (06a) seçilir (20 Aralık kararı). 17b'de adres yerine "Adresi müşteri ödemede seçer." yazar |
| Teklif kartı (08b) | "Teklifi Onayla" ve "Reddet". Onaydan sonra kartta yalnızca "Sepete Ekle" kalır; "Öde" düğmesi yoktur. Fiyatın altında "Kargo hariç" yazar |
| Müşterinin gördüğü aşamalar | Talep Alındı, Teklif Verildi, Ödeme Alındı, Hazırlanıyor, Kargoda, Tamamlandı. Kesimde ve Dikimde müşteride tek "Hazırlanıyor" aşamasıdır; mobilde yalnızca bulunulan aşamanın adı yazar |
| Gönderim seçeneği (06b) | Yalnızca sepette hem hazır ürün hem özel dikim varken görünür. Tutarlar sepet yanıtındaki `shippingOptions`'tan gelir |
| Özel dikim satırı (05) | Adet değiştirilemez; "Tasarımı gör" bağlantısı 08b'yi açar |
| Başarısız ödeme (07b) | Dört sonuç aynı ekranı kullanır; mesajlar ve düğmeler ekranın altındaki tasarım notundadır. Not uygulamaya girmez |
| Panel özeti (14) | Dört kart `WorkshopSummary` alanlarıdır. Sözleşmede karşılığı olmayan "Son Hareketler" yerine teklif bekleyenler ve hazırlanacaklar listeleri kondu |
| Yanıt hedefi (17a) | Talep zamanından 24 saat sayılır (BR-02); süresi azalan talep uyarı rengiyle gösterilir |
| "Özel dikim bekleniyor" (18) | "Hepsi birlikte gelsin" seçilen siparişte özel dikim kargoya hazır olana kadar "Kargoya ver" kapalıdır |
| İptal (18) | Hazır ürün siparişinde kargodan önce, özel dikimde yalnızca Ödendi durumunda görünür. Onay diyaloğunda tutar ve işlemin geri alınamayacağı yazar |

G7'de kodlanmadan önce netleşmesi gerekenler (ilk üçü G7'de karara bağlandı, aşağıdaki g7-15 bölümüne bakın):

- **"Özel dikim bekleniyor":** `OrderStatus` değerlerinde yoktur ve `WorkshopOrderSummary` bağlı özel siparişi taşımaz. Ekran için sözleşmeye alan eklenmelidir.
- **Kargo ayarları (25):** Sözleşmedeki ayar uçları (`/api/admin/settings`) yalnızca Admin rolüne açıktır; Esra'nın kullanabilmesi için uç ya da yetki kararı gerekir.
- **İptal:** Özel dikimi kesime alınmış karışık bir siparişin hazır ürün kısmının iptal edilip edilemeyeceği yazılı değildir; tasarımda iptal gösterilmez.
- **"Tümü" sekmesi (08a):** İki sipariş türü iki ayrı sayfalı uçtan gelir; birleşik sıralama ve sayfalama yöntemi seçilmelidir.

## G7'de değişen ekranlar (g7-15)

G7 görev kartlarının ortak kararlarına ve G7'de yazılan ekranlara göre `g7-prototip.html`'de değişenler:

| Ekran | Değişiklik |
| --- | --- |
| 05, 06b | Özel dikim satırının adı "Özel dikim: Elbise (OZ-2026-000045)". Sepetteki "Özel dikim" rozeti kalktı; ad türü söylüyor |
| 08b | Yeni hal: teklifin süresi doldu. Fiyat soluk, "Teklifin süresi doldu; Esra'dan yeni teklif isteyebilirsiniz." yazar, düğme yoktur |
| 14 | Teklif bekleyenler listesinde kalan süre yerine bekleme süresi; 24 saati geçen talepte "24 saati geçti" |
| 17a | "Bekleyenler" ve "Verilen teklifler" sekmeleri. Bekleyenlerde "Bekleme süresi" sütunu; 24 saati geçen talep uyarı rengiyle vurgulanır ve "24 saati geçti" etiketi taşır (BR-02). Verilen tekliflerde fiyat sütunu, en yeni teklif üstte. İşlem düğmesi "İncele" |
| 17b | Fiyat notu "Kargo hariç; kargo sepette hesaplanır." Yeni hal: teklifi yenileme (mevcut teklif, verildiği zaman ve geçerlilik sonu üstte; düğme "Teklifi Yenile"). Yeni hal: ödenmiş özel sipariş; form yerine son teklif, kargo takip no ve durum geçmişi salt okunurdur, geri bağlantısı Siparişler'e gider. Teslimat adresi ödemeden önce "Ödemede seçilecek" yazar |
| 18 | Sipariş numarasına basınca sağdan sipariş ayrıntısı açılır: kalemler, gönderim seçeneği, takip no, teslimat adresi, müşteri (getWorkshopOrder). Özel dikim satırları ayrıntı sayfasına (17b) gider. İptal onayı metni: "… iptal edilecek ve müşteriye … iade edilecek. Emin misiniz? Bu işlem geri alınamaz." |

G6 kontrolünde bulunan tasarım sorunları (10c'nin 360 px'te taşması, 10b–10c'deki saydam görsel alanı, ölçü mankenindeki üst üste binen yazılar, 10e'deki teslimat adresi) #43 ve #46'da düzeltilmişti; g7-15'te bu ekranlarda değişiklik yapılmadı.

G6'dan kalan, G7'de karara bağlanan konular:

- **"Özel dikim bekleniyor":** sözleşmeye `waitingForCustomOrder` alanı eklendi (g7-03).
- **Kargo ayarları (25):** ayarlar Ordering modülünde durur; Esra (Workshop) ve Admin değiştirir (G7 ortak kararları).
- **İptal:** hazır ürün kısmı Ödendi ya da Hazırlanıyor durumunda, özel dikim yalnızca Ödendi durumunda iptal edilir; iade kalem bazındadır (17 Aralık kararı).

## Sohbet penceresinde alınan kararlar (g7-15)

| Konu | Karar |
| --- | --- |
| Kapalı hali | Sağ altta, gül rengi "Sohbet" düğmesi (56 px yüksek; masaüstünde kenardan 24, mobilde 16 px). Pencere açıkken düğme gizlenir; "Kapat" ya da Esc pencereyi kapatır, odak düğmeye döner |
| Boyut | Masaüstünde 400×640 px pencere, sağ alttan 24 px; ekran kısaysa yüksekliği ekrana sığar. 640 px'ten dar ekranlarda tam ekran; arkadaki sayfa kaymaz |
| Başlık | "Atölye asistanı", yanında adaçayı renginde "Demo" etiketi, altında "Sık sorulan sorulara göre yanıt verir" |
| Demo notu | İlk açılışta karşılama mesajının üstünde: "Bu asistan demo sürümüdür. Yanıtlar sık sorulan sorulara dayanır; fiyat ve teslim tarihi vermez." (FR-9.3, BR-10). Metin Esra'nın onayına sunulur |
| Örnek sorular | İlk açılışta üç örnek soru düğmesi; ilk mesajla kalkar. Sorular bilgi tabanındaki konulardan seçildi (kumaş bakımı, özel dikim süreci, ölçü alma) |
| Balonlar | Asistan solda beyaz balon, kullanıcı sağda gül rengi balon (beyaz yazı 5,1:1). Ekran okuyucuya "Siz:" ve "Asistan:" okunur |
| Yazıyor ve akış | İlk parça gelene kadar üç nokta ("Asistan yazıyor"); parçalar aynı balona eklenir, sonunda imleç kaybolur. Yanıt bitene kadar Gönder pasiftir; hareket azaltma tercihinde animasyon durur |
| Yedek mesaj | Asistan servisi yanıt vermezse (g8-04: 10 sn zaman aşımı ya da servis kapalı) gelen metin kesik kenarlı balonda, "Otomatik mesaj" etiketiyle gösterilir: "Şu an sorunuza yanıt veremiyorum. Lütfen birkaç dakika sonra tekrar deneyin." |
| Gönderilemedi | Ağ hatası ya da 500'de kullanıcının balonu soluklaşır, altında "Gönderilemedi." ve "Tekrar dene" yazar |
| Mesaj sınırı (429) | Giriş alanının üstünde uyarı: "Çok sık mesaj gönderdiniz. Bir dakika sonra tekrar deneyin; mesajınız silinmedi." Mesaj kutuda kalır, Gönder bir dakika pasiftir |
| Uzun mesaj (400) | 800 karakterden sonra sayaç görünür; 1000 aşılınca kutu kırmızı olur, "Mesaj en fazla 1000 karakter olabilir." yazar ve istek gönderilmez |
| Asistan kapalı (503) | Gönderilen mesajdan sonra giriş alanının yerine "Asistan şu an kapalı." ve "Sorularınızı daha sonra sorabilirsiniz. Sitenin geri kalanı çalışmaya devam ediyor." yazar |
| Giriş alanı | "Mesajınızı yazın"; Enter gönderir, Shift+Enter yeni satır açar; alan en fazla 120 px'e kadar uzar |

G8'de kodlanmadan önce netleşmesi gerekenler:

- **Yedek mesajın ayırt edilmesi:** `chatWithAssistant` yanıtında yedek mesajı normal yanıttan ayıran bir alan ya da olay yok. Pencerenin "Otomatik mesaj" etiketini gösterebilmesi için sözleşmeye bir işaret gerekir (örneğin `event: fallback`). Karar g8-04'te verilir; eklenmezse yedek mesaj normal asistan balonunda gösterilir.
- **429'dan sonraki bekleme:** sözleşme yalnızca "bir dakika sonra" diyor; `Retry-After` başlığı gönderilirse Gönder'in ne zaman açılacağı ondan okunur.
- **Konuşmanın saklanması:** tasarımda konuşma sayfa değişince korunur, sayfa yenilenince silinir (sözleşmede geçmiş en fazla 20 mesaj). g8-05 bunu sessionStorage ile ya da yalnızca bellekte tutabilir.

