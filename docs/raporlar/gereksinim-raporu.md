# Esra'nın Dikiş Atölyesi — Gereksinim Raporu

| | |
| --- | --- |
| **Proje** | Esra'nın Dikiş Atölyesi |
| **Ders** | Yazılım Tasarım Mimarisi |
| **Ekip** | Serra (takım lideri), Melisa, Zehra |
| **Tarih** | 2026-12-12 |
| **Sürüm** | 0.1 (taslak) |

Bu rapor, "Kapsam İskeleti ve Gereksinim Taslağı" (2026-12-03) belgesinden türetilmiştir ve 6 aylık ürünün (v1.0) tamamını anlatır. 10 günlük prototipte (v0.1) çalışan kısımlar "v0.1'de uygulandı" etiketiyle işaretlenir. Rapor, gruplar ilerledikçe bölüm bölüm doldurulur; henüz yazılmamış bölümlerde hangi görevde dolacağı belirtilmiştir.

## İçindekiler

1. [Giriş](#1-giriş)
2. [Problem tanımı](#2-problem-tanımı)
3. [Paydaşlar ve aktörler](#3-paydaşlar-ve-aktörler)
4. [Fonksiyonel gereksinimler](#4-fonksiyonel-gereksinimler)
5. [Use case diyagramı ve senaryolar](#5-use-case-diyagramı-ve-senaryolar)
6. [Fonksiyonel olmayan gereksinimler](#6-fonksiyonel-olmayan-gereksinimler)
7. [İş kuralları, kısıtlar, varsayımlar](#7-iş-kuralları-kısıtlar-varsayımlar)
8. [Sürüm planı ve izlenebilirlik matrisi](#8-sürüm-planı-ve-izlenebilirlik-matrisi)

## 1. Giriş

### 1.1 Amaç

Esra'nın Dikiş Atölyesi; hazır ürün satışını, kişiye özel dikim siparişini, dikiş eğitimini ve yapay zekâ destekli müşteri yardımını tek bir web platformunda birleştirir. Bu raporun amacı, platformun neyi, kimin için ve hangi ölçütlerle yapacağını tanımlamak; tasarım, geliştirme ve test çalışmalarına ortak bir başlangıç noktası sağlamaktır.

Platformun amaçları şunlardır:

- Atölyenin sipariş, teklif ve iletişim sürecini WhatsApp ve telefondan dijital bir akışa taşımak.
- Müşterinin özel dikim siparişini model, kumaş, özelleştirme ve ölçüyle kendi başına oluşturabilmesini sağlamak.
- Ölçü hatalarını, adım adım görsel ölçü rehberiyle azaltmak.
- Dikiş eğitimini atölye dışına taşımak: animasyonlu dersler ve seviyeli simülasyonlar.
- Müşteri sorularının önemli bir kısmını yapay zekâ asistanıyla anında yanıtlamak.

Ölçülebilir hedefler (6 ay sonu):

| Hedef | Ölçüt |
| --- | --- |
| Özel dikim siparişleri platformdan alınır | Siparişlerin en az %80'i site üzerinden gelir |
| Teklif süresi kısalır | Teklif talebine ortalama yanıt 24 saatin altında |
| Ölçüden kaynaklı tadilat azalır | Rehber kullanılan siparişlerde tadilat oranı izlenir ve düşer |
| Eğitim modülü kullanılır | En az 3 seviye ve 6 simülasyon yayında |
| Performans | Katalog sayfası API yanıtı p95 < 500 ms, 200 eşzamanlı kullanıcı |

### 1.2 Kapsam

Proje iki çıktı üretir:

- **v0.1 Prototip (10 gün):** Ders için çalışan prototip. Her epic'in en ince dilimini uçtan uca çalıştırır; ödeme iyzico sandbox ortamında, e-posta Mailpit test sunucusunda çalışır.
- **v1.0 Ürün (6 ay):** Atölyenin gerçekten kullanacağı ürün. 2 haftalık 12 sprintte tamamlanır ve Esra tarafından canlıda kullanılır.

Kapsam 12 epic'e ayrılır: E1 Kimlik ve hesap, E2 Hazır ürün mağazası, E3 Kumaş kataloğu, E4 Özel tasarım, E5 Özel dikim ve teklif, E6 Ölçü ve 3D rehber, E7 Animasyonlu dersler, E8 Dikiş simülasyonları, E9 Yapay zekâ asistanı, E10 Yönetim paneli, E11 Bildirimler, E12 Altyapı ve kalite. E7 ve E8 yalnızca v1.0'dadır; diğer epic'lerin v0.1 ve v1.0 dilimleri 8. bölümde verilir.

Sistem tek deploy edilen bir modüler monolittir: React SPA, .NET 10 Web API'ye REST ile bağlanır; yapay zekâ asistanı ayrı bir Python servisidir (ADR-001, ADR-010).

### 1.3 Tanımlar

| Terim | Anlamı |
| --- | --- |
| Model şablonu | Özelleştirilebilir temel kıyafet modeli (etek, elbise, gömlek) |
| Özel tasarım | Şablon, seçenekler ve kumaştan oluşan, müşteriye özgü tasarım |
| Teklif talebi | Müşterinin tasarım ve ölçüyle Esra'dan fiyat istemesi |
| Teklif | Esra'nın verdiği fiyat ve teslim süresi |
| Ölçü profili | Müşterinin kaydedilmiş ölçü seti |
| Metraj | Bir model için gereken kumaş uzunluğu (metre) |
| Epic | Birden fazla sprinte yayılan büyük özellik grubu |
| User story | Kullanıcı gözünden yazılmış, bir sprintte bitebilen gereksinim |
| ADR | Architecture Decision Record: bir mimari kararın bağlam, seçenek, karar ve gerekçe kaydı |
| RAG | Retrieval-Augmented Generation: yapay zekânın yanıtı, bulunan belgelere dayanarak üretmesi |
| C4 modeli | Mimariyi bağlam, konteyner, bileşen ve kod seviyelerinde gösteren diyagram yaklaşımı |
| p95 | İsteklerin %95'inin bu süreden kısa sürdüğü yanıt süresi |
| MoSCoW | Must, Should, Could, Won't önceliklendirme yöntemi |

## 2. Problem tanımı

Atölyenin bugünkü işleyişi elle yürür; siparişler, fiyatlar ve ölçüler mesajlaşma ve yüz yüze görüşmelerle belirlenir. Bu durum hata, zaman kaybı ve kaçan müşteri anlamına gelir. Aşağıdaki tablo tespit edilen problemleri, etkilerini ve her birini çözen epic'i gösterir.

| No | Problem | Etkisi | Çözen epic |
| --- | --- | --- | --- |
| P1 | Siparişler WhatsApp, telefon ve yüz yüze alınıyor; tek bir kayıt yok | Sipariş ve ölçü bilgisi kayboluyor, takip zor | E4, E5, E10 |
| P2 | Müşteri atölyedeki kumaşları göremeden karar vermek zorunda | Karar süresi uzuyor, atölyeye gelmek gerekiyor | E3 |
| P3 | Müşteriler kendi ölçülerini yanlış alıyor | Tadilat, iade ve memnuniyetsizlik | E6 |
| P4 | Fiyat her sipariş için ayrı ayrı mesajlaşılarak belirleniyor | Esra'nın zamanı gidiyor, müşteri cevap bekliyor | E5 |
| P5 | Tasarımın son hali konuşmayla anlatılıyor, görsel yok | Beklenti ile sonuç arasında fark oluşuyor | E4 |
| P6 | Hazır ürünler sadece atölyede ve sosyal medyada satılıyor | Satış hacmi sınırlı | E2 |
| P7 | Dikiş eğitimi yalnızca yüz yüze ve kısıtlı kontenjanla veriliyor | Gelir ve erişim sınırlı | E7, E8 |
| P8 | Aynı sorular (kumaş, ölçü, süre, kargo) tekrar tekrar soruluyor | Esra'nın iş yükü artıyor | E9 |

## 3. Paydaşlar ve aktörler

### 3.1 Paydaşlar

- **Esra:** ürün sahibi ve son kullanıcı.
- **Müşteriler.**
- **Proje ekibi:** takım lideri (aynı zamanda sistem yöneticisi), Zehra, Melisa.
- **Ders hocası:** değerlendirici.

### 3.2 İnsan aktörler

Sistemde beş insan aktör vardır. Öğrenci ayrı bir hesap türü değildir; eğitim modülünü kullanan müşteridir.

| Aktör | Tanım | Temel işlevler |
| --- | --- | --- |
| Ziyaretçi | Giriş yapmamış kullanıcı | Ürünleri ve kumaşları gezer, ölçü rehberini ve ücretsiz dersi görür, asistana genel soru sorar, kayıt olur |
| Müşteri | Kayıtlı ve giriş yapmış kullanıcı | Hazır ürün alır, özel tasarım oluşturur, ölçü profili kaydeder, teklif ister ve onaylar, siparişini izler, derslere ve simülasyonlara katılır |
| Atölye Yöneticisi (Esra) | İşletme sahibi, atölye yöneticisi (Workshop rolü) | Ürün, kumaş ve model şablonu yönetir; teklif verir; sipariş durumunu günceller; ders yükler; raporları görür |
| Sistem Yöneticisi | Sistemi teknik olarak yöneten kişi: takım lideri (Admin rolü) | Kullanıcı ve rol yönetimi, site ayarları, kategoriler, asistan SSS içeriği, işlem kaydı ve sistem durumu; Esra panelinin tüm ekranlarına da erişir |
| Atölye Çalışanı (6 ay, isteğe bağlı) | Esra'nın yetki verdiği personel | Sipariş durumunu günceller; fiyat ve ayar değiştiremez |

### 3.3 Dış sistem aktörleri

Sistem dört dış sistemle çalışır.

| Aktör | Rolü |
| --- | --- |
| Ödeme sistemi (iyzico) | Hazır ürün ve onaylanmış teklif ödemelerini alır (v0.1'de sandbox test ortamı, v1.0'da canlı) |
| E-posta servisi | Kayıt, teklif ve sipariş bildirimlerini gönderir (v0.1'de Mailpit test sunucusu, v1.0'da gerçek servis) |
| Kargo firması | Gönderi takip numarasını sağlar (6 ayda entegrasyon) |
| Büyük dil modeli (LLM) servisi | Yapay zekâ asistanının yanıtlarını üretir |

### 3.4 Kodda roller

İnsan aktörler kodda üç role karşılık gelir. Ziyaretçi giriş yapmamış olduğu için bir rolü yoktur; Çalışan rolü 6 ayda eklenir.

| Rol | Aktör |
| --- | --- |
| `Customer` | Müşteri |
| `Workshop` | Atölye Yöneticisi (Esra) |
| `Admin` | Sistem Yöneticisi |

## 4. Fonksiyonel gereksinimler

80 fonksiyonel gereksinimin 47'si prototipte (v0.1) çalışır, 33'ü 6 aylık üründe (v1.0) tamamlanır. Gereksinimler epic'lere göre gruplanmıştır; ID, metin ve sürümler kapsam iskeletiyle aynıdır. Aktör sütununda Esra atölye yöneticisini (Workshop rolü), Admin sistem yöneticisini (takım lideri) gösterir.

| Epic | v0.1 | v1.0 | Toplam |
| --- | --- | --- | --- |
| E1 Kimlik ve hesap | 5 | 3 | 8 |
| E2 Hazır ürün mağazası | 8 | 1 | 9 |
| E3 Kumaş kataloğu | 3 | 2 | 5 |
| E4 Özel tasarım | 4 | 4 | 8 |
| E5 Özel dikim ve teklif | 8 | 3 | 11 |
| E6 Ölçü ve 3D rehber | 4 | 2 | 6 |
| E7 Animasyonlu dersler | 0 | 4 | 4 |
| E8 Dikiş simülasyonları | 0 | 4 | 4 |
| E9 Yapay zekâ asistanı | 3 | 4 | 7 |
| E10 Yönetim paneli | 9 | 3 | 12 |
| E11 Bildirimler | 2 | 2 | 4 |
| E12 Altyapı ve kalite | 1 | 1 | 2 |
| **Toplam** | **47** | **33** | **80** |

### 4.1 E1 Kimlik ve hesap

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-1.1 | Kullanıcı ad, e-posta ve şifreyle kayıt olabilmeli | Ziyaretçi | v0.1 |
| FR-1.2 | Kullanıcı e-posta ve şifreyle giriş yapabilmeli, oturum JWT ile sürmeli | Ziyaretçi | v0.1 |
| FR-1.3 | Sistem Müşteri, Atölye (Esra) ve Admin rollerini ayırmalı; Esra paneli yalnızca Workshop ve Admin rollerine, Admin paneli yalnızca Admin rolüne açılmalı | Sistem | v0.1 |
| FR-1.4 | Kullanıcı çıkış yapabilmeli | Müşteri | v0.1 |
| FR-1.5 | E-posta doğrulama ve şifre sıfırlama | Müşteri | v1.0 |
| FR-1.6 | Adres defteri: birden fazla teslimat adresi, varsayılan adres, siparişte adres seçimi | Müşteri | v0.1 |
| FR-1.7 | Çalışan rolü ve sınırlı yetkiler (Esra ister, rolü Admin atar) | Esra | v1.0 |
| FR-1.8 | Profil yönetimi (ad, telefon, şifre değişikliği) | Müşteri | v1.0 |

### 4.2 E2 Hazır ürün mağazası

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-2.1 | Hazır ürünler sayfalı listelenmeli | Ziyaretçi | v0.1 |
| FR-2.2 | Ürünler kategori, beden ve fiyata göre filtrelenebilmeli | Ziyaretçi | v0.1 |
| FR-2.3 | Ürün detay sayfası: fotoğraflar, açıklama, kumaş (kumaş bilgisi v1.0'da eklenecek), bedenler, fiyat | Ziyaretçi | v0.1 |
| FR-2.4 | Ürün sayfasında "Kendi ölçüme göre diktir" ile özel tasarıma geçiş | Müşteri | v0.1 |
| FR-2.5 | Sepete ekleme, sepet güncelleme | Müşteri | v0.1 |
| FR-2.6 | iyzico ile ödeme ve sipariş oluşturma (v0.1'de sandbox, v1.0'da canlı) | Müşteri | v0.1 |
| FR-2.7 | Sipariş geçmişi ve kargo takip numarası (v1.0: kargo firması entegrasyonuyla canlı takip) | Müşteri | v0.1 |
| FR-2.8 | Stok takibi; stok bitince ürün satın alınamaz | Sistem | v0.1 |
| FR-2.9 | Favori ürünler | Müşteri | v1.0 |

### 4.3 E3 Kumaş kataloğu

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-3.1 | Kumaşlar sayfalı listelenmeli | Ziyaretçi | v0.1 |
| FR-3.2 | Kumaşlar tür, renk, içerik ve fiyata göre filtrelenebilmeli | Ziyaretçi | v0.1 |
| FR-3.3 | Kumaş detayı: fotoğraf, içerik oranı, esneme, kalınlık, yıkama talimatı, metre fiyatı, stok durumu | Ziyaretçi | v0.1 |
| FR-3.4 | Kumaş karşılaştırma (en fazla 3) | Müşteri | v1.0 |
| FR-3.5 | Model ve mevsime göre kumaş önerisi | Müşteri | v1.0 |

### 4.4 E4 Özel tasarım

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-4.1 | Müşteri model şablonu seçebilmeli (prototipte: etek, elbise, gömlek; v1.0'da en az 8 şablon) | Müşteri | v0.1 |
| FR-4.2 | Şablona göre özelleştirme seçenekleri sunulmalı (yaka, kol boyu, boy, cep, kapama) | Müşteri | v0.1 |
| FR-4.3 | Her seçim 2D görselde anında görünmeli | Sistem | v0.1 |
| FR-4.4 | Seçilen atölye kumaşı görsele desen olarak giydirilmeli | Sistem | v0.1 |
| FR-4.5 | Müşteri kendi kumaşını fotoğraf ve bilgiyle ekleyebilmeli | Müşteri | v1.0 |
| FR-4.6 | Model ve beden için gereken metraj hesaplanmalı | Sistem | v1.0 |
| FR-4.7 | Tasarım taslak olarak kaydedilip sonra devam edilebilmeli | Müşteri | v1.0 |
| FR-4.8 | 3D kıyafet önizleme (Could) | Müşteri | v1.0 |

### 4.5 E5 Özel dikim ve teklif

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-5.1 | Müşteri tamamlanmış tasarım ve ölçüyle teklif talebi gönderebilmeli | Müşteri | v0.1 |
| FR-5.2 | Eksik tasarım (model, kumaş veya ölçü eksik) gönderilememeli | Sistem | v0.1 |
| FR-5.3 | Esra bekleyen teklif taleplerini görüp fiyat ve teslim süresi girebilmeli | Esra | v0.1 |
| FR-5.4 | Müşteri teklifi onaylayabilmeli veya reddedebilmeli | Müşteri | v0.1 |
| FR-5.5 | Sipariş durumları yalnızca izin verilen geçişlerle değişmeli (durum makinesi) | Sistem | v0.1 |
| FR-5.6 | Esra ödenmiş özel siparişin durumunu güncelleyebilmeli (Kesimde, Dikimde, Kargoda, Tamamlandı) | Esra | v0.1 |
| FR-5.7 | Müşteri özel siparişlerini ve durumlarını görebilmeli | Müşteri | v0.1 |
| FR-5.8 | Teklif 3 gün içinde onaylanmazsa süresi dolmalı | Sistem | v1.0 |
| FR-5.9 | Onaylanan teklif ödemesi iyzico ile alınmalı; ödeme alınınca sipariş Ödendi durumuna geçmeli | Müşteri | v0.1 |
| FR-5.10 | Prova randevusu oluşturma | Müşteri, Esra | v1.0 |
| FR-5.11 | İptal kuralları (yalnızca üretime başlamadan) | Sistem | v1.0 |

### 4.6 E6 Ölçü ve 3D rehber

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-6.1 | Müşteri kıyafet tipine göre gereken ölçüleri girebilmeli | Müşteri | v0.1 |
| FR-6.2 | Ölçüler mantık kurallarıyla doğrulanmalı (aralık ve oran kontrolü) | Sistem | v0.1 |
| FR-6.3 | Ölçü profili kaydedilip sonraki siparişlerde kullanılabilmeli | Müşteri | v0.1 |
| FR-6.4 | 3D rehber: dönebilen mankende ölçünün alınacağı bölge ve talimat | Ziyaretçi | v0.1 |
| FR-6.5 | 3D rehber tüm ölçüleri kapsamalı (v0.1'de şablonların kullandığı 9 ölçü var; en az 10 ölçü ile kadın ve erkek manken v1.0'dadır, [ADR-011](../adr/0011-3d-ve-simulasyon-teknolojisi.md)) | Ziyaretçi | v0.1 / v1.0 |
| FR-6.6 | Bir hesapta birden fazla ölçü profili | Müşteri | v1.0 |

### 4.7 E7 Animasyonlu dersler

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-7.1 | Dersler seviye, modül ve ders hiyerarşisinde listelenmeli | Ziyaretçi | v1.0 |
| FR-7.2 | Adım adım ilerleyen, durdurulabilen animasyonlu ders oynatıcı | Müşteri | v1.0 |
| FR-7.3 | Derse gerçek video eklenebilmeli | Esra | v1.0 |
| FR-7.4 | Ücretli kurs satın alma ve erişim kontrolü | Müşteri | v1.0 |

### 4.8 E8 Dikiş simülasyonları

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-8.1 | Seviye 1 simülasyonu: makine parçalarını tanıma (tıkla ve eşleştir), puan ve geri bildirim; Template Method iskeleti | Müşteri | v1.0 |
| FR-8.2 | Seviye 2–6 simülasyonları (ip takma, düz dikiş, köşe ve kavis, kalıp yerleştirme, birleştirme) | Müşteri | v1.0 |
| FR-8.3 | Puan, rozet, kilitli seviyeler ve ilerleme kaydı | Müşteri | v1.0 |
| FR-8.4 | Seviye sonunda ilgili ürün veya malzemeye yönlendirme | Sistem | v1.0 |

### 4.9 E9 Yapay zekâ asistanı

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-9.1 | Sitenin her sayfasında açılabilen sohbet penceresi | Ziyaretçi | v0.1 |
| FR-9.2 | Asistan SSS ve site içeriğine (kumaş, ölçü rehberi, sipariş süreci) dayanarak yanıt vermeli | Sistem | v0.1 |
| FR-9.3 | Asistan fiyat ve teslim tarihi uydurmamalı; bilmediğini söyleyip Esra'ya yönlendirmeli | Sistem | v0.1 |
| FR-9.4 | RAG: kumaş ve ders içeriği vektör arama ile kullanılmalı | Sistem | v1.0 |
| FR-9.5 | Giriş yapmış müşterinin sipariş durumunu sorgulama | Müşteri | v1.0 |
| FR-9.6 | Kumaş önerisi ve simülasyon ipucu verme | Müşteri | v1.0 |
| FR-9.7 | Konuşma kayıtlarının anonim analizi (sık sorular) | Esra | v1.0 |

### 4.10 E10 Yönetim paneli

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-10.1 | Esra hazır ürün ekleyip düzenleyebilmeli | Esra | v0.1 |
| FR-10.2 | Esra kumaş ekleyip düzenleyebilmeli (fotoğraf yükleme dahil) | Esra | v0.1 |
| FR-10.3 | Esra teklif bekleyen talepleri tek listede görmeli | Esra | v0.1 |
| FR-10.4 | Model şablonu ve seçeneklerini yönetme | Esra | v1.0 |
| FR-10.5 | Satış, sipariş ve teklif dönüşüm raporları | Esra | v1.0 |
| FR-10.6 | Ders ve simülasyon içeriği yönetimi | Esra | v1.0 |
| FR-10.7 | Kullanıcı yönetimi: arama, hesap dondurma, rol atama | Admin | v0.1 |
| FR-10.8 | Site ayarları: kargo ücreti, ücretsiz kargo eşiği, teklif geçerlilik süresi, asistan aç/kapa | Admin | v0.1 |
| FR-10.9 | Kategori yönetimi: ekle, düzenle, sırala, pasifleştir | Admin | v0.1 |
| FR-10.10 | Asistan SSS içeriği yönetimi | Admin | v0.1 |
| FR-10.11 | İşlem kaydı: panel ve admin işlemlerinin kim, ne zaman, ne değişti kaydı (Could) | Admin | v0.1 |
| FR-10.12 | Sistem durumu: API, veritabanı ve asistan servisinin sağlık bilgisi (Could) | Admin | v0.1 |

### 4.11 E11 Bildirimler

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-11.1 | Teklif verildiğinde müşteriye, talep geldiğinde Esra'ya bildirim | Sistem | v0.1 |
| FR-11.2 | Sipariş durumu değiştiğinde müşteriye bildirim | Sistem | v0.1 |
| FR-11.3 | Gerçek e-posta gönderimi ve şablonlar | Sistem | v1.0 |
| FR-11.4 | Site içi bildirim merkezi | Müşteri | v1.0 |

### 4.12 E12 Altyapı ve kalite

| ID | Gereksinim | Aktör | Sürüm |
| --- | --- | --- | --- |
| FR-12.1 | Hata durumlarında kullanıcıya anlaşılır Türkçe mesaj | Sistem | v0.1 |
| FR-12.2 | KVKK aydınlatma metni ve açık rıza onayı | Ziyaretçi | v1.0 |

## 5. Use case diyagramı ve senaryolar

### 5.1 Use case diyagramı

Use case'ler epic'lere göre paketlenmiştir. Beyaz use case'ler v0.1 prototipte, gri ve «v1.0» işaretli olanlar 6 aylık üründe yer alır. Her use case'in adında karşıladığı fonksiyonel gereksinimler (FR) yazar; kapsam iskeletindeki 80 FR'nin her biri en az bir use case'te karşılanır. Tüm use case'ler için geçerli olan FR-12.1 (anlaşılır Türkçe hata mesajı) diyagramlarda not olarak gösterilmiştir.

Diyagram tek parça okunmayacak kadar kalabalık olduğu için üçe bölünmüştür. Kaynak: [`docs/uml/use-case.puml`](../uml/use-case.puml).

**Genel bakış:** aktörler ve her epic için özet use case.

![Use case: genel bakış](../uml/use-case-genel.png)

**Müşteri tarafı:** Ziyaretçi ve Müşteri. Müşteri, Ziyaretçi'nin bütün use case'lerini kalıtımla yapar.

![Use case: müşteri tarafı](../uml/use-case-musteri.png)

**Esra ve admin tarafı:** Esra, Sistem Yöneticisi ve Atölye Çalışanı «v1.0». Sistem Yöneticisi, Esra'nın bütün use case'lerini kalıtımla yapar.

![Use case: Esra ve admin tarafı](../uml/use-case-panel.png)

### 5.2 Use case senaryoları

Aşağıdaki sekiz senaryo, sistemin ana kullanım durumlarını v0.1 prototipteki davranışıyla anlatır; v1.0'da gelecek davranış ayrıca belirtilir. Ekran numaraları [ekran taslaklarına](../wireframes/README.md), durum adları ve HTTP kodları [API sözleşmesi](../api/openapi.yaml) 0.1.2'ye aittir. Bütün senaryolarda hata, kullanıcıya anlaşılır Türkçe mesajla bildirilir (FR-12.1).

#### Senaryo 1: Kayıt ol

- **Birincil aktör:** Ziyaretçi
- **Diyagramdaki use case:** "Kayıt ol"
- **Ön koşul:** Ziyaretçi giriş yapmamıştır.

**Ana akış**

1. Ziyaretçi kayıt sayfasını açar (09b).
2. Ad soyad, e-posta, şifre ve şifre tekrarını girer; isterse telefonunu ekler.
3. "Kayıt ol" düğmesine basar.
4. Sistem bilgileri doğrular ve hesabı Customer rolüyle oluşturur.
5. Sistem oturumu açar; ziyaretçi artık giriş yapmış müşteridir.

**Alternatif akışlar**

- **3a. Alanlar geçersiz:** Zorunlu alan boşsa, şifre kurallara uymuyorsa ya da şifre tekrarı farklıysa sistem hatayı ilgili alanın altında gösterir; hesap oluşmaz. Akış 2. adımdan sürer.
- **4a. E-posta zaten kayıtlı (409):** Sistem bunu bildirir; hesap oluşmaz. Ziyaretçi başka bir e-posta girer ya da giriş sayfasına geçer (09a).
- **5a. Misafir sepeti var:** Sistem misafir sepetini yeni hesabın sepetiyle birleştirir.

**Son koşul:** Customer rolünde yeni bir hesap vardır ve oturum açıktır. E-posta doğrulama v1.0'dadır (FR-1.5).

**İlgili FR'ler:** FR-1.1, FR-1.2, FR-1.3, FR-12.1

#### Senaryo 2: Ürün satın al

- **Birincil aktör:** Müşteri
- **Diyagramdaki use case:** "Ürün satın al" ve içerdiği "Öde"
- **Ön koşul:** Ürün satıştadır ve en az bir bedeni stoktadır.

**Ana akış** (taslaklardaki A akışı)

1. Müşteri ürün listesinden bir ürün seçer (02) ve ayrıntısını açar (03).
2. Bedenini seçip ürünü sepete ekler.
3. Sepette ürünleri, adetleri, kargo ücretini ve toplamı kontrol eder (05), ödemeye geçer.
4. Adres defterinden teslimat adresini seçer (06a).
5. Özeti inceler, mesafeli satış sözleşmesini onaylar (06b).
6. Sistem siparişi "Ödeme Bekliyor" durumunda oluşturur ve iyzico ödeme formunu gösterir (06c).
7. Müşteri ödemeyi yapar; sistem sonucu iyzico'dan doğrular.
8. Sistem siparişi "Ödendi" durumuna geçirir, stoğu düşer, sepeti boşaltır; müşteriye bildirim, Esra'ya yeni sipariş e-postası gönderir.
9. Müşteri sonucu görür (07) ve siparişini "Siparişlerim" sayfasından izler (08a).

**Alternatif akışlar**

- **2a. Beden stokta yok:** Ürün bu bedende satın alınamaz; müşteri başka beden seçer ya da "Kendi ölçüme göre diktir" ile özel tasarıma geçer.
- **3a. Müşteri giriş yapmamış:** Sistem giriş sayfasını açar (09a); hesabı yoksa müşteri kayıt olur (09b). Misafir sepeti hesabın sepetiyle birleştirilir ve akış 4. adımdan sürer.
- **4a. Kayıtlı adres yok:** Müşteri adres defterine yeni adres ekler ve onu seçer.
- **5a. Sözleşme onaylanmadı:** Ödemeye geçilemez.
- **6a. Stok bu sırada yetersiz kaldı ya da ürün satıştan kalktı (409):** Sipariş oluşmaz; müşteri sepetini günceller.
- **7a. Ödeme başarısız:** Sistem "Ödeme alınamadı" sonucunu gösterir (07). Sipariş "Ödeme Bekliyor" durumunda kalır, sepet korunur, stok düşmez. Müşteri "Tekrar dene" derse yeni sipariş oluşur ve önceki ödenmemiş sipariş "İptal" durumuna geçer; isterse sepete döner.

**Son koşul:** Sipariş "Ödendi" durumundadır, stok düşmüştür ve sepet boştur. Ödeme başarısızsa sepet ve stok değişmemiştir.

**İlgili FR'ler:** FR-1.6, FR-2.1, FR-2.3, FR-2.4, FR-2.5, FR-2.6, FR-2.7, FR-2.8, FR-11.2, FR-12.1

#### Senaryo 3: Kumaş incele

- **Birincil aktör:** Ziyaretçi
- **Diyagramdaki use case:** "Kumaşları listele ve filtrele", "Kumaş detayını gör"
- **Ön koşul:** Yok; kumaş kataloğu girişsiz açıktır.

**Ana akış**

1. Ziyaretçi kumaş listesini açar (04a); sistem kumaşları sayfalı listeler.
2. Ziyaretçi tür, renk, içerik ve metre fiyatı aralığına göre filtreler.
3. Sistem filtreye uyan kumaşları gösterir.
4. Ziyaretçi bir kumaş seçer.
5. Sistem kumaşın fotoğraflarını, içeriğini, esnemesini, kalınlığını, yıkama talimatını, metre fiyatını ve stok durumunu gösterir (04b).

**Alternatif akışlar**

- **2a. Fiyat aralığı geçersiz:** Sistem hatayı gösterir; filtre uygulanmaz.
- **3a. Filtreye uyan kumaş yok:** Sistem boş sonuç mesajı gösterir; ziyaretçi filtreleri değiştirir.
- **4a. Kumaş bulunamadı (404):** Sistem kumaşın bulunamadığını bildirir; ziyaretçi listeye döner.
- **5a. Kumaşla özel dikim:** Kullanıcı "Bu kumaşla özel dikim" düğmesiyle özel tasarıma geçer (Senaryo 4). Giriş yapmamışsa sistem önce giriş sayfasını açar (09a); hesabı yoksa kayıt olur (09b).

**Son koşul:** Ziyaretçi kumaşın bilgilerini görmüştür; sistemde veri değişmez.

**İlgili FR'ler:** FR-3.1, FR-3.2, FR-3.3, FR-12.1

#### Senaryo 4: Özel tasarım oluştur

- **Birincil aktör:** Müşteri
- **Diyagramdaki use case:** "Özel tasarım oluştur"
- **Ön koşul:** Müşteri giriş yapmıştır. Sistemde en az bir model şablonu ve bir atölye kumaşı vardır.

**Ana akış** (taslaklardaki B akışının ilk üç adımı)

1. Müşteri özel dikimi açar ve bir model seçer: elbise, etek ya da gömlek (10a).
2. Sistem modele ait seçenekleri (yaka, kol boyu, boy, cep, kapama) ve 2D görseli gösterir (10b).
3. Müşteri seçeneklerini belirler; her seçim 2D görselde anında görünür.
4. Müşteri atölyenin kumaşlarından birini seçer (10c).
5. Sistem kumaşı görsele desen olarak giydirir.
6. Müşteri ölçü adımına geçer (Senaryo 5).

**Alternatif akışlar**

- **1a. Ürün sayfasından geliş:** Müşteri "Kendi ölçüme göre diktir" ile gelir (03) ve özel tasarıma geçer.
- **2a. Modelde olmayan seçenek:** Sistem yalnızca seçilen modelin seçenek gruplarını gösterir (ör. etekte yaka yoktur).
- **3a. Hiç özelleştirme seçilmedi:** Tasarım eksik sayılır; en az bir özelleştirme olmadan teklif istenemez (BR-07).
- **4a. Müşteri kendi kumaşını kullanmak istiyor:** v0.1'de yalnızca atölye kumaşları seçilebilir; kendi kumaşı v1.0'dadır (FR-4.5).
- **6a. Müşteri akıştan çıkar:** v0.1'de taslak sunucuya kaydedilmez; taslak kaydetme v1.0'dadır (FR-4.7).

**Son koşul:** Modeli, seçenekleri ve kumaşı belli bir tasarım ölçü adımına hazırdır. Sunucuda henüz sipariş kaydı yoktur.

**İlgili FR'ler:** FR-2.4, FR-4.1, FR-4.2, FR-4.3, FR-4.4, FR-5.2

#### Senaryo 5: Teklif iste

- **Birincil aktör:** Müşteri
- **Diyagramdaki use case:** "Teklif iste" ve içerdiği "Ölçü gir"
- **Ön koşul:** Müşteri giriş yapmıştır ve tasarımının modeli, en az bir özelleştirmesi ve kumaşı seçilidir (Senaryo 4).

**Ana akış** (taslaklardaki B akışı)

1. Sistem modelin gerektirdiği ölçüleri listeler (10d); kayıtlı ölçü profili varsa alanları doldurur.
2. Müşteri ölçülerini santimetre olarak girer; isterse "Ölçülerimi profilime kaydet" seçeneğini işaretler.
3. Sistem ölçüleri aralık ve oran kurallarıyla doğrular.
4. Müşteri özeti inceler (10e). Teslimat adresi bu adımda sorulmaz; teklif onaylandıktan sonra ödemede seçilir (06a).
5. Müşteri "Teklif iste" düğmesine basar.
6. Sistem talebi "Teklif Bekliyor" durumunda kaydeder; ölçüleri o anki haliyle saklar.
7. Sistem talebin alındığını ve en geç 24 saat içinde yanıt verilmesinin hedeflendiğini bildirir (12, BR-02); Esra'ya bildirim e-postası gönderir.

**Alternatif akışlar**

- **2a. Müşteri ölçüyü nasıl alacağını bilmiyor:** "Nasıl ölçülür?" ile 3D ölçü rehberini açar (11); rehber şablonların kullandığı 9 ölçünün hepsini kapsar.
- **3a. Ölçü geçersiz:** Sistem hatalı ölçüyü ve nedenini gösterir (BR-09); düzeltilmeden ilerlenemez.
- **5a. Tasarım eksik (400):** Model, en az bir özelleştirme, kumaş ya da zorunlu ölçülerden biri eksikse talep gönderilmez (BR-07); sistem eksik olanı gösterir.

**Son koşul:** "Teklif Bekliyor" durumunda bir özel sipariş vardır ve Esra'nın listesinde görünür. Müşteriye fiyat ya da tahmini fiyat gösterilmemiştir (BR-01).

**İlgili FR'ler:** FR-5.1, FR-5.2, FR-6.1, FR-6.2, FR-6.3, FR-6.4, FR-6.5, FR-11.1, FR-12.1

#### Senaryo 6: Teklif ver

- **Birincil aktör:** Esra (Atölye Yöneticisi); Sistem Yöneticisi de yapabilir
- **Diyagramdaki use case:** "Teklif ver"
- **Ön koşul:** Esra giriş yapmıştır ve "Teklif Bekliyor" durumunda en az bir talep vardır.

**Ana akış** (taslaklardaki C akışının ilk adımları)

1. Esra panelini açar (14) ve bekleyen teklif taleplerini listeler (17a).
2. Bir talebi açar (17b); sistem 2D görseli, seçenekleri, kumaşı ve stoğunu, ölçüleri, müşteriyi ve teslimat yerini gösterir.
3. Esra fiyatı ve teslim süresini (gün) girer; isterse not ekler.
4. "Teklifi gönder" düğmesine basar.
5. Sistem teklifi kaydeder, geçerlilik sonunu site ayarındaki süreye göre hesaplar (varsayılan 3 gün, BR-03) ve talebi "Teklif Verildi" durumuna geçirir.
6. Sistem müşteriye bildirim e-postası gönderir.

**Alternatif akışlar**

- **1a. Bekleyen talep yok:** Sistem boş liste mesajı gösterir.
- **1b. Yetkisiz kullanıcı (403):** Workshop ya da Admin rolü olmayan kullanıcı panele giremez.
- **3a. Fiyat ya da süre geçersiz (400):** Teslim süresi 1–120 gün aralığında değilse ya da fiyat geçersizse sistem hatayı gösterir; teklif kaydedilmez.
- **4a. Teklif yenileme:** Talep "Teklif Verildi" durumundaysa Esra yeni teklif verebilir; geçerlilik süresi yeniden hesaplanır.
- **4b. Talebin durumu uygun değil (409):** Teklif onaylanmış ya da reddedilmişse yeni teklif verilemez.

**Son koşul:** Talep "Teklif Verildi" durumundadır; müşteri fiyatı, teslim süresini, geçerlilik tarihini ve varsa notu görür.

**İlgili FR'ler:** FR-1.3, FR-5.3, FR-5.5, FR-10.3, FR-10.8, FR-11.1, FR-12.1

#### Senaryo 7: Teklifi onayla ve öde

- **Birincil aktör:** Müşteri
- **Diyagramdaki use case:** "Teklifi onayla" ve içerdiği "Öde"
- **Ön koşul:** Müşteri giriş yapmıştır ve özel siparişi "Teklif Verildi" durumundadır.

**Ana akış** (taslaklardaki B akışının son adımları)

1. Müşteri özel siparişini açar; teklif kartında fiyatı, teslim süresini, geçerlilik tarihini ve Esra'nın notunu görür (08b).
2. "Onayla" düğmesine basar.
3. Sistem siparişi "Onaylandı" durumuna geçirir; "Öde" düğmesi açılır (BR-04).
4. Müşteri "Öde" düğmesine basar; sistem iyzico ödeme formunu gösterir (06c).
5. Müşteri ödemeyi yapar; sistem sonucu iyzico'dan doğrular.
6. Sistem siparişi "Ödendi" durumuna geçirir ve müşteriye bildirim e-postası gönderir.
7. Müşteri ödeme sonucunu görür (07).

**Alternatif akışlar**

- **2a. Müşteri teklifi reddeder:** Sistem siparişi "Reddedildi" durumuna geçirir. Bu son durumdur, ödeme alınmaz.
- **2b. Teklifin süresi dolmuş:** v0.1'de süresi dolmuş teklif onaylanamaz (409). Siparişin otomatik olarak "Süresi Doldu" durumuna geçmesi v1.0'dadır (FR-5.8).
- **4a. Sipariş onaylanmamış (409):** Ödeme başlatılamaz (BR-04).
- **5a. Ödeme başarısız:** Sistem "Ödeme alınamadı" sonucunu gösterir (07). Sipariş "Onaylandı" durumunda kalır; müşteri ödemeyi tekrar dener.

**Son koşul:** Özel sipariş "Ödendi" durumundadır ve Esra üretime başlayabilir. Teklif reddedildiyse sipariş "Reddedildi" durumundadır.

**İlgili FR'ler:** FR-5.4, FR-5.5, FR-5.7, FR-5.8 (v1.0), FR-5.9, FR-11.2, FR-12.1

#### Senaryo 8: Asistana soru sor

- **Birincil aktör:** Ziyaretçi
- **Diyagramdaki use case:** "Asistana soru sor"
- **Ön koşul:** Asistan site ayarlarından açıktır. Giriş gerekmez.

**Ana akış**

1. Ziyaretçi herhangi bir sayfada "Sohbet" düğmesine basar; sohbet penceresi açılır (13).
2. Sorusunu yazar ve gönderir.
3. Sistem soruyu asistan servisine iletir.
4. Asistan, SSS bilgi tabanına dayanarak yanıt hazırlar.
5. Yanıt pencerede parça parça görünür.

**Alternatif akışlar**

- **2a. Asistan kapalı (503):** Pencere "Asistan şu an kapalı" mesajını gösterir; sitenin geri kalanı çalışmaya devam eder.
- **2b. Mesaj sınırı aşıldı (429):** Dakikada 10 mesaj aşılırsa sistem bir dakika sonra tekrar denenmesini söyler.
- **2c. Mesaj geçersiz (400):** Mesaj 1000 karakterden uzunsa gönderilmez.
- **4a. Yanıt SSS'de yok:** Asistan bilmediğini söyler ve Esra'ya yönlendirir.
- **4b. Fiyat, indirim ya da teslim tarihi sorusu:** Asistan söz vermez; özel dikim fiyatını Esra'nın teklifle belirlediğini söyler (BR-01, BR-10).
- **4c. Sipariş durumu sorusu:** v0.1'de asistan sipariş durumunu sorgulayamaz; bu özellik v1.0'dadır (FR-9.5).

**Son koşul:** Ziyaretçi SSS'ye dayalı bir yanıt ya da Esra'ya yönlendirme almıştır; sipariş ve katalog verisi değişmez.

**İlgili FR'ler:** FR-9.1, FR-9.2, FR-9.3, FR-10.8, FR-12.1

## 6. Fonksiyonel olmayan gereksinimler

Performans ve ölçeklenebilirlik hedefleri sayıyla tanımlanır ve k6 yük testiyle ölçülür. Prototipte ölçülen değerler mimari rapora kanıt olarak girer. 21 gereksinimin 15 tanesi v0.1'de, 6 tanesi v1.0'da karşılanır.

| ID | Kalite niteliği | Gereksinim ve ölçüt | Nasıl doğrulanır | Sürüm |
| --- | --- | --- | --- | --- |
| NFR-01 | Performans | Katalog ve kumaş listeleme API yanıtı p95 < 500 ms (200 eşzamanlı kullanıcı) | k6 yük testi | v0.1 |
| NFR-02 | Performans | Ürün detay sayfası ilk anlamlı içerik < 2,5 sn (4G) | Lighthouse | v1.0 |
| NFR-03 | Performans | 2D özelleştirme ekranında bir seçimin görsele yansıması < 100 ms | Tarayıcı ölçümü | v0.1 |
| NFR-04 | Performans | Asistanın ilk yanıt parçası < 3 sn | Zaman ölçümü | v0.1 |
| NFR-05 | Ölçeklenebilirlik | API durumsuz (stateless) olmalı; yatay olarak çoğaltılabilmeli | Mimari inceleme (v0.1: oturum durumu sunucuda tutulmaz); 2 örnekle yük testi v1.0'da | v0.1 |
| NFR-06 | Ölçeklenebilirlik | Modüller ayrı bağlam (bounded context) olmalı; bir modül ayrı servise çıkarılabilmeli | Bağımlılık analizi, mimari testleri (NetArchTest) | v0.1 |
| NFR-07 | Ölçeklenebilirlik | Listeleme uçları sayfalı olmalı (sayfa başı en fazla 48 kayıt) | Kod incelemesi | v0.1 |
| NFR-08 | Ölçeklenebilirlik | Katalog verisi önbelleklenmeli (v0.1 bellek içi, v1.0 Redis) | Yük testinde önbellekli ve önbelleksiz karşılaştırma | v0.1 |
| NFR-09 | Ölçeklenebilirlik | Görseller CDN üzerinden, boyutlandırılmış sunulmalı | Ağ incelemesi | v1.0 |
| NFR-10 | Güvenlik | Şifreler ASP.NET Core Identity ile hash'lenmeli; düz metin saklanmamalı | Kod incelemesi | v0.1 |
| NFR-11 | Güvenlik | Tüm Esra paneli ve Admin uçları rol kontrolünden geçmeli | Entegrasyon testi | v0.1 |
| NFR-12 | Güvenlik | Tüm trafik HTTPS; giriş ucunda hız sınırlama | Yapılandırma incelemesi | v1.0 |
| NFR-13 | Güvenlik ve gizlilik | Ölçü ve kişisel veriler KVKK'ya uygun saklanmalı; asistana gönderilen metinlerden kişisel veri ayıklanmalı | Kontrol listesi | v1.0 |
| NFR-14 | Kullanılabilirlik | Arayüz mobil uyumlu (360 px genişlikten itibaren) | Cihaz testleri | v0.1 |
| NFR-15 | Kullanılabilirlik | Özel dikim akışı en fazla 5 adımda tamamlanmalı | Akış incelemesi | v0.1 |
| NFR-16 | Erişilebilirlik | WCAG 2.1 AA kontrast ve klavye ile gezinme | Lighthouse, axe | v1.0 |
| NFR-17 | Sürdürülebilirlik | Domain ve Application katmanlarında birim testi kapsamı en az %60 (v1.0'da %75) | Kapsam ölçümü (g10-11); v1.0'da CI kapsam raporu | v0.1 |
| NFR-18 | Sürdürülebilirlik | Katman bağımlılık kuralı: Domain hiçbir katmana bağımlı olmamalı | Mimari testleri CI'da | v0.1 |
| NFR-19 | Güvenilirlik | Günlük veritabanı yedeği; %99 erişilebilirlik | Yedekleme kaydı, izleme | v1.0 |
| NFR-20 | Gözlemlenebilirlik | Yapılandırılmış log (Serilog), istek kimliği ile izlenebilirlik | Log incelemesi | v0.1 |
| NFR-21 | Taşınabilirlik | Tüm sistem Docker Compose ile tek komutla ayağa kalkmalı | Yeni makinede kurulum | v0.1 |

## 7. İş kuralları, kısıtlar, varsayımlar

### 7.1 İş kuralları

| ID | Kural |
| --- | --- |
| BR-01 | Özel dikim fiyatı otomatik hesaplanmaz; her talep için Esra teklif verir. Müşteriye tahmini fiyat gösterilmez. |
| BR-02 | Teklif talebine en geç 24 saat içinde yanıt verilmesi hedeflenir; bu süre müşteriye talep anında söylenir. |
| BR-03 | Verilen teklif 3 gün geçerlidir; süre dolarsa talep "Süresi Doldu" durumuna geçer. |
| BR-04 | Ödeme yalnızca teklif onaylandıktan sonra alınır. |
| BR-05 | Sipariş durumları sırayla ilerler: Teklif Bekliyor → Teklif Verildi → Onaylandı → Ödendi → Kesimde → Dikimde → Kargoda → Tamamlandı. Reddedildi, İptal ve Süresi Doldu son durumlardır. |
| BR-06 | Sipariş "Kesimde" durumuna geçtikten sonra iptal edilemez. |
| BR-07 | Teklif talebi; model, en az bir özelleştirme, kumaş ve o modelin tüm zorunlu ölçüleri olmadan gönderilemez. |
| BR-08 | Müşteri kendi kumaşını kullanırsa teklif yalnızca işçiliği kapsar; kumaşın atölyeye ulaşma şekli (kargo veya elden) talepte belirtilir. |
| BR-09 | Ölçüler santimetre cinsinden, makul aralıklarda olmalıdır (örneğin bel, göğüsten çok büyük olamaz); sınır değerler model tipine göre tanımlanır. |
| BR-10 | Yapay zekâ asistanı fiyat, indirim veya teslim tarihi sözü veremez. |
| BR-11 | Hazır ürün siparişi durumları sırayla ilerler: Ödeme Bekliyor → Ödendi → Hazırlanıyor → Kargoda → Teslim Edildi. İptal son durumdur; kargoya verilmiş sipariş iptal edilemez. Kargoya verilirken takip numarası zorunludur. |

### 7.2 Kısıtlar

- Prototip için 10 gün, ürün için 6 ay; ekip 3 kişi.
- Ders gereği nesne yönelimli bir dil kullanılmalı: backend C# (.NET 10 LTS).
- Prototipte gerçek ödeme ve gerçek e-posta yok; iyzico sandbox ortamı ve Mailpit test sunucusu kullanılır.
- Bütçe: ücretsiz katmanlar ve öğrenci lisansları önceliklidir. Ticari lisans isteyen kütüphaneler (MediatR, AutoMapper) kullanılmaz.
- Esra'nın zamanı sınırlı: sprint demolarına 30 dakika ayırabilir.

### 7.3 Varsayımlar

- Esra kumaş ve ürün fotoğraflarını sağlar.
- Prototip için 3 model şablonu (etek, elbise, gömlek) yeterlidir.
- Kullanıcıların büyük bölümü siteye telefondan girer.
- Yapay zekâ asistanı için ticari bir LLM API'si kullanılır; prototipte kullanım ücreti düşük kalır.

## 8. Sürüm planı ve izlenebilirlik matrisi

> Bu bölüm **g10-08** görevinde doldurulacak: v0.1 ve v1.0 sürüm planı ve izlenebilirlik matrisi (FR → user story → test).
