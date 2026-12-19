# Ekran taslakları (g1-08)

**Figma:** [Esra Atolye – Wireframes](https://www.figma.com/design/3s1OpZhG8PodpbWuvqUXar/)

- Tasarımı yapılmış ekranların (01–12, 14–16) güncel hali [docs/design/](../design/README.md) klasöründedir; o ekranların buradaki taslakları artık güncellenmez (g4-09, g5-18).
- Bu klasördeki PNG'ler Figma'dan dışa aktarılmıştır. 19 Aralık 2026'dan itibaren tasarımların kaynağı HTML prototiptir ([docs/design/](../design/README.md)); taslağı olmayan yeni ekranlar doğrudan prototipte tasarlanır.
- Taslaklarda gerçek kişi, telefon ya da adres bilgisi kullanılmaz; tüm içerik örnektir.
- Müşteri ekranları mobil (360×800) ve masaüstü (1440×900) çizilir. Esra ve admin panelleri yalnızca masaüstüdür; mobil menü için tek örnek 14 numaradadır. Hata, boş ve yükleniyor durumları için tek örnek 24 numaradadır.
- Figma'daki `05-Sepet / Mobil` çerçevesi burada `05-Sepet-Mobil.png` adını alır (`/` dosya adında kullanılamaz; Türkçe karakterler ve boşluklar sadeleştirilir).

## Ekran listesi

| No | Ekran | Mobil | Masaüstü |
| --- | --- | --- | --- |
| 01 | Ana sayfa | Var | Var |
| 02 | Ürün listesi | Var | Var |
| 03 | Ürün detayı | Var | Var |
| 04a | Kumaş listesi | Var | Var |
| 04b | Kumaş detayı | Var | Var |
| 05 | Sepet (masaüstünde mini sepetle) | Var | Var |
| 06a | Ödeme: adres | Var | Var |
| 06b | Ödeme: özet ve sözleşme onayı | Var | Var |
| 06c | Ödeme: ödeme formu | Var | Var |
| 07 | Sipariş sonucu (başarılı / başarısız) | Var | Var |
| 08a | Siparişlerim | Var | Var |
| 08b | Sipariş detayı ve teklif kartı | Var | Var |
| 09a | Giriş (`/giris`) | Var | Var |
| 09b | Kayıt (`/kayit`) | Var | Var |
| 10a | Özel dikim: model | Var | Var |
| 10b | Özel dikim: özelleştir | Var | Var |
| 10c | Özel dikim: kumaş | Var | Var |
| 10d | Özel dikim: ölçü | Var | Var |
| 10e | Özel dikim: özet, adres ve teklif isteme | Var | Var |
| 11 | 3D ölçü kesiti penceresi | Var | Var |
| 12 | Teklif talebi alındı | Var | Var |
| 13 | Sohbet penceresi | Var | Var |
| 14 | Esra paneli özeti (mobilde açılır menü) | Var | Var |
| 15 | Ürün yönetimi | – | Var |
| 16 | Kumaş yönetimi | – | Var |
| 17a | Teklif talepleri | – | Var |
| 17b | Talep detayı ve fiyat formu | – | Var |
| 18 | Siparişler | – | Var |
| 19 | Kullanıcılar | – | Var |
| 20 | Site ayarları | – | Var |
| 21 | Kategoriler | – | Var |
| 22 | Asistan SSS yönetimi | – | Var |
| 23 | İşlem kaydı ve sistem durumu | – | Var |
| 24 | 403, 404, hata, boş ve yükleniyor örnekleri | – | Var |

## Akışlar

- **A. Ürün satın alma:** 01 → 02 → 03 → 05 → 09a (giriş gerekiyorsa; hesabı yoksa 09b) → 06a → 06b → 06c → 07 → 08a. Müşteri ürünü bulur, sepete ekler, adresini seçip öder ve siparişini izler.
- **B. Özel dikim, teklif, onay ve ödeme:** 10a → 10b → 10c → 10d (gerekirse 11) → 10e → 12 → 17b → 08b → 06c → 07. Müşteri tasarımını gönderir, Esra fiyat verir, müşteri teklifi onaylayıp öder.
- **C. Esra'nın teklif verip siparişi ilerletmesi:** 14 → 17a → 17b → 08b → 18. Esra talebe fiyat verir; müşteri onaylayıp ödeyince siparişi kesim, dikim, kargo ve tamamlandı adımlarıyla ilerletir.
