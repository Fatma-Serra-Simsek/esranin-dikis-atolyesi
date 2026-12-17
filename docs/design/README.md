# Ekran tasarımları (g4-09)

**Figma:** [Esra Atolye – Wireframes](https://www.figma.com/design/3s1OpZhG8PodpbWuvqUXar/) → `Tasarım sistemi` ve `Tasarımlar` sayfaları

- Kaynak Figma'dır. Düzenleme yalnızca Figma'da yapılır; bu klasördeki PNG'ler Figma'dan 1x dışa aktarılır.
- Tasarımı yapılan ekranın tek kaynağı tasarımdır; o ekranın `docs/wireframes/` altındaki taslağı artık güncellenmez.
- Masaüstü çerçeveleri 1440×900 (içerik en fazla 1280 px), mobil çerçeveleri 360×800'dür. Tasarım sistemi sayfası 1440 px genişliğindedir.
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
| 05 | Sepet | Var | Var |
| 05b | Mini sepet | Var | Var |
| 06a | Ödeme: adres | Var | Var |
| 06b | Ödeme: özet ve sözleşme onayı | Var | Var |
| 06c | Ödeme: ödeme formu | Var | Var |
| 07 | Sipariş sonucu, başarılı | Var | Var |
| 07b | Sipariş sonucu, başarısız | Var | Var |
| 08a | Siparişlerim | Var | Var |
| 08b | Sipariş detayı ve teklif kartı | Var | Var |
| 09a | Giriş | Var | Var |
| 09b | Kayıt | Var | Var |
| 14 | Esra paneli özeti (mobilde açılır menü) | Var | Var |
| 15 | Ürün yönetimi | – | Var |
| 16 | Kumaş yönetimi | – | Var |
