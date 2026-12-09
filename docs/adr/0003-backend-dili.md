# ADR-003: Backend dili ve çatısı

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-07
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Ders, nesne yönelimli bir dil şartı koyuyor.
- Ekipte C# deneyimi var.
- 6 ay sonra ürünün bakımı sürecek.
- Ticari lisans maliyeti olmamalı.

## Seçenekler

### 1. C# / .NET 10 (ASP.NET Core)

- **Artıları**
  - Katı nesne yönelimli dildir; arayüzler ve desenler kodda açıkça görünür.
  - Bağımlılık enjeksiyonu yerleşiktir.
  - .NET 10 uzun süreli desteklidir (Kasım 2028'e kadar).
  - Ekipte deneyim vardır; EF Core ile PostgreSQL desteği bulunur.
- **Eksileri**
  - Ön yüzden farklı bir dildir; iki proje ve bir API sözleşmesi gerekir.
  - Yaygın bazı kütüphaneler (MediatR, AutoMapper) ticari lisansa geçmiştir.

### 2. Java / Spring Boot

- **Artıları**
  - Nesne yönelimli dil şartını karşılar.
  - Olgun ve yaygın bir ekosistemi vardır.
- **Eksileri**
  - Ekipte deneyim olmadığı için geliştirmeyi yavaşlatır.
  - Ön yüzden farklı bir dildir.

### 3. TypeScript / NestJS

- **Artıları**
  - Ön yüz ve backend aynı dille yazılır.
  - Bağımlılık enjeksiyonu yerleşiktir.
- **Eksileri**
  - "Nesne yönelimli dil" şartını karşılayıp karşılamadığı tartışmaya açıktır.
  - Ekibin C# deneyiminden yararlanılamaz.

## Karar

**C# / .NET 10 (LTS) ve ASP.NET Core Web API** kullanılacak.

## Gerekçe

- C# katı nesne yönelimli bir dildir; yerleşik bağımlılık enjeksiyonu, arayüzler ve desenler kodda açıkça görünür.
- .NET 10'un desteği Kasım 2028'e kadar sürer; 6 ay sonraki bakım dönemini kapsar.
- Ekibin C# deneyimi vardır.
- EF Core ile PostgreSQL desteği vardır.
- NestJS tek dil avantajı sağlar ama dil şartında tartışmaya açıktır; Spring Boot ise deneyim olmadığı için yavaşlatır.

## Sonuçlar

### Olumlu

- Ders şartı tartışmasız karşılanır ve ekip bildiği dille başlar.

### Olumsuz

- Ön yüz ayrı bir React projesi olur; iki proje arasında API sözleşmesi gerekir ([docs/api/openapi.yaml](../api/openapi.yaml)).
- MediatR ve AutoMapper 2025'te ticari lisansa geçtiği için kullanılmaz; mediator ve eşleme kendimiz yazılır.

### Takip edilecekler

- API sözleşmesi ile kodun uyumu korunur.
- .NET 10'un destek bitiş tarihi (Kasım 2028) izlenir.
