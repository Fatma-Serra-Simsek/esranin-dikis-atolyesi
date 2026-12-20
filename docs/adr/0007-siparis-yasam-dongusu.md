# ADR-007: Özel sipariş yaşam döngüsü

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-20
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Özel siparişin on bir durumu vardır: AwaitingQuote, Quoted, Approved, Paid, Cutting, Sewing, Shipped, Completed, Rejected, Cancelled, Expired (sözleşmedeki `CustomOrderStatus`).
- Her durumda izinli işlemler farklıdır. Teklif yalnızca AwaitingQuote ve Quoted'da verilir; süresi dolmuş teklif onaylanamaz; kesime başlandıktan sonra iptal yoktur (BR-05, BR-06); Shipped'e takip numarası olmadan geçilmez (FR-5.5, FR-5.6).
- Geçişler G6'da domain'e (g6-05), uçları G7'de (teklif, onay, ödeme, durum güncelleme) yazılır. Yeni durum eklemek (ör. v1.0'da müşterinin iptali, FR-5.11) mevcut kuralları bozmamalıdır.
- Kural ihlali kullanıcıya anlaşılır bir hata olarak dönmelidir (FR-12.1); istisna fırlatmak yerine domain'deki `Result` tipi kullanılır.

## Seçenekler

### 1. Enum ve switch

`CustomOrder` her metotta `switch (Status)` ile izinli durumları denetler.

- **Artıları**
  - En az sınıf; kural bir bakışta tek dosyadadır.
- **Eksileri**
  - On bir durum ve on işlem ile her metotta uzun switch'ler oluşur; aynı kural birkaç yerde tekrarlanır.
  - Yeni durum eklemek bütün metotlara dokunmayı gerektirir; unutulan bir dal sessizce yanlış geçişe izin verir.

### 2. State deseni

Her durum `ICustomOrderState`'i uygulayan bir sınıftır. `CustomOrder` işi o anki durum nesnesine devreder. İzin verilmeyen işlemler ortak temel sınıfta hata döner.

- **Artıları**
  - Her durumun kuralları kendi sınıfındadır; yeni durum yeni bir sınıf demektir, diğerleri değişmez.
  - Varsayılan davranış "izin yok" olduğu için unutulan bir geçiş açık kalmaz.
  - Dersin istediği tasarım desenlerinden biri kodda gerçekten iş görür.
- **Eksileri**
  - Sınıf sayısı artar (on bir durum sınıfı, temel sınıf, kayıt sınıfı).

### 3. Workflow kütüphanesi (ör. Stateless)

Geçişler bir kütüphanenin yapılandırmasıyla tanımlanır.

- **Artıları**
  - Geçiş tablosu tek yerde; kütüphane diyagram da üretebilir.
- **Eksileri**
  - Domain katmanına dış bağımlılık girer (ADR-002: Domain hiçbir şeye bağlı değildir; NFR-18).
  - Durum başına farklı doğrulamalar (teklif süresi, takip numarası) yine özel kod ister.

## Karar

**State deseni.** `backend/src/EsraAtolye.Domain/Tailoring/States` altında:

- `ICustomOrderState`: on işlem (ProvideQuote, Approve, Reject, Expire, Cancel, MarkPaid, StartCutting, StartSewing, Ship, Complete).
- `CustomOrderStateBase`: her işlemin varsayılanı `Tailoring.InvalidStatusTransition` hatasıdır.
- On bir durum sınıfı (`AwaitingQuoteState` … `ExpiredState`) yalnızca kendi izinli işlemlerini ezer.
- `CustomOrderStateRegistry.For(status)`: veritabanındaki `status` değerinden durum nesnesini verir. Durum nesneleri durumsuzdur ve paylaşılır.
- `CustomOrder` durum için switch ya da if-else içermez; her geçişte durum geçmişine (`CustomOrderStatusChange`) satır ve `CustomOrderStatusChanged` olayı ekler.

Geçişlerin tamamı [durum makinesi diyagramındadır](../uml/state-custom-order.png); sınıflar [Tailoring sınıf diyagramındadır](../uml/class-tailoring.png).

## Gerekçe

- On bir durum ve her durumda farklı izinli işlem (BR-05, BR-06) için en okunur ve en güvenli yapı durum başına bir sınıftır.
- Yeni bir durum ya da işlem eklemek mevcut durum sınıflarını değiştirmez; varsayılan "izin yok" davranışı güvenli taraftır.
- Domain dış pakete bağımlı kalmaz (ADR-002).

## Sonuçlar

- **Olumlu:** Kurallar test edilebilir: her durum için izinli ve izinsiz işlemler tablo tabanlı birim testleriyle denenir (g6-05, g6-22). G7 uçları yalnızca `CustomOrder` metotlarını çağırır.
- **Olumsuz:** Durum sınıfı sayısı fazladır; diyagram ve README bu yüzden ayrı tutulur.
- **Takip edilecekler:**
  - Süresi dolan teklifi otomatik Expired yapan arka plan işi v1.0'dadır (FR-5.8). v0.1'de süresi dolmuş teklif `Approve`'da `Tailoring.QuoteExpired` ile reddedilir (409).
  - Sistem işlemlerinde durum geçmişindeki `changed_by` sütununa kimin yazılacağı v1.0'da kararlaştırılacak.
  - Müşterinin kendi iptali (FR-5.11) v1.0'da yeni bir işlem olarak eklenecek.
