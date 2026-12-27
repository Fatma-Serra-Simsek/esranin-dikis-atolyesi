# Veri modeli taslağı — tablo sözlüğü (v0.1)

Bu sözlük [`er.puml`](er.puml) diyagramıyla birlikte güncellenir. Diyagramın görüntüsü: [`er.png`](er.png).

## Modelleme kuralları

- Tablo ve sütun adları İngilizce, `snake_case`; tablo adları çoğul (`products`).
- Birincil anahtar `id` (`uuid`). Para `numeric(10,2)`, zaman `timestamptz`, durumlar metin (ör. `AwaitingQuote`).
- Her tablo bir modüle aittir; modül adları [Modül haritasıyla (ADR-013)](../adr/0013-modul-haritasi.md) aynıdır.
- Aynı modül içindeki ilişkiler gerçek yabancı anahtardır. Modüller arası bağlarda yalnızca id saklanır, veritabanında FK kısıtı tanımlanmaz; diyagramda kesikli çizgiyle, bu sözlükte **FK (modül dışı)** olarak gösterilir.
- Siparişte ürün adı, beden, fiyat ve adres; özel siparişte ölçüler ve adres sipariş anındaki haliyle kopyalanır (snapshot).
- Bileşik birincil anahtarlı ara tablolarda (`user_roles`, `template_measurements`, `custom_design_selections`, `measurement_values`) ayrı `id` sütunu yoktur. `site_settings` tablosunun birincil anahtarı `key` sütunudur.

**Anahtar sütunu:** PK = birincil anahtar, FK = yabancı anahtar (modül içi), FK (modül dışı) = başka modüle id bağı, UQ = benzersiz.

## Modüller ve tablolar

| Modül | Tablolar |
| --- | --- |
| Identity | `users`, `roles`, `user_roles` |
| Catalog | `categories`, `products`, `product_variants`, `product_images`, `fabrics`, `fabric_images` |
| Cart | `carts`, `cart_items` |
| Ordering | `addresses`, `orders`, `order_items` |
| Payments | `payments`, `payment_items` |
| Tailoring | `garment_templates`, `template_options`, `template_measurements`, `custom_designs`, `custom_design_selections`, `custom_orders`, `quotes`, `custom_order_status_history` |
| Measurement | `measurement_profiles`, `measurement_values` |
| Administration | `site_settings`, `audit_logs` |
| Assistant | `assistant_faqs` |

Common ve Notifications modüllerinin bu taslakta tablosu yoktur. Learning modülü v1.0'da gelecek; bu taslakta tablosu yoktur.

## Identity

Kullanıcılar ve roller. Kodda ASP.NET Core Identity tabloları kullanılacak; burada sade halleri gösterilir.

### `users`

Sisteme kayıtlı kullanıcılar (müşteri, atölye, admin).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `email` | `text` | Hayır | UQ | Giriş e-postası; benzersiz |
| `password_hash` | `text` | Hayır |  | Şifrenin hash'i; API yanıtlarına konmaz |
| `full_name` | `text` | Hayır |  | Ad soyad |
| `phone` | `text` | Evet |  | Telefon |
| `is_frozen` | `boolean` | Hayır |  | Admin tarafından dondurulmuş hesap |
| `created_at` | `timestamptz` | Hayır |  | Kayıt zamanı |

### `roles`

Roller: Customer, Workshop, Admin.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `name` | `text` | Hayır | UQ | Rol adı (Customer, Workshop, Admin) |

### `user_roles`

Kullanıcı-rol eşlemesi (çoka çok).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `user_id` | `uuid` | Hayır | PK, FK | users.id |
| `role_id` | `uuid` | Hayır | PK, FK | roles.id |

## Catalog

Hazır ürünler, kategoriler ve kumaşlar.

### `categories`

Ürün kategorileri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `name` | `text` | Hayır |  | Kategori adı |
| `slug` | `text` | Hayır | UQ | URL'de kullanılan kısa ad; benzersiz |
| `sort_order` | `int` | Hayır |  | Menüdeki sıra |
| `is_active` | `boolean` | Hayır |  | Mağazada görünür mü |

### `products`

Satıştaki hazır ürünler.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `category_id` | `uuid` | Hayır | FK | categories.id |
| `name` | `text` | Hayır |  | Ürün adı |
| `slug` | `text` | Hayır | UQ | URL kısa adı; benzersiz |
| `description` | `text` | Evet |  | Açıklama |
| `price` | `numeric(10,2)` | Hayır |  | Satış fiyatı (TL) |
| `garment_template_id` | `uuid` | Evet | FK (modül dışı) | Tailoring.garment_templates.id; ürün bir şablondan uyarlanabiliyorsa (modüller arası id bağı) |
| `is_active` | `boolean` | Hayır |  | Mağazada görünür mü |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

