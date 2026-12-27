# ADR-006: Fiyatlandırma

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-27
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Özel dikimde her sipariş farklıdır: model, seçenekler, kumaş ve müşterinin ölçüleri değişir. Kumaş tüketimi ve işçilik modelden modele, hatta aynı modelde bedenden bedene değişir.
- Gereksinimler fiyat konusunda üç kural koyar: özel dikim fiyatı otomatik hesaplanmaz ve müşteriye tahmini fiyat gösterilmez (BR-01); teklif talebine en geç 24 saat içinde yanıt verilmesi hedeflenir (BR-02); verilen teklif 3 gün geçerlidir (BR-03).
- Müşteri aynı alışverişte hazır ürün de alabilir ve tek ödemede bitirmek ister. G5'te sepet, sipariş ve ödeme altyapısı iki satır türüne (hazır ürün ve özel dikim) göre kurulmuştur (17 Aralık kararı).
- Kargo ücreti ve ücretsiz kargo eşiği Esra'nın zaman zaman değiştirdiği değerlerdir (kampanya). Bu değişiklik verilmiş teklifleri etkilememelidir.
- Model ve beden için metraj hesabı (FR-4.6) v1.0 kapsamındadır; MVP'de yoktur.

## Seçenekler

Karar iki sorudan oluşur: ürünün fiyatı nasıl belirlenir, kargo nerede eklenir.

### Ürünün fiyatı

#### 1. Otomatik fiyat (kumaş metresi ve işçilik formülü)

Fiyat, modelin metrajı, seçilen kumaşın metre fiyatı ve modele göre sabit bir işçilik bedeliyle hesaplanır.

- **Artıları**
  - Müşteri fiyatı anında görür; beklemez.
  - Esra'nın her talebe tek tek bakması gerekmez.
- **Eksileri**
  - BR-01 ile çelişir.
  - Metraj hesabı (FR-4.6) MVP'de yoktur; formülün dayanağı olmaz.
  - Seçenekler (yaka, kol, astar) ve beden işçiliği her zaman aynı oranda değiştirmez; yanlış fiyat ya Esra'yı zarara sokar ya müşteriyi kaçırır.

#### 2. Tahmini fiyat, sonradan kesin fiyat

Müşteriye talep anında bir fiyat aralığı gösterilir; Esra talebi inceleyip kesin fiyatı verir.

- **Artıları**
  - Müşteri baştan bir fikir edinir.
- **Eksileri**
  - BR-01 ile çelişir.
  - Kesin fiyat tahminden yüksek çıktığında müşteri kendini aldatılmış hisseder; güven zedelenir.
  - Tahmin için yine bir formül gerekir; birinci seçeneğin eksikleri sürer.

#### 3. Atölye yöneticisinin teklifi

Müşteri tasarımını ve ölçülerini gönderir; Esra panelden fiyat, teslim süresi ve not içeren bir teklif verir. Müşteri teklifi onaylar ya da reddeder.

- **Artıları**
  - BR-01 ile uyumludur; fiyatı işi bilen kişi verir.
  - Esra ölçüye ve seçeneklere bakarak işin zorluğunu fiyata yansıtabilir.
  - Teklif durumları (AwaitingQuote, Quoted, Approved, Expired) özel sipariş yaşam döngüsünde zaten vardır (ADR-007).
- **Eksileri**
  - Müşteri fiyatı görmek için beklemek zorundadır (24 saat hedefi, BR-02).
  - Esra'nın panele düzenli bakması gerekir; bunun için yeni talep e-postası ve panelde 24 saati geçen talep vurgusu gerekir.

### Kargonun yeri

#### A. Teklife kargo dahil

Esra'nın verdiği fiyat kargoyu da kapsar.

- **Artıları**
  - Özel dikimde ayrı bir kargo hesabı gerekmez.
- **Eksileri**
  - Esra her teklifte kargoyu ayrıca düşünmek zorunda kalır.
  - Müşteri aynı anda hazır ürün aldığında kargo iki kez ödenir ya da elle düzeltilmesi gerekir.
  - Kargo ücreti ya da kampanya değişince verilmiş tekliflerin kargo payı eski kalır.

#### B. Ayrı ödeme

Özel dikimin kargosu, ürün hazır olunca ayrı bir ödemeyle alınır.

- **Artıları**
  - Teklif yalnızca ürünü kapsar.
- **Eksileri**
  - Müşteri iki kez ödeme yapar; ikinci ödeme unutulabilir ya da reddedilebilir.
  - İkinci bir ödeme akışı, iade kuralı ve bildirim gerekir.

#### C. Sepette ortak hesap

Onaylanan özel dikim sepete eklenir; kargo, hazır ürünlerle birlikte sepette Esra'nın panelden belirlediği ücret ve eşikle hesaplanır.

