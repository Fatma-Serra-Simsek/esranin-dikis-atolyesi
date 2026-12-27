# ADR-010: Asistan servisinin konumu

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-27
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Platformun bir yapay zekâ asistanı vardır (FR-9.1–9.3). v0.1'de asistan bir demodur: sitenin her sayfasından açılan sohbet penceresinde, yalnızca sık sorulan soru (SSS) kayıtlarına dayanarak Türkçe ve kısa yanıt verir; fiyat, indirim, stok sayısı ve teslim tarihi vermez (BR-10).
- Backend modüler bir monolittir (ADR-001). ADR-001, asistanı bilinçli bir istisna olarak ayrı bir Python servisi diye işaretlemiş ve kararın gerekçesini bu ADR'ye bırakmıştı.
- Asistan dış bir dil modeline (v0.1'de Gemini API'nin ücretsiz katmanı) bağlanır. Bu servisin yavaşlaması ya da kapanması siteyi durdurmamalıdır: ziyaretçi alışverişe devam edebilmeli, sohbet penceresi yalnızca bir yedek mesaj göstermelidir.
- İlk yanıt parçasının 3 saniyenin altında gelmesi hedeflenir (NFR-04). Yanıt parça parça (akış olarak) gösterilir.
- v1.0'da belge aramalı yanıtlar (RAG), sipariş durumu sorgulama ve konuşma analizi planlanıyor (ADR-005, pgvector notu).

## Seçenekler

### 1. Monolit içinde C# ile model istemcisi

Assistant modülü model API'sini doğrudan .NET'ten (HttpClient ya da bir SDK) çağırır.

- **Artıları**
  - Tek dağıtım birimi ve tek CI işi kalır; ek servis yönetilmez.
  - Ağ üzerinden bir adım daha olmadığı için gecikme biraz daha azdır.
- **Eksileri**
  - Model ve metin işleme araçları (istem şablonları, değerlendirme betikleri, ileride gömme ve RAG kütüphaneleri) .NET'te Python'a göre çok daha sınırlıdır.
  - Ekipteki veri ve yapay zekâ deneyimi Python'dadır; kod incelemesi ve değerlendirme betikleri bu deneyimden yararlanamaz.
  - Model çağrısındaki bir sorun (bellek, uzun süren istekler) API sürecini doğrudan etkiler.
  - RAG'e geçişte vektör arama ve belge işleme monolitin içine girer.

### 2. Ayrı Python (FastAPI) servisi

`assistant/` klasöründe Python 3.12 + FastAPI servisi. Tarayıcı servise bağlanmaz; yalnızca .NET API, Application'daki `IAssistantClient` arayüzünün Adapter'ı (`PythonAssistantAdapter`) üzerinden çağırır. Servis durumsuzdur ve veritabanına bağlanmaz: SSS kayıtlarını ve konuşma geçmişini her istekte .NET gönderir.

- **Artıları**
  - Python'un model ve metin işleme ekosistemi kullanılır; değerlendirme seti ve betikleri aynı dilde yazılır.
  - Servis çökse ya da yavaşlasa da site çalışır: Adapter 10 saniye içinde ilk parça gelmezse ya da servise ulaşamazsa tek bir yedek mesaj üretir.
  - Model sağlayıcısı yalnızca servisin `LlmClient` arayüzünün arkasında değişir (`ASSISTANT_PROVIDER = gemini | fake`); .NET tarafı etkilenmez.
  - RAG'e geçiş yalnızca servisi etkiler; .NET'teki sözleşme (`chatWithAssistant`) aynı kalabilir.
  - SSS'nin sahibi .NET'teki Assistant modülü olduğu için G9'daki SSS yönetimi değişikliği bir sonraki mesajda yansır; servisin yeniden başlatılması gerekmez.
