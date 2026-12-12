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

> Bu bölüm **g3-11** görevinde doldurulacak: kapsam iskeletindeki FR listesi (FR-1.1 – FR-12.2), aktör ve sürüm bilgisiyle.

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

> 8 ana use case senaryosu (akış, alternatif akış, ön ve son koşul) **g3-12** görevinde yazılacak.

## 6. Fonksiyonel olmayan gereksinimler

> Bu bölüm **g3-11** görevinde doldurulacak: NFR listesi, ölçüm yöntemiyle.

## 7. İş kuralları, kısıtlar, varsayımlar

> Bu bölüm **g3-11** görevinde doldurulacak.

## 8. Sürüm planı ve izlenebilirlik matrisi

> Bu bölüm **g10-08** görevinde doldurulacak: v0.1 ve v1.0 sürüm planı ve izlenebilirlik matrisi (FR → user story → test).
