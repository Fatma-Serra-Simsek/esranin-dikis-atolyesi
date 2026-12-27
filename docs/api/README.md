# API sözleşmesi

[`openapi.yaml`](openapi.yaml), backend ile ön yüzün birbirini beklemeden paralel çalışabilmesi için tüm uçları tanımlayan **taslak** sözleşmedir (OpenAPI 3.1, sürüm 0.3.0). Şemalar [veri modeli tablo sözlüğündeki](../uml/er-tablo-sozlugu.md) alanlarla tutarlıdır.

## Görüntüleme

- **VS Code:** Redocly veya "OpenAPI (Swagger) Editor" eklentisiyle `openapi.yaml` dosyasını açın.
- **Tarayıcıda (yerel):** repo kökünde `npx @redocly/cli preview-docs docs/api/openapi.yaml` çalıştırıp gösterilen adresi açın.
- **Doğrulama:** repo kökünde `npx @redocly/cli lint docs/api/openapi.yaml` hatasız geçmelidir (uyarılar kabul edilebilir).
- Backend çalışırken kodun ürettiği belge Scalar'da görülür: http://localhost:5080/scalar/v1. Sözleşme ile kod arasındaki fark, sözleşmenin güncellenmesi ya da kodun düzeltilmesiyle kapatılır.

## Genel kurallar

