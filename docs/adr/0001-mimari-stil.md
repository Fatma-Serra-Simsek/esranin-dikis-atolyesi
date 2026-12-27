# ADR-001: Mimari stil

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-07
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Ekip üç öğrenciden oluşuyor. 10 günde çalışan bir prototip, 6 ayda atölyenin gerçekten kullanacağı bir ürün çıkması gerekiyor.
- Başlangıçta trafik düşük olacak.
- Modüller (mağaza, özel dikim, Esra paneli, admin paneli, asistan) farklı hızda büyüyebilir.
- Ders, seçilen mimarinin ölçeklenebilirliğini ve performansını sorguluyor.

## Seçenekler

### 1. Katmanlı monolit

Tek uygulama; kod yalnızca teknik katmanlara ayrılır, iş alanları arasında sınır yoktur.

- **Artıları**
  - Başlaması en kolay seçenektir; tek dağıtım vardır.
  - Uygulama içi çağrılarda ağ gecikmesi yoktur.
- **Eksileri**
  - Modüller zamanla birbirine karışır.
  - Sınırlar belirsiz olduğu için bir bölümü sonradan ayrı servise taşımak zordur.

### 2. Modüler monolit

Tek uygulama; kod iş alanlarına göre, sınırları belli modüllere ayrılır.

- **Artıları**
  - Tek dağıtımla 10 günde prototip çıkarılabilir.
  - Modül sınırları net olduğu için yük artarsa bir modül ayrı servise taşınabilir.
  - Uygulama içi çağrılarda ağ gecikmesi yoktur.
- **Eksileri**
  - Sınırları korumak disiplin ve otomatik denetim ister.
  - Modüller tek tek değil, uygulamayla birlikte çoğaltılır ve dağıtılır.

### 3. Mikroservis

Her iş alanı ayrı dağıtılan bir servistir.

- **Artıları**
  - Her servis ayrı ölçeklenir ve ayrı dağıtılır.
  - Bir servisteki hatanın diğerlerine yayılması sınırlanabilir.
- **Eksileri**
  - Operasyon yükü (dağıtık işlem, servis keşfi, çoklu dağıtım) üç kişiye ağırdır.
  - Servisler arası çağrılar ağ gecikmesi ekler; başlangıçtaki düşük trafikte karşılığı yoktur.

## Karar

**Modüler monolit** kullanılacak.

## Gerekçe

- Tek dağıtım, 10 günlük prototip süresine uyar.
- Modül sınırları net olduğu için yük artarsa bir modül ayrı servise taşınabilir; ölçeklenme yolu kapanmaz.
- Mikroservisin operasyon yükü üç kişilik ekip için ağırdır.
- Düz katmanlı monolit zamanla modülleri birbirine karıştırır; bu, 6 aylık ürünü zorlaştırır.

## Sonuçlar

### Olumlu

- API durumsuz (JWT) olduğu için yatay olarak çoğaltılabilir.
- Modüller birbirinin tablolarına doğrudan erişemez; yalnızca arayüzler ve domain olaylarıyla iletişim kurar.

### Olumsuz

- Modüller arası her ihtiyaç için bir arayüz ya da domain olayı yazmak gerekir.
- Yapay zekâ asistanı bilinçli bir istisna olarak ayrı bir Python servisi olacağı için ikinci bir dağıtım birimi oluşur.

### Takip edilecekler

- Modül sınırı kuralı mimari testlerle CI'da denetlenir. Bu ADR yazıldığında `ArchitectureTests` yalnızca katman kurallarını denetliyor; modül sınırı testleri henüz eklenmedi.
- Asistanın ayrı servis olması [ADR-010](0010-asistan-servisinin-konumu.md)'da kaydedildi.