**İndeksler:** `ix_products_slug` (benzersiz), `ix_products_category_id_price` (`category_id`, `price`).

### `product_variants`

Ürünün beden bazlı stok kalemleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `product_id` | `uuid` | Hayır | FK | products.id |
| `size` | `text` | Hayır |  | Beden (ör. S, M, 38) |
| `stock_quantity` | `int` | Hayır |  | Stok adedi |

### `product_images`

Ürün görselleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `product_id` | `uuid` | Hayır | FK | products.id |
| `url` | `text` | Hayır |  | Görsel adresi |
| `sort_order` | `int` | Hayır |  | Galerideki sıra |

### `fabrics`

Özel dikimde seçilebilen kumaşlar.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `name` | `text` | Hayır |  | Kumaş adı |
| `type` | `text` | Hayır |  | Tür (ör. Keten, Krep) |
| `color` | `text` | Hayır |  | Renk |
| `composition` | `text` | Hayır |  | Karışım, ör. "%95 pamuk, %5 elastan" |
| `stretch_level` | `text` | Hayır |  | Esneme düzeyi (None, Low, Medium, High) |
| `thickness_level` | `text` | Hayır |  | Kalınlık düzeyi (Thin, Medium, Thick) |
| `care_instructions` | `text` | Evet |  | Bakım talimatı |
| `price_per_meter` | `numeric(10,2)` | Hayır |  | Metre fiyatı (TL) |
| `stock_meters` | `numeric(10,2)` | Hayır |  | Stoktaki metre |
| `is_active` | `boolean` | Hayır |  | Seçilebilir mi |

**İndeksler:** `ix_fabrics_lower_type_lower_color` (`lower(type)`, `lower(color)` ifade indeksi; büyük/küçük harf duyarsız tür ve renk filtreleri için).

### `fabric_images`

Kumaş görselleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `fabric_id` | `uuid` | Hayır | FK | fabrics.id |
| `url` | `text` | Hayır |  | Görsel adresi |
| `sort_order` | `int` | Hayır |  | Galerideki sıra |

## Cart

Alışveriş sepeti (üyeli ve misafir).

### `carts`

Sepet. Üye sepeti user_id ile, misafir sepeti guest_token ile bulunur; ikisinden biri dolu olur.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `user_id` | `uuid` | Evet | FK (modül dışı) | Identity.users.id; misafir sepetinde boş |
| `guest_token` | `text` | Evet | UQ | Misafir sepeti anahtarı (X-Guest-Token başlığı); benzersiz |
| `updated_at` | `timestamptz` | Hayır |  | Son değişiklik zamanı |

**İndeksler:** `ix_carts_guest_token` (benzersiz), `ix_carts_user_id` (`user_id IS NOT NULL` koşuluyla kısmi benzersiz; bir üyenin en fazla bir sepeti olur).

### `cart_items`

Sepetteki ürün ve özel dikim kalemleri. `product_variant_id` ve `custom_order_id` sütunlarından tam olarak biri doludur (`CHECK`).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `cart_id` | `uuid` | Hayır | FK | carts.id |
| `kind` | `text` | Hayır |  | Satır türü (`Product`, `CustomOrder`) |
| `product_variant_id` | `uuid` | Evet | FK (modül dışı) | Catalog.product_variants.id; `kind = Product` iken dolu |
| `custom_order_id` | `uuid` | Evet | FK (modül dışı) | Tailoring.custom_orders.id; `kind = CustomOrder` iken dolu |
| `quantity` | `int` | Hayır |  | Adet |

## Ordering

Hazır ürün siparişleri ve teslimat adresleri.

### `addresses`

Kullanıcının kayıtlı teslimat adresleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `user_id` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id |
| `title` | `text` | Hayır |  | Adres başlığı (ör. Ev) |
| `full_name` | `text` | Hayır |  | Alıcı adı |
| `phone` | `text` | Hayır |  | Alıcı telefonu |
| `city` | `text` | Hayır |  | İl |
| `district` | `text` | Hayır |  | İlçe |
| `address_line` | `text` | Hayır |  | Açık adres |
| `is_default` | `boolean` | Hayır |  | Varsayılan adres mi |