| Konu | Kural |
| --- | --- |
| Sunucu | `http://localhost:5080` |
| Yol | Tüm uçlar `/api` ile başlar; yalnızca `GET /health` hariç. |
| Alan adları | JSON'da `camelCase`. |
| Tag | Her işlem [Modül haritasındaki (ADR-013)](../adr/0013-modul-haritasi.md) backend modülünün adını alır: Identity, Catalog, Cart, Ordering, Payments, Tailoring, Measurement, Assistant, Administration. `/api/workshop` ve `/api/admin` uçları sahibi olan modülün tag'ini alır (ör. `/api/admin/users` → Identity, `/api/admin/categories` → Catalog, `/api/admin/faqs` → Assistant, `/api/workshop/summary` → Ordering; `/api/admin/settings`, `/api/admin/audit-logs`, `/api/admin/system-status` → Administration). |
| operationId | Benzersiz ve `camelCase` (ör. `listProducts`). orval hook adları buradan üretilir; değiştirmek ön yüz kodunu kırar. |
| summary | Türkçe, kısa. |
| Kimlik doğrulama | `bearerAuth` (JWT): `Authorization: Bearer <token>`. Varsayılan olarak tüm uçlar giriş ister; herkese açık uçlarda `security: []`. Sepet ve asistan uçlarında giriş isteğe bağlıdır. |
| Roller | Workshop uçları: **Workshop veya Admin**. Admin uçları: **yalnızca Admin**. Gerekli rol her işlemin açıklamasında yazar; yetkisiz rolde 403 döner. |
| Sayfalama | Sorgu: `page` (1'den başlar), `pageSize` (varsayılan 24, en fazla 48). Yanıt: `PagedResult` = `{ items, page, pageSize, totalCount }`. |
| Hatalar | `application/problem+json`, `ProblemDetails` = `{ type, title, status, detail, traceId, errors? }`. `errors` alan bazlı Türkçe mesajlardır (alan adı → mesaj listesi). 400, 401, 403, 404, 409 yanıtları `components/responses` altında ortak tanımlıdır. |
| Para | `number`, iki ondalık (`Money` şeması). |
| Tarih-saat | `string`, `format: date-time` (UTC). |
| Durumlar | `string` enum, İngilizce PascalCase (ör. `AwaitingQuote`). |
| Misafir sepeti | `X-Guest-Token` başlığı. |
| Snapshot | Sipariş kalemleri ve teslimat adresi, özel siparişte ölçüler ve teslimat adresi sipariş anındaki haliyle döner. |
| İç alanlar | Şifre hash'i ve benzeri iç alanlar yanıtlara konmaz. |

## Uçlar (özet)

| Modül (tag) | Uçlar |
| --- | --- |
| Identity | `/api/auth/*`, `/api/admin/users*` |
| Catalog | `/api/categories`, `/api/products*`, `/api/fabrics*`, `/api/workshop/products*`, `/api/workshop/fabrics*`, `/api/workshop/uploads`, `/api/admin/categories*` |
| Cart | `/api/cart*` |
| Ordering | `/api/addresses*`, `/api/checkout`, `/api/orders*`, `/api/workshop/orders*`, `/api/workshop/shipping-settings`, `/api/workshop/summary` |
| Payments | `/api/payments/iyzico/callback` |
| Tailoring | `/api/design/templates*`, `/api/custom-orders*`, `/api/workshop/quote-requests`, `/api/workshop/custom-orders*` |
| Measurement | `/api/measurements/profile` |
| Assistant | `/api/assistant/chat`, `/api/admin/faqs*` |
| Administration | `/api/admin/settings`, `/api/admin/audit-logs`, `/api/admin/system-status`, `/health` |

Toplam 66 işlem. `/health` için görev kartında tag belirtilmediğinden sistem durumu ucuyla birlikte Administration altına konmuştur.

## Değişiklik süreci

1. Sözleşme değişikliği, kod değişikliğinden **önce** ya da aynı PR'da yapılır; ayrı PR açılacaksa dal adı `docs/<görev-id>` olur.
2. PR açıklamasına değişen uçları ve kırıcı (breaking) değişiklik olup olmadığını yazın.
3. Değişikliği kullanan tarafın onayı gerekir: değişikliği backend önerdiyse ön yüzde çalışan kişi, ön yüz önerdiyse backend'de çalışan kişi onaylar. Takım lideri her PR'ı zaten inceler (CODEOWNERS).
4. `npx @redocly/cli lint docs/api/openapi.yaml` hatasız olmalıdır.
5. Kırıcı değişikliklerde (alan silme veya yeniden adlandırma, operationId değişikliği, zorunlu alan ekleme) `info.version` artırılır.

## Gözden geçirme kararları

Sözleşme ile ekran taslakları arasındaki uyuşmazlıklar için takım liderinin kararları (g1-10, sürüm 0.1.2). Melisa ve Zehra'nın onayı g1-10 PR'ında alınır.

| Tarih | Kararı veren | Karar |
| --- | --- | --- |
| 2026-12-07 | Takım lideri | Sepet (05, 06): `Cart` yanıtına `shippingFee` ve `total` eklendi; ikisini de sunucu hesaplar. |
| 2026-12-07 | Takım lideri | Listeler (08a, 17a, 18, 23): `productNames`, `fabricName`, `trackingNo`, `userName` ve `entityDisplayName` eklendi. Yeni tablo ya da sütun yok; değerler mevcut tablolardan gelir. |
| 2026-12-07 | Takım lideri | Özel dikim listesi (17a, 18): `status` birden çok değer alır, verilmezse tüm durumlar döner. 17a `status=AwaitingQuote` gönderir. |
| 2026-12-07 | Takım lideri | "Tekrar dene" (07): `checkout` yeniden çağrılır. Sepet yalnızca ödeme başarılı olunca boşalır, önceki PendingPayment siparişi Cancelled olur, stok ödeme başarılı olunca düşer. |
| 2026-12-07 | Takım lideri | Teklif süresi (17b, 20): `validUntil` istekten çıkarıldı; sunucu site ayarına göre hesaplar (varsayılan 3 gün). |
| 2026-12-07 | Takım lideri | Asistan kapalıyken (13, 20) sohbet ucu Türkçe ProblemDetails ile 503 döner; pencere "Asistan şu an kapalı" mesajını gösterir. |
| 2026-12-07 | Takım lideri | Ret nedeni (`RejectQuoteRequest`) ve durum notu (`note`) çıkarıldı; ER'de karşılıkları yoktu. |
| 2026-12-07 | Takım lideri | Ürün formu (15): `slug` isteğe bağlı, boşsa sunucu addan üretir. Şablon alanı (`garmentTemplateId`) forma eklenir. Kategoride (21) değişiklik yok. |
| 2026-12-07 | Takım lideri | Kullanılmayan `PaymentStatus` şeması silindi; ödeme sonucu yönlendirme adresindeki `status` ile bildirilir. |

## Sürüm 0.2.0 değişiklikleri (17 Aralık kararı, g5-00)

Özel dikim satırlarının sepet ve sipariş üzerinden ödenebilmesi ve iki gönderim seçeneğinin (`Together`, `Separate`) desteklenmesi için yapılan değişiklikler:

| Tür | Değişiklik |
| --- | --- |
| Eklendi | `CartItemKind` (`Product`, `CustomOrder`), `ShippingMode` (`Together`, `Separate`), `ShippingOption` (`mode`, `shippingFee`, `total`) ve `AddCustomOrderToCartRequest` şemaları. |
| Değişti (kırıcı) | `CartItem`: `kind` ve `customOrderId` eklendi; `productVariantId`, `productId`, `customOrderId` ve `size` null olabilir türde tanımlandı (`productName` özel dikim satırında model adı). |
| Değişti | `Cart`: `shippingOptions` dizisi eklendi; `shippingFee` ve `total`, `Together` seçeneğinin değerleridir. |
| Değişti | `CheckoutRequest`: isteğe bağlı/null olabilir `shippingMode` eklendi (boşsa `Together`); `/api/checkout` açıklamasına gönderim başına kargo kuralı eklendi. |
| Değişti (kırıcı) | `OrderItem`: `kind` ve `customOrderId` eklendi; `productVariantId` ve `size` null olabilir. `OrderDetail`'e `shippingMode` eklendi. |
| Eklendi | `POST /api/cart/custom-orders` (`addCustomOrderToCart`, G7'de yazılır). |
| Kaldırıldı (kırıcı) | `POST /api/custom-orders/{id}/pay` (`payCustomOrder`) ve `PaymentInitResponse.customOrderId` kaldırıldı; `PaymentInitResponse.orderId` zorunlu ve null olamaz. `approveCustomOrderQuote` açıklamasına "Onaylanan teklif sepete eklenerek ödenir" notu eklendi. |

## G6 eklemeleri (g6-03, g6-06)

Davranış ve alan listesi değişmediği için `info.version` artırılmadı (0.2.0). Ön yüz tarafının onayı G6 PR'ında alınır.

| Görev | Tür | Değişiklik |
| --- | --- | --- |
| g6-03 | Açıklama | `MeasurementValue.measurementCode` açıklamasına ölçü kodu listesi eklendi. |
| g6-03 | Açıklama | `saveMeasurementProfile` açıklamasına PUT'un birleştirme davranışı (gönderilmeyen ölçüler silinmez) eklendi. |
| g6-06 | Kısıt | `CreateCustomOrderRequest.optionIds` alanına `minItems: 1` ve açıklama eklendi (BR-07; G3 incelemesindeki notla aynı değişiklik). İstek gövdesinin alanları değişmediği için kırıcı sayılmadı. |
| g6-06 | Yanıt | `listCustomOrders` yanıtlarına `400` (`BadRequest`) eklendi: geçersiz `page` ya da `pageSize` sayfalama doğrulayıcısından 400 döner (diğer sayfalı listelerle aynı). Yalnızca belgelenmemiş bir yanıt eklendiği için kırıcı sayılmadı. |

## Sürüm 0.3.0 değişiklikleri (20 Aralık kararı)

Teklif talebinde teslimat adresi alınmaz. Adres, teklif onaylanıp sepete eklendikten sonra ödeme adımında (06a) seçilir ve ödeme anında özel siparişe kopyalanır (g7-02). Değişiklik g6-06'da yapıldı; ön yüz tarafının (Melisa) onayı gerekir.

| Tür | Değişiklik |
| --- | --- |
| Kaldırıldı (kırıcı) | `CreateCustomOrderRequest.addressId` kaldırıldı; istek yalnızca `templateId`, `fabricId`, `optionIds` ve `measurements` taşır. |
| Değişti (kırıcı) | `CustomOrderDetail.shippingAddress` zorunlu alanlardan çıkarıldı ve null olabilir: "Ödemeden önce boş; ödemede siparişin teslimat adresi kopyalanır." `WorkshopCustomOrderDetail` bu şemayı kullandığı için aynı değişiklik orada da geçerlidir. |
| Değişti | `createCustomOrder` açıklaması: teslimat adresi talepte alınmaz, ödeme anında kopyalanır. |

## G7 eklemeleri (g7-01, g7-03, g7-04, g7-12)

Yalnızca açıklama, isteğe bağlı yanıt alanı ve yeni uç eklendiği için `info.version` artırılmadı (0.3.0). Ön yüz tarafının onayı G7 PR'ında alınır.

| Görev | Tür | Değişiklik |
| --- | --- | --- |
| g7-01 | Açıklama | `listWorkshopQuoteRequests`: yalnızca `status=AwaitingQuote` istenirse en eski üstte, diğer durumlarda en yeni üstte. |
| g7-01 | Açıklama | `CreateQuoteRequest.price`: "Kargo hariç ürün fiyatı; kargo sepette hesaplanır" ve sınırlar. |
| g7-03 | Eklendi | `GET /api/workshop/orders/{id}` (`getWorkshopOrder`) ve `WorkshopOrderDetail` şeması (`OrderDetail` + `customer`, `waitingForCustomOrder`). |
| g7-03 | Eklendi | `WorkshopOrderSummary`: isteğe bağlı `shippingMode` ve `waitingForCustomOrder` alanları (backend her zaman doldurur). |
| g7-03 | Açıklama | `listWorkshopOrders`: yalnızca ödenmiş ve hazır ürün kalemi olan siparişler, en yeni üstte. `updateWorkshopOrderStatus` ve `updateWorkshopCustomOrderStatus`: Together kuralı, iptal ve kısmi iade, `Ordering.WaitingForCustomOrder` ve `Payments.RefundFailed`. |
| g7-04 | Eklendi | `GET` ve `PUT /api/workshop/shipping-settings` (`getShippingSettings`, `updateShippingSettings`), `ShippingSettings` ve `UpdateShippingSettingsRequest` şemaları. |
| g7-12 | Eklendi | `CustomOrderDetail` (ve onu genişleten `WorkshopCustomOrderDetail`): isteğe bağlı `paidOrder` (`CustomOrderPaidOrder`: `id`, `orderNo`). Ön yüz ödenen siparişi satır adından aramak yerine bu alanı kullanır. |

## Sürüm 0.4.0 değişiklikleri (g8-00)

Sohbet penceresinin yedek mesajı ve mesaj sınırını gösterebilmesi için `chatWithAssistant` tamamlandı (g7-15'te açık kalan iki nokta). Ön yüz (g8-05) ve backend (g8-04) bu sürümle paralel çalışır; ön yüz tarafının (Melisa) ve backend tarafının onayı gerekir.

| Tür | Değişiklik |
| --- | --- |
| Açıklama | `chatWithAssistant`: akış biçimi (`data:` parçaları, çok satırlı parça, her zaman `event: done` ile biten akış) ve üç olay yazıldı. |
| Eklendi | `event: fallback`: servis 10 sn içinde ilk parçayı göndermezse ya da kapalıysa yedek mesaj (200). `event: error`: yanıt yarıda kesildi. 200 yanıtına üç örnek (normal, yedek mesaj, yarıda kesilen) eklendi; eski örnek BR-10'a uymadığı için değişti. |
| Eklendi | 429 yanıtına `Retry-After` başlığı (saniye, tam sayı). |
| Kısıt (kırıcı) | `ChatRequest.message`: `minLength: 1` (boş mesaj 400). Sürüm 0.3.0'dan 0.4.0'a yükseltildi. |

