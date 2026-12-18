# ADR-012: Modüller arası iletişim

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-18
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Backend modüler monolittir (ADR-001) ve modüller iş alanlarıdır (ADR-013). Modüller birbirinin veritabanı tablolarına doğrudan dokunmamalıdır.
- G5'teki satın alma akışı ilk kez birkaç modülü birlikte çalıştırır: Cart (sepet), Catalog (fiyat ve stok), Ordering (adres, sipariş, checkout), Payments (iyzico ödemesi), Identity (müşterinin adı ve e-postası) ve Notifications (sipariş e-postaları).
- Bu akışta iki tür ihtiyaç vardır:
  - **Anında cevap gereken çağrılar.** Checkout sırasında sepet satırları, güncel fiyat ve stok okunmalıdır. Ödeme geri dönüşünde stok düşürülmeli, sipariş Paid yapılmalı ve sepet boşaltılmalıdır. Sonuç beklenmeden akış ilerleyemez.
  - **Yan etkiler.** Sipariş ödendikten sonra müşteriye ve Esra'ya e-posta gider. E-postanın başarısız olması ödemeyi geri almamalıdır.
- Geri dönüşteki stok düşümü, sipariş ve ödeme güncellemesi ile sepetin boşalması birlikte kaydedilmelidir. Yoksa ödemesi alınmış ama stoğu düşmemiş bir sipariş kalabilir (G1 kontrolü, sorun 4).
- Kapsam iskeletindeki ADR tablosu kararı "Süreç içi domain olayları; kuyruk v1.0'da gerekirse" olarak önceden belirlemişti. G5'te bu kararın anında cevap gereken çağrılar için yetmediği görüldü.

## Seçenekler

### 1. Başka modülün sınıflarını doğrudan çağırmak

Ordering, Cart'ın ve Catalog'un servislerini, repository'lerini ya da `DbSet`'lerini doğrudan kullanır.

- **Artıları**
  - En az kodla çalışır; ek arayüz gerekmez.
- **Eksileri**
  - Modül sınırı yalnızca kâğıt üzerinde kalır. Bir modülün iç yapısı değişince onu kullanan bütün modüller değişir.
  - Bir modülün tablolarına başka modül dokunur; ADR-001'deki kurala aykırıdır.
  - Modül ileride ayrı bir servise ayrılmak istenirse bütün çağrılar yeniden yazılır.

### 2. Application'daki arayüzler ve süreç içi domain olayları

Her modül, başka modüllerin ihtiyacını `Application/<Modül>` altındaki dar arayüzlerle açar; uygulaması kendi Infrastructure klasöründedir. Yan etkiler için aggregate'ler domain olayı kaydeder; olaylar kayıttan sonra aynı süreçte yayımlanır.

- **Artıları**
  - Modüller yalnızca birbirinin arayüzünü bilir; tablolar ve iç sınıflar gizli kalır.
  - Bütün modüller aynı `AppDbContext` ve `IUnitOfWork`'ü kullandığı için birden çok modülün değişikliği tek `SaveChanges`'ta, tek işlemde kaydedilir.
  - Ek altyapı (broker, ayrı süreç) gerekmez; testlerde arayüzler kolayca sahtelenir.
- **Eksileri**
  - Her modüller arası ihtiyaç için bir arayüz ve uygulama yazılır.
  - Olay işleyicisi başarısız olursa yeniden deneme yoktur; olay kaybolabilir.

### 3. Mesaj kuyruğu (ör. RabbitMQ)

Modüller birbirine mesaj gönderir; tüketiciler mesajları sırayla ve yeniden deneyerek işler.

- **Artıları**
  - Teslim garantisi ve yeniden deneme hazır gelir; yan etkiler kaybolmaz.
  - Modüller zamansal olarak da birbirinden bağımsız olur; ayrı servise ayrılmaya hazırdır.
- **Eksileri**
  - Checkout gibi anında cevap gereken çağrılara uygun değildir; istek-cevap deseni kuyrukta karmaşıklaşır.
  - Stok, sipariş ve ödemenin tek işlemde kaydedilmesi kaybolur; tutarlılık için saga ya da telafi adımları gerekir.
  - Yeni bir altyapı bileşeni (kurulum, izleme, Docker Compose servisi) ve öğrenme yükü getirir; 10 günlük prototip için ağırdır.

## Karar

**Seçenek 2: Application'daki arayüzler ve süreç içi domain olayları** kullanılacak.