### `orders`

Hazır ürün siparişleri. Adres, sipariş anındaki haliyle kopyalanır.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `order_no` | `text` | Hayır | UQ | Müşteriye gösterilen sipariş numarası; benzersiz |
| `user_id` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id |
| `status` | `text` | Hayır |  | Durum: PendingPayment, Paid, Preparing, Shipped, Delivered; son durum Cancelled |
| `shipping_mode` | `text` | Hayır |  | Gönderim türü (`Together`, `Separate`) |
| `subtotal` | `numeric(10,2)` | Hayır |  | Ara toplam |
| `shipping_fee` | `numeric(10,2)` | Hayır |  | Kargo ücreti |
| `total` | `numeric(10,2)` | Hayır |  | Genel toplam |
| `shipping_address` | `jsonb` | Hayır |  | Teslimat adresinin sipariş anındaki kopyası (snapshot) |
| `tracking_no` | `text` | Evet |  | Kargo takip numarası |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |
| `paid_at` | `timestamptz` | Evet |  | Ödeme alınma zamanı (`listOrders` yalnızca dolu olanları döner) |

**İndeksler:** `ix_orders_order_no` (benzersiz), `ix_orders_user_id_created_at` (`user_id`, `created_at`).

### `order_items`

Sipariş kalemleri. Ürün/model adı, beden ve fiyat sipariş anındaki haliyle kopyalanır. `product_variant_id` ve `custom_order_id` sütunlarından tam olarak biri doludur (`CHECK`).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `order_id` | `uuid` | Hayır | FK | orders.id |
| `kind` | `text` | Hayır |  | Satır türü (`Product`, `CustomOrder`) |
| `product_variant_id` | `uuid` | Evet | FK (modül dışı) | Catalog.product_variants.id; `kind = Product` iken dolu |
| `custom_order_id` | `uuid` | Evet | FK (modül dışı) | Tailoring.custom_orders.id; `kind = CustomOrder` iken dolu |
| `product_name` | `text` | Hayır |  | Ürün adı; özel dikim satırında model adı (snapshot) |
| `size` | `text` | Evet |  | Beden (snapshot); özel dikim satırında boş |
| `unit_price` | `numeric(10,2)` | Hayır |  | Birim fiyat (snapshot) |
| `quantity` | `int` | Hayır |  | Adet |

### `shipping_settings`

