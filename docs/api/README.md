# API sözleşmesi

[`openapi.yaml`](openapi.yaml), backend ile ön yüzün birbirini beklemeden paralel çalışabilmesi için tüm uçları tanımlayan **taslak** sözleşmedir (OpenAPI 3.1, sürüm 0.1.0). Şemalar [veri modeli tablo sözlüğündeki](../uml/er-tablo-sozlugu.md) alanlarla tutarlıdır.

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
| Tag | Her işlem Modül haritasındaki backend modülünün adını alır: Identity, Catalog, Cart, Ordering, Payments, Tailoring, Measurement, Assistant, Administration. `/api/workshop` ve `/api/admin` uçları sahibi olan modülün tag'ini alır (ör. `/api/admin/users` → Identity, `/api/admin/categories` → Catalog, `/api/admin/faqs` → Assistant, `/api/workshop/summary` → Ordering; `/api/admin/settings`, `/api/admin/audit-logs`, `/api/admin/system-status` → Administration). |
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
| Ordering | `/api/addresses*`, `/api/checkout`, `/api/orders*`, `/api/workshop/orders*`, `/api/workshop/summary` |
| Payments | `/api/payments/iyzico/callback` |
| Tailoring | `/api/design/templates*`, `/api/custom-orders*`, `/api/workshop/quote-requests`, `/api/workshop/custom-orders*` |
| Measurement | `/api/measurements/profile` |
| Assistant | `/api/assistant/chat`, `/api/admin/faqs*` |
| Administration | `/api/admin/settings`, `/api/admin/audit-logs`, `/api/admin/system-status`, `/health` |

Toplam 63 işlem. `/health` için görev kartında tag belirtilmediğinden sistem durumu ucuyla birlikte Administration altına konmuştur.

## Değişiklik süreci

1. Sözleşme değişikliği, kod değişikliğinden **önce** ya da aynı PR'da yapılır; ayrı PR açılacaksa dal adı `docs/<görev-id>-<kisa-ad>` olur.
2. PR açıklamasına değişen uçları ve kırıcı (breaking) değişiklik olup olmadığını yazın.
3. Değişikliği kullanan tarafın onayı gerekir: değişikliği backend önerdiyse ön yüzde çalışan kişi, ön yüz önerdiyse backend'de çalışan kişi onaylar. Takım lideri her PR'ı zaten inceler (CODEOWNERS).
4. `npx @redocly/cli lint docs/api/openapi.yaml` hatasız olmalıdır.
5. Kırıcı değişikliklerde (alan silme veya yeniden adlandırma, operationId değişikliği, zorunlu alan ekleme) `info.version` artırılır.

## Gözden geçirme kararları

Takım lideri, Melisa ve Zehra ile yapılacak 20 dakikalık gözden geçirmenin kararları buraya yazılacak.

| Tarih | Katılımcılar | Karar |
| --- | --- | --- |
| — | — | — |