- **Artıları**
  - Tek ödeme; hazır ürün ve özel dikim aynı siparişte.
  - Kargo kampanyası değişince teklifler etkilenmez.
  - G5'teki kargo hesabı (gönderim başına ücret, eşik) yeniden kullanılır.
- **Eksileri**
  - Sepet iki satır türünü ve iki gönderim türünü bilmelidir: hazır ürünler özel dikimi bekleyebilir ya da önce gidebilir.
  - İptal ve iade kalem bazında olmalıdır; bir kısmın iptali diğerini etkilememelidir.

## Karar

- Özel dikim fiyatını Esra teklifle belirler (seçenek 3). Teklif yalnızca ürünün fiyatıdır; panelde fiyat formunda "Kargo hariç; kargo sepette hesaplanır" yazar. Müşteriye tahmini fiyat gösterilmez (BR-01).
- Teklif fiyatı 0'dan büyük ve en fazla 1.000.000 TL'dir, iki ondalık basamaklıdır; teslim süresi 1–120 gündür. Teklif `validUntil = teklif anı + Tailoring:QuoteValidityDays` (varsayılan 3 gün) süresince geçerlidir. Quoted durumunda Esra yeni teklif verebilir; son teklif geçerlidir.
- Müşteri teklifi onaylayınca fiyat kilitlenir. Onaylanan özel sipariş sepete eklenir (seçenek C); geçerlilik süresi dolsa da onaylanmış sipariş sepete eklenip ödenebilir.
- Kargo sepette hesaplanır. Ücret ve ücretsiz kargo eşiği Ordering modülündeki `ordering.shipping_settings` tablosunda durur; Esra (Workshop) ve Admin panelden değiştirir. Sepette hem hazır ürün hem özel dikim varsa müşteri ödeme özetinde seçer:
  - **Together** (Hepsi birlikte gelsin): tek gönderim, tek ücret; eşik sepet toplamına bakar. Hazır ürünler özel dikimi bekler.
  - **Separate** (Hazır ürünler önce gelsin): iki gönderim, iki ücret; eşik her gönderimin tutarına bakar.
- Siparişin kargo ücreti verildiği andaki ayarla hesaplanır; ayar sonradan değişse de sipariş değişmez.

## Gerekçe

- Kumaş tüketimi ve işçilik modelden modele değişir; yanlış bir otomatik ya da tahmini fiyat müşteri güvenini zedeler. BR-01 bu yüzden konmuştur.
- Müşteri aynı anda hazır ürün de alabilir ve tek ödemede bitirmek ister; kargoyu sepette hesaplamak iki kez kargo ödemeyi ve ikinci ödeme akışını önler.
- Kargo kampanyaları değiştikçe verilmiş teklifler etkilenmemelidir; teklif yalnızca ürünü kapsadığı için kampanya yalnızca sepete yansır.
- Sepet ve sipariş altyapısı G5'te iki satır türüne göre kurulduğu için bu karar yeni bir ödeme akışı gerektirmez.

## Sonuçlar

### Olumlu

- Tek ödeme akışı; özel dikim satırı G5'teki checkout ve iyzico ödemesinden geçer (seq-quote diyagramı).
- Kargo kampanyası tek yerden yönetilir; teklifler kampanyadan bağımsızdır.
- Hazır ürün ve özel dikim aynı siparişte olsa da ayrı izlenir: Order'ın durumu hazır ürün kısmının, CustomOrder'ın durumu özel dikimin durumudur.

### Olumsuz

- Müşteri fiyatı görmek için teklifi beklemek zorundadır. 24 saat hedefi (BR-02) için Esra'ya yeni talep e-postası gider ve Teklifler ekranında 24 saati geçen talep vurgulanır.
- Teklif 3 gün geçerlidir (BR-03); süresi dolan teklif onaylanamaz (409 Tailoring.QuoteExpired), müşteri yeni teklif ister.
- Sepette iki satır türü (hazır ürün, özel dikim) ve iki gönderim türü (Together, Separate) vardır; kargo ücreti gönderim başınadır.
- İptal ve iade kalem bazındadır: iyzico'da yalnızca iptal edilen kısmın kalemleri iade edilir; bir gönderimin bütün kalemleri iptal edilince o gönderimin kargo kalemi de iade edilir. Ödeme anında artık Approved olmayan özel sipariş varsa yalnızca o kalem iade edilir.

### Takip edilecekler

- v1.0'da metraj hesabı (FR-4.6) Esra'ya teklif verirken yardımcı bilgi olarak gösterilebilir; fiyatın yerine geçmez.
- Teklif geçerlilik süresi G9'daki site ayarlarına bağlanana kadar `Tailoring:QuoteValidityDays` yapılandırmasından okunur.
- Kargo dışındaki kampanya türleri (indirim kodu vb.) v1.0'dadır.
