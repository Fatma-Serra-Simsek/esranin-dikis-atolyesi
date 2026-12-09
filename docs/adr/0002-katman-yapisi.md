# ADR-002: Katman yapısı

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-07
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- İş kuralları (sipariş durumları, teklif, ölçü doğrulama) projenin en değerli kısmıdır.
- Dış servisler (iyzico, e-posta, dosya depolama, LLM) değişebilir.
- Tasarım desenleri ve test edilebilirlik ders için önemlidir.

## Seçenekler

### 1. Klasik N-katman (UI-Business-Data)

- **Artıları**
  - Yaygın bilinir, öğrenmesi kolaydır.
  - Az dosya ve arayüzle başlanır.
- **Eksileri**
  - İş katmanı veri katmanına bağlıdır; iş kurallarının veritabanından ayrı test edilmesi zorlaşır.
  - Dış servis ya da veritabanı değişikliği iş koduna yansır.

### 2. Clean Architecture

- **Artıları**
  - Bağımlılıklar içe doğrudur; iş kuralları veritabanı ve dış servis olmadan test edilir.
  - Dış servisler Adapter arkasında kalır, değiştirilmeleri iş kurallarını etkilemez.
  - Katmanlar klasör yapısında görünür, anlatılması kolaydır.
- **Eksileri**
  - Daha fazla dosya ve arayüz gerekir (başlangıç maliyeti).
  - Basit bir işlem bile birden çok katmana dokunur.

### 3. Dikey dilim (vertical slice)

- **Artıları**
  - Bir özelliğin tüm kodu bir aradadır; özellik eklemek hızlıdır.
  - Özellikler birbirinden bağımsız değişir.
- **Eksileri**
  - Katmanlar klasör yapısında görünmez; bağımlılık yönünü anlatmak ve denetlemek zorlaşır.
  - Ortak iş kuralları dilimler arasında tekrarlanabilir.

## Karar

**Clean Architecture** kullanılacak; dört katman: **Domain, Application, Infrastructure, Api**. Her katmanın içinde modül klasörleri bulunur.

## Gerekçe

- Bağımlılıklar içe doğrudur ve Domain hiçbir şeye bağlı değildir; bu yüzden iş kuralları veritabanı ve dış servis olmadan test edilir.
- Dış servisler Adapter arkasında kalır.
- Katmanlar klasör yapısında görünür olduğu için anlatılması kolaydır.

### Katmanlar ve izin verilen referanslar

Oklar proje referansıdır; gösterilmeyen yönde referans verilemez.

```plantuml
@startuml
skinparam packageStyle rectangle

package "EsraAtolye.Api" as Api
package "EsraAtolye.Infrastructure" as Infrastructure
package "EsraAtolye.Application" as Application
package "EsraAtolye.Domain" as Domain

Api --> Application
Api --> Infrastructure
Infrastructure --> Application
Application --> Domain
@enduml
```

| Proje | Referans verdiği projeler |
| --- | --- |
| `EsraAtolye.Domain` | Yok |
| `EsraAtolye.Application` | Domain |
| `EsraAtolye.Infrastructure` | Application |
| `EsraAtolye.Api` | Application, Infrastructure |

## Sonuçlar

### Olumlu

- İş kuralları hızlı birim testleriyle sınanabilir.
- Dış servis değişikliği Infrastructure içinde kalır.
- Katman kuralı `EsraAtolye.ArchitectureTests` projesiyle denetlenir ve CI'da çalışır.

### Olumsuz

- Daha fazla dosya ve arayüz yazılır; başlangıç maliyeti yüksektir.

### Takip edilecekler

- Bu ADR yazıldığında modül klasörleri Domain, Application ve Infrastructure projelerinde var; Api projesinde henüz yok.