- **Anında cevap gereken çağrılar** için `Application/<Modül>` altındaki arayüzler kullanılır. G5'teki arayüzler:

  | Arayüz | Açan modül | Kullanan | Ne için |
  | --- | --- | --- | --- |
  | `ICartReader` | Cart | Ordering (`CheckoutFacade`) | Kullanıcının sepet satırlarını okumak |
  | `ICartWriter` | Cart | Ordering (`OrderingPaymentOutcomeHandler`) | Ödeme başarılı olunca sepeti boşaltmak |
  | `IProductVariantLookup` | Catalog | Cart, Ordering | Ad, beden, fiyat, stok, görsel ve satışta mı bilgisi |
  | `ICatalogStock` | Catalog | Ordering (`OrderingPaymentOutcomeHandler`) | Stoğu düşürmek ve products önbelleğini temizlemek |
  | `IUserContactLookup` | Identity | Ordering, Notifications | Müşterinin adı soyadı ve e-postası |
  | `IPaymentService` | Payments | Ordering (`CheckoutFacade`) | Ödeme kaydı oluşturup iyzico formunu başlatmak |
  | `IPaymentOutcomeHandler` | Payments açar, Ordering uygular | Payments (`HandlePaymentCallbackCommandHandler`) | Geri dönüşte ödeme sonucunu siparişe uygulamak |
  | `IOrderReader` | Ordering | Notifications (`OrderPaidEmailHandler`) | E-posta için sipariş ayrıntısını okumak |

  `IPaymentOutcomeHandler` bağımlılığı tersine çevirir: Payments, Ordering'i bilmez; Ordering, Payments'ın tanımladığı arayüzü uygular. G7'de özel dikim de aynı arayüzle bağlanır.

- **Yan etkiler** için süreç içi domain olayları kullanılır. Aggregate olayı kaydeder; `UnitOfWork.SaveChangesAsync` kayıt başarılı olduktan sonra olayları `IDispatcher.Publish` ile yayımlar; işleyiciler `IDomainEventHandler<TEvent>` arayüzünü uygular. G5'teki örnek: `Order.MarkPaid` → `OrderPaid` olayı → `OrderPaidEmailHandler` müşteriye sipariş özetini, Esra'ya yeni sipariş bildirimini gönderir. Kayıt başarısız olursa olay yayımlanmaz.
- Kapsam iskeletindeki karar ("Süreç içi domain olayları; kuyruk v1.0'da gerekirse") korunur ve anında cevap gereken çağrılar için arayüzlerle netleştirilir. Kapsam iskeletindeki satırı takım lideri buna göre günceller.
- Mesaj kuyruğu v0.1'de kullanılmaz; v1.0'da gerekirse yeni bir ADR ile değerlendirilir.

## Gerekçe

- Tek veritabanı ve tek kayıt sayesinde stok, sipariş ve ödeme her zaman tutarlıdır. Geri dönüşte stok düşümü, sipariş Paid, ödeme Succeeded ve sepetin boşalması aynı `SaveChanges`'ta kaydedilir; çakışmada işlem bir kez yeniden denenir ve stok hiçbir durumda eksiye düşmez.
- Modüller birbirinin tablolarına dokunmaz; Cart ve Ordering, Catalog tablolarını yalnızca `IProductVariantLookup` ve `ICatalogStock` üzerinden kullanır. Bir modülün iç yapısı değişince yalnızca o modülün arayüz uygulaması değişir.
- E-posta gibi yan etkiler olaylarla ayrıldığı için Ordering, Notifications'ı bilmez. Yeni bir yan etki (ör. G7'deki durum e-postaları) mevcut koda dokunmadan yeni bir işleyiciyle eklenir.
- Kuyruk, prototipin ölçeğinde getirdiğinden fazlasını götürür: tek işlem tutarlılığı kaybolur ve ek altyapı gerekir.

## Sonuçlar

- **Olumlu**
  - Satın alma akışı tek işlemde tutarlıdır; modül sınırları arayüzlerle görünür hâle gelir.
  - Arayüzler testlerde sahtelenebilir; modüller ayrı ayrı test edilir.
  - Bir modül ileride servise ayrılırsa yalnızca arayüzün uygulaması (ör. HTTP istemcisi) değişir.
- **Olumsuz**
  - Olay işleyicisi başarısız olursa yeniden deneme yoktur; e-posta kaybolabilir. `OrderPaidEmailHandler` hatayı loglar ve istisna fırlatmaz; ödeme geri alınmaz.
  - Her modüller arası ihtiyaç için yeni bir arayüz ve uygulama yazmak gerekir.
- **Takip edilecekler**
  - Outbox deseni (olayların aynı işlemde tabloya yazılıp sonra yeniden denenerek işlenmesi) v1.0'da değerlendirilir.
  - Modül sınırı kuralının mimari testi ADR-001'in takibindedir; `ArchitectureTests` şu an yalnızca katman kurallarını denetliyor.
  - Kapsam iskeletindeki ADR-012 satırı takım lideri tarafından bu karara göre güncellenir.