- **Eksileri**
  - İkinci bir dağıtım birimi, Dockerfile ve CI işi (`assistant`) gerekir.
  - .NET ile servis arasında bir ağ adımı ve iki tarafta akış (SSE) aktarımı vardır.
  - SSS her istekte gönderildiği için istek gövdesi büyür (v0.1'de 20 kayıt; sorun değil).

### 3. Hazır SaaS sohbet botu

Sitenin sayfalarına üçüncü taraf bir sohbet botu (gömülü betik) eklenir; SSS o hizmetin panelinden girilir.

- **Artıları**
  - En hızlı kurulum; arayüz ve barındırma hazırdır.
- **Eksileri**
  - Yanıt kuralları (fiyat ve tarih vermeme, kuralları değiştirmeye çalışan mesajlara uymama) ve log maskeleme tam denetlenemez.
  - SSS iki yerde tutulur; G9'daki admin ekranı kullanılamaz.
  - Ziyaretçi mesajları üçüncü taraf hizmete doğrudan gider; KVKK açısından ayrıca değerlendirme gerekir.
  - Dersin istediği mimari (Adapter, Clean Architecture, sözleşme) gösterilemez; tasarım sistemine uymayan bir pencere çıkar.
  - Ücretsiz katmanların sınırları ve markalaması prototip için uygun değildir.

## Karar

Asistan ayrı bir Python 3.12 + FastAPI servisi olarak yazılır (`assistant/`). Servis `127.0.0.1:8001`'de dinler, veritabanına bağlanmaz ve yalnızca .NET API tarafından `PythonAssistantAdapter` ile çağrılır. Tarayıcı yalnızca `POST /api/assistant/chat` ucunu bilir.

## Gerekçe

- **Ekosistem ve ekip:** Model çağrısı, istem kuralları ve 20 soruluk değerlendirme seti (g8-10) Python'da daha kısa ve okunur yazılır; ekipteki veri ve yapay zekâ deneyimi Python'dadır.
- **Dayanıklılık:** Adapter, servisin kapalı olmasını ya da geç yanıt vermesini istisna olarak değil yedek mesaj (`event: fallback`, 200) olarak ele alır; sitenin geri kalanı etkilenmez. Bu davranış entegrasyon testleriyle denetlenir.
- **Değişebilirlik:** Model sağlayıcısının ve ileride RAG'in değişmesi yalnızca servisi etkiler; .NET'teki `IAssistantClient` ve API sözleşmesi aynı kalır.
- **Sınırların korunması:** SSS'nin sahibi Assistant modülüdür; servis durumsuz olduğu için iki ayrı veri kaynağı oluşmaz.
- Seçenek 1 tek dağıtım birimi avantajı sağlasa da Python ekosisteminden ve dayanıklılık sınırından vazgeçmek demektir. Seçenek 3 yanıt kurallarının ve verinin denetimini dışarıya verir.

## Sonuçlar

### Olumlu

- Asistan servisi bağımsız geliştirilir ve test edilir; CI'da anahtarsız, kurallı sahte sağlayıcıyla (`fake`) çalışır.
- Servis kapalıyken sohbet yedek mesaj alır, site çalışmaya devam eder.
- Model sağlayıcısı yapılandırmayla değişir (`ASSISTANT_PROVIDER`, `GEMINI_MODEL`); anahtar yalnızca `assistant/.env`'dedir.

### Olumsuz

- İkinci bir dağıtım birimi (`assistant` konteyneri) ve CI işi vardır; docker-compose'a servis eklenmiştir.
- Yanıt iki kez akış olarak aktarılır (servis → .NET → tarayıcı); iki tarafta da tamponlama kapatılmalıdır.
- Servis veritabanına bağlanmadığı için SSS her istekte gönderilir; kayıt sayısı büyürse (yüzlerce) istek boyutu ve istem uzunluğu yeniden değerlendirilmelidir.

### Takip edilecekler

- İlk yanıt parçası süresi (NFR-04) için hedef 3 saniyenin altıdır. Ölçüm gerçek modelle yerelde yapılır ve g8-10'dan sonra `docs/scrum/g8-degerlendirme.md`'den bu ADR'ye eklenir; henüz ölçülmedi.
- G9: asistanın aç/kapa ayarı `Assistant:Enabled` yapılandırmasından `site_settings`'e taşınır; sistem durumu ekranı servisin `GET /health` ucunu kullanır.
- G10: asistan konteyneri dağıtım diyagramına ve mimari rapora eklenir; sıralı diyagram `docs/uml/seq-assistant.puml`.
- v1.0: RAG (pgvector, ADR-005), sipariş durumu sorgulama, konuşma analizi ve Esra'ya canlı devretme bu servisin içinde planlanır.