Kargo ücreti ve ücretsiz kargo eşiği (g7-04). Tek satırlıdır (`id = 1`, `CHECK`); Esra (Workshop) ve Admin panelden değiştirir. İlk satır, migration sonrası açılışta yapılandırmadaki değerlerle (`Shipping:Fee`, `Shipping:FreeThreshold`) bir kez oluşturulur. Değişiklik yalnızca yeni sepet hesaplarına ve yeni siparişlere uygulanır; verilmiş siparişin `shipping_fee` değeri değişmez.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `int` | Hayır | PK | Her zaman 1 (tek satır) |
| `shipping_fee` | `numeric(10,2)` | Hayır |  | Gönderim başına kargo ücreti (0–10.000 TL) |
| `free_shipping_threshold` | `numeric(10,2)` | Evet |  | Ücretsiz kargo eşiği; boşsa ücretsiz kargo kapalıdır (0'dan büyük, en fazla 1.000.000 TL) |
| `updated_at` | `timestamptz` | Hayır |  | Son değişiklik zamanı |
| `updated_by` | `uuid` | Evet | FK (modül dışı) | Identity.users.id (son değiştiren); ilk satırda boş |

## Payments

iyzico ödemeleri.

### `payments`

Ödeme kayıtları. Tüm ödemeler (hazır ürün ve sepete eklenen özel dikim) `orders` üzerinden alınır.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `order_id` | `uuid` | Hayır | FK (modül dışı) | Ordering.orders.id |
| `provider` | `text` | Hayır |  | Ödeme sağlayıcı (iyzico, Fake) |
| `provider_payment_id` | `text` | Evet |  | Sağlayıcıdaki ödeme kimliği |
| `provider_token` | `text` | Evet |  | Sağlayıcının ödeme formu token'ı; geri dönüşte `conversationId` gelmezse ödeme bununla bulunur (indeksli) |
| `amount` | `numeric(10,2)` | Hayır |  | Tutar |
| `status` | `text` | Hayır |  | Durum (Pending, Succeeded, Failed, Refunded, PartiallyRefunded, RefundFailed). RefundFailed: sağlayıcıdaki iade başarısız oldu, elle iade gerekir |
| `outcome_reason` | `varchar(100)` | Evet |  | Ödeme onaylanmadıysa sonuç sayfasının sebebi (`payment-failed`, `out-of-stock-refunded`, `cancelled-order-refunded`, `refund-pending`) |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

### `payment_items`

Ödemedeki kalemler ve sağlayıcı işlem numaraları (kısmi iade takibi için).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `payment_id` | `uuid` | Hayır | FK | payments.id |
| `item_type` | `text` | Hayır |  | Kalem türü (`OrderItem`, `Shipping`) |
| `item_ref` | `text` | Hayır |  | İlgili sipariş kalemi kimliği veya kargo anahtarı |
| `amount` | `numeric(10,2)` | Hayır |  | Kalem tutarı |
| `transaction_id` | `text` | Evet |  | Sağlayıcıdaki kalem işlem numarası (`paymentTransactionId`) |
| `refunded_at` | `timestamptz` | Evet |  | Kalem iade zamanı |

## Tailoring

Kıyafet şablonları, 2D tasarımlar, özel siparişler ve teklifler.

### `garment_templates`

Özel dikim kıyafet şablonları.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `code` | `text` | Hayır | UQ | Şablon kodu (SKIRT, DRESS, SHIRT); benzersiz |
| `name` | `text` | Hayır |  | Görünen ad |

### `template_options`

Şablonun seçenekleri (yaka, kol, boy, cep, kapama).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `template_id` | `uuid` | Hayır | FK | garment_templates.id |
| `option_group` | `text` | Hayır |  | Grup (collar, sleeve, length, pocket, closure) |
| `code` | `text` | Hayır |  | Seçenek kodu |
| `name` | `text` | Hayır |  | Görünen ad |

`(template_id, option_group, code)` benzersizdir (UQ): aynı şablonda bir grup içinde aynı seçenek kodu iki kez olamaz.

### `template_measurements`

Şablonun istediği ölçüler.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `template_id` | `uuid` | Hayır | PK, FK | garment_templates.id |
| `measurement_code` | `text` | Hayır | PK | Ölçü kodu (ör. waist, hip); measurement_values ile aynı kod listesi |
| `is_required` | `boolean` | Hayır |  | Zorunlu mu |

### `custom_designs`

Müşterinin şablon + kumaş + seçeneklerle oluşturduğu tasarım. Kumaş atölyenin kumaşlarından seçilir.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `user_id` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id |
| `template_id` | `uuid` | Hayır | FK | garment_templates.id |
| `fabric_id` | `uuid` | Hayır | FK (modül dışı) | Catalog.fabrics.id |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

### `custom_design_selections`

Tasarımda seçilen şablon seçenekleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `design_id` | `uuid` | Hayır | PK, FK | custom_designs.id |
| `option_id` | `uuid` | Hayır | PK, FK | template_options.id |

### `custom_orders`

Özel dikim siparişleri. Ölçüler ve teslimat adresi sipariş anındaki haliyle kopyalanır.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `order_no` | `text` | Hayır | UQ | Müşteriye gösterilen sipariş numarası; benzersiz |
| `user_id` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id |
| `design_id` | `uuid` | Hayır | FK | custom_designs.id |
| `measurements` | `jsonb` | Hayır |  | Ölçülerin sipariş anındaki kopyası (snapshot) |
| `shipping_address` | `jsonb` | Evet |  | Teslimat adresinin kopyası (snapshot). Teklif talebinde boştur; ödeme anında siparişin teslimat adresi kopyalanır (g7-02; 20 Aralık kararı) |
| `tracking_no` | `text` | Evet |  | Kargo takip numarası; Shipped durumuna geçerken zorunlu |
| `status` | `text` | Hayır |  | Durum: AwaitingQuote, Quoted, Approved, Paid, Cutting, Sewing, Shipped, Completed; son durumlar Rejected, Cancelled, Expired |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

`order_no` biçimi `OZ-YYYY-NNNNNN`; sayı `tailoring.custom_order_no_seq` dizisinden gelir. `(user_id, created_at)` sütunlarında müşterinin sipariş listesi için, `(status, created_at)` sütunlarında Esra panelinin teklif listesi için (g7-01) indeks vardır.

### `quotes`

Atölyenin özel siparişe verdiği fiyat teklifleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `custom_order_id` | `uuid` | Hayır | FK | custom_orders.id |
| `price` | `numeric(10,2)` | Hayır |  | Teklif fiyatı |
| `delivery_days` | `int` | Hayır |  | Teslim süresi (gün) |
| `note` | `text` | Evet |  | Atölyenin notu |
| `valid_until` | `timestamptz` | Hayır |  | Teklifin geçerlilik sonu; sunucu site ayarlarındaki süreye göre hesaplar |
| `created_by` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id (teklifi veren) |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

### `custom_order_status_history`

Özel sipariş durum değişiklikleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `custom_order_id` | `uuid` | Hayır | FK | custom_orders.id |
| `from_status` | `text` | Evet |  | Önceki durum; ilk kayıtta boş |
| `to_status` | `text` | Hayır |  | Yeni durum |
| `changed_by` | `uuid` | Hayır | FK (modül dışı) | Identity.users.id |
| `changed_at` | `timestamptz` | Hayır |  | Değişiklik zamanı |

## Measurement

Müşterinin ölçü profilleri.

### `measurement_profiles`

Kullanıcının ölçü profili.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `user_id` | `uuid` | Hayır | FK (modül dışı), UQ | Identity.users.id; kullanıcı başına tek profil (sözleşme) |
| `name` | `text` | Hayır |  | Profil adı |
| `updated_at` | `timestamptz` | Hayır |  | Son güncelleme |

### `measurement_values`

Profildeki ölçü değerleri.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `profile_id` | `uuid` | Hayır | PK, FK | measurement_profiles.id |
| `measurement_code` | `text` | Hayır | PK | Ölçü kodu (ör. waist) |
| `value_cm` | `numeric(5,1)` | Hayır |  | Değer (cm) |

## Administration

Site ayarları ve denetim kayıtları.

### `site_settings`

Anahtar-değer site ayarları (ör. kargo ücreti).

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `key` | `text` | Hayır | PK | Ayar anahtarı |
| `value` | `text` | Hayır |  | Ayar değeri |
| `updated_at` | `timestamptz` | Hayır |  | Son güncelleme |
| `updated_by` | `uuid` | Evet | FK (modül dışı) | Identity.users.id |

### `audit_logs`

Önemli işlemlerin denetim kaydı.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `user_id` | `uuid` | Evet | FK (modül dışı) | Identity.users.id; sistem işlemlerinde boş |
| `action` | `text` | Hayır |  | İşlem (ör. ProductUpdated) |
| `entity_name` | `text` | Hayır |  | Etkilenen varlık (ör. Product) |
| `entity_id` | `text` | Evet |  | Etkilenen kaydın kimliği |
| `details` | `jsonb` | Evet |  | Ek ayrıntılar |
| `created_at` | `timestamptz` | Hayır |  | Oluşturulma zamanı |

## Assistant

Yapay zekâ asistanının sık sorulan soruları.

### `assistant_faqs`

Asistanın kullandığı sık sorulan sorular.

| Sütun | Tip | Boş olabilir | Anahtar | Açıklama |
| --- | --- | --- | --- | --- |
| `id` | `uuid` | Hayır | PK | Birincil anahtar |
| `question` | `text` | Hayır |  | Soru |
| `answer` | `text` | Hayır |  | Cevap |
| `category` | `text` | Evet |  | Kategori (ör. Kargo) |
| `is_active` | `boolean` | Hayır |  | Asistan kullanıyor mu |
| `updated_at` | `timestamptz` | Hayır |  | Son güncelleme |

## Görevdeki listeye göre farklar

Görev kartındaki asgari sütun listesine, takım lideri incelemesinde (PR #7) şu sütunlar eklendi:

- `custom_orders.shipping_address` ve `custom_orders.tracking_no`: özel sipariş de kargolandığı için teslimat adresi (snapshot) ve kargo takip numarası gerekiyor; hazır ürün siparişiyle aynı yapı. 20 Aralık kararıyla `custom_orders.shipping_address` boş olabilir: adres teklif talebinde değil, ödemede seçilir.

Bunların dışında yalnızca şu kısıtlar eklendi:

- `roles.name`, `garment_templates.code` ve `carts.guest_token` benzersiz (UQ) olarak işaretlendi: üçü de kodda anahtar olarak aranıyor (rol adı, şablon kodu, misafir sepeti başlığı).
- `fabrics.stretch_level` ve `fabrics.thickness_level` metin olarak tanımlandı (durum kuralıyla aynı); değer listeleri açıklamada.
- `quotes.valid_until` `timestamptz` olarak tanımlandı (zaman kuralı).
