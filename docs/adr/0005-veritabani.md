# ADR-005: Veritabanı

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-12
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Verinin çoğu ilişkiseldir: kullanıcı, sipariş, sipariş kalemi, teklif, stok, kategori ve kumaş birbirine bağlıdır; stok ve ödeme gibi işlemler tutarlı olmalıdır (işlem/transaction).
- Bazı alanlar siparişin o anki halini saklamalıdır: teslimat adresi ve ölçüler sipariş anındaki kopyalarıyla tutulur (snapshot); sonradan değişen profil eski siparişi etkilemez.
- Modüler monolitte her modülün verisi ayrı tutulmalıdır; bir modül diğerinin tablolarına doğrudan erişmez (ADR-001, ADR-013).
- v1.0'da yapay zekâ asistanı kumaş ve ders içeriğinde vektör arama (RAG) yapacak (FR-9.4).
- Bütçe: ücretsiz katmanlar ve öğrenci lisansları önceliklidir; herkes yerelde Docker Compose ile tek komutla çalıştırabilmelidir (NFR-21).
- Backend EF Core kullanır (ADR-003).

## Seçenekler

### 1. PostgreSQL

- **Artıları**
  - Açık kaynak ve ücretsizdir; resmi Docker imajı vardır.
  - İlişkisel ve işlem tutarlılığı güçlüdür.
  - `jsonb` ile anlık görüntü alanları sorgulanabilir biçimde saklanır.
  - Şemalar (schema) ile modül başına ayrı alan açılabilir.
  - pgvector eklentisiyle aynı veritabanında vektör arama yapılır; ayrı bir vektör veritabanı gerekmez.
  - EF Core için olgun sağlayıcısı vardır (Npgsql).
- **Eksileri**
  - Ekipte SQL Server kadar yaygın deneyim yoktur.
  - Ad kuralları (snake_case) .NET'in PascalCase alışkanlığından farklıdır; eşleme kuralı gerekir.

### 2. SQL Server

- **Artıları**
  - .NET ve EF Core ile en uyumlu, ekipçe bilinen veritabanıdır.
  - Yönetim araçları güçlüdür.
- **Eksileri**
  - Üretimde lisans maliyeti vardır; ücretsiz sürümün (Express) boyut ve kaynak sınırları bulunur.
  - Linux Docker imajı ağırdır; geliştirici makinelerinde kaynak tüketir.
  - Yerleşik vektör arama desteği v1.0 planı için PostgreSQL + pgvector kadar olgun ve ücretsiz değildir.

### 3. MongoDB

- **Artıları**
  - Esnek belge modeli; tasarım ve ölçü gibi değişken yapıları kolay saklar.
  - Ücretsiz sürümü ve Docker imajı vardır.
- **Eksileri**
  - Sipariş, teklif ve stok gibi ilişkili veride birleştirme (join) ve bütünlük kuralları uygulama koduna kalır.
  - Çok belgeli işlemler mümkün olsa da ilişkisel veritabanları kadar doğal değildir.
  - EF Core sağlayıcısı sınırlıdır; migration yaklaşımı yoktur.

## Karar

**PostgreSQL** kullanılacak (yerelde Docker Compose ile PostgreSQL 17, veritabanı adı `esra_atolye`).

## Gerekçe

- Verinin çoğu ilişkiseldir (sipariş, teklif, stok); işlem tutarlılığı gerekir.
- `jsonb` ile adres ve ölçü gibi anlık görüntü alanları ayrı tablo açmadan saklanır.
- v1.0'da pgvector ile RAG aynı veritabanında yapılır; ek bir sistem gerekmez.
- Ücretsizdir ve Docker'da tek komutla ayağa kalkar.

## Sonuçlar

### Olumlu

- Her modülün tabloları modül adının snake_case halindeki ayrı bir şemada durur (ör. Identity tabloları `identity` şemasında); modül sınırı veritabanında da görünür (ADR-013).
- Veri modeli `docs/uml/er.puml` ve `docs/uml/er-tablo-sozlugu.md` ile belgelenir; değişiklikler EF Core migration'larıyla yapılır.

### Olumsuz

- Tablo ve sütun adları snake_case olduğu için EF Core'da ad eşleme kuralı (EFCore.NamingConventions) kullanılır.
- Modüller arası sorgu (join) yapılamaz; başka bir modülün verisi arayüzler ve domain olaylarıyla alınır.

### Takip edilecekler

- v1.0'da pgvector eklentisi ve RAG için tablo tasarımı (asistan servisiyle birlikte, [ADR-010](0010-asistan-servisinin-konumu.md)).
- v1.0'da günlük yedek ve erişilebilirlik hedefi (NFR-19).
