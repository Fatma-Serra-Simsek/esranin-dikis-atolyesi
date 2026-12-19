# G5 kontrolü (g5-20)

- **Tarih:** 2026-12-18 (taslak; otomatik ve belge kontrolleri). Manuel kabul ekiple birlikte yapılınca tarih güncellenir.
- **Katılımcılar:** Yazılacak (Serra, Melisa, Zehra). 2., 3. ve 4. bölümdeki kontrolleri asistan çalıştırdı.
- **G6'ya geçiş kararı:** **Verildi (19 Aralık 2026, takım lideri).** 6. bölümde açık kalan maddeler (manuel kabul, secret scanning sonucu, Esra'nın onayı bekleyen tasarım kararları, katılımcılar) kararla kapanmadı; açık olarak duruyor.

## 1. Manuel kabul (gerçek API; masaüstü ve 360 px)

Ekiple birlikte yapılacak. iyzico sandbox adımı anahtarı olan makinede yapılır. g5-14'teki deneme notu: [g5-iyzico-sandbox.md](g5-iyzico-sandbox.md).

| Adım | Masaüstü | 360 px |
| --- | --- | --- |
| Misafir olarak sepete ekleme → giriş ve sepetin birleşmesi | | |
| Adres → özet ve onay → iyzico sandbox ile ödeme → sonuç | | |
| Siparişlerim ve sipariş detayı | | |
| Başarısız ödeme ve "Tekrar dene" | | |
| Mailpit'te iki e-posta (müşteri ve Esra) | | |
| Esra panelinde (G4) stok düşüşü | | |
| Sözleşme sayfasındaki "taslak metin" uyarısı | | |

## 2. Ödeme kuralları

Sorun 4 (4a: son ürünü iki kişi aynı anda öderse; 4b: iptal edilmiş siparişe geç gelen ödeme) [g1-kontrol.md](g1-kontrol.md)'nin 6. bölümünde "Kapandı (G5)" olarak işlendi. Kurallar g5-06'da (PR #30) uygulandı ve g5-19 testleriyle doğrulandı:

- `PurchaseRulesTests.Issue_4a_two_users_pay_for_last_item_at_the_same_time_one_paid_other_refunded`: iki başarılı geri dönüş aynı anda (`Task.WhenAll`) geliyor; biri Paid, diğeri Cancelled ve ödemesi Refunded, reason `out-of-stock-refunded`, stok 0. Test 10 kez arka arkaya çalıştırıldı, 10'unda da geçti.
- `PurchaseRulesTests.Issue_4b_late_success_for_order_cancelled_by_new_checkout_is_refunded`: yeniden checkout'tan sonra eski siparişin başarılı geri dönüşü iade ediliyor, reason `cancelled-order-refunded`, stok değişmiyor.

## 3. Kod ve süreç

| Kontrol | Sonuç |
| --- | --- |
| G5 PR'ları (#30, #31, #32, #33, #34) | Birleşti; çözülmemiş inceleme yorumu yok |
| Açık PR | Yalnızca bu kontrolün PR'ı (g5-19 ve g5-20) |
| `main` üzerinde CI | Yeşil, backend ve frontend (PR #34 birleştirme commit'i `53590b6`) |
| GitHub secret scanning | Asistan erişemedi; takım lideri GitHub'da Security > Secret scanning sayfasından bakmalı |
| iyzico anahtarı ve gerçek e-posta adresi | Repoda yok. Aranan: iyzico anahtar biçimi ve `ApiKey`/`SecretKey` değerleri; bulunan adreslerin hepsi `example.com`, `example.test`, `ornek.test` gibi örnek alan adları |
| Production'da Fake sağlayıcı | Kapalı; `IyzicoCallbackEndpointTests.Fake_payment_provider_is_refused_outside_development_and_testing` geçiyor |
| ER sözlüğü | Güncel: `orders.paid_at`, `payments.status` (Refunded dahil), `ix_carts_user_id` kodla aynı |
| API sözleşmesi (`docs/api/openapi.yaml`) | Geçerli (6 uyarı, 0 hata) |
| Backend (yerel) | `dotnet build` 0 uyarı; 7 mimari, 185 birim, 197 entegrasyon testi geçti (PostgreSQL ile) |
| Ön yüz (yerel) | `lint`, `typecheck`, `format:check`, `build` hatasız |

## 4. Belgeler

| Görev | Çıktı | Sonuç |
| --- | --- | --- |
| g5-15 | [seq-checkout.puml](../uml/seq-checkout.puml), [seq-checkout.png](../uml/seq-checkout.png) | Kodla tutarsız yerler bu kontrolde düzeltildi (5. bölüm) |
| g5-16 | [class-shopping.puml](../uml/class-shopping.puml), [class-domain.puml](../uml/class-domain.puml) | Üyeler kodla aynı |
| g5-17 | [ADR-012](../adr/0012-moduller-arasi-iletisim.md) | Arayüz ve olay adları kodla aynı; README listesinde var |
| g5-18 | [docs/design/](../design/README.md) (10a–12) | PNG'ler ve prototip repoda (PR #34). Kart 19 Aralık kararına göre güncellendi; değişen ekranlar g6-21'e aktarıldı (5. bölüm) |

## 5. Bulunan sorunlar ve nasıl kapatıldıkları

- **Sıralı diyagram (g5-15) kodla uyuşmuyordu:** checkout yanıtı 200 yazıyordu (kod ve sözleşme 201); istek gövdesinde `shippingMode` yoktu ve sipariş `Together` sabitiyle çiziliyordu; başarısız yönlendirmelerde `orderId` eksikti; 400 yanıtları (geçersiz istek, doğrulanamayan geri dönüş) yoktu; kargo kalemi notu PaymentService'teydi, kalem CheckoutFacade'de oluşuyor. `.puml` düzeltildi, PNG, `docs/uml/README.md`'deki komutla (PlantUML 1.2026.10, `PLANTUML_LIMIT_SIZE=16384`, `-charset UTF-8`) yeniden üretildi; çıktı 8192 ile üretilenle bayt bayt aynı. Eski PNG 4096 px'te kesilmişti; iyzico ve SMTP katılımcıları artık görünüyor.
- **g5-19 testlerinde hata çıkmadı;** düzeltme gerekmedi.
- **g5-18 kartı:** "Figma'da hazır" kriteri, tasarım kaynağının HTML prototip olması kararıyla (PR #34, karar 1) karşılanmıyordu. **Kapandı (19 Aralık, takım lideri kararı):** bundan sonra bütün tasarımların kaynağı HTML prototiptir; g5-18, g6-21 ve g7-15 kartları ile `docs/design/README.md` ve `docs/wireframes/README.md` buna göre güncellendi. "G4 kontrolünde ve G5'te değişen ekranlar" işi g6-21'e aktarıldı.
- **Ölçü sınırları:** gereksinim raporu BR-09 sınırların "model tipine göre" tanımlanmasını istiyor; g5-18'deki karar 7 tek bir sınır seti veriyordu. **Kapandı (19 Aralık, takım lideri kararı):** rapor değişmez; sınırlar modele göre tanımlanır. G6 Görev Kartları'ndaki ölçü tablosu etek, elbise ve gömlek için ayrı aralıklarla yeniden yazıldı; başlangıç değerleri karar 7'den alındı ("Elbise boyu" yerine "Boy", bel–göğüs için 20 cm kuralı dahil). g6-03, g6-07 ve g6-12 kartları güncellendi; Esra değerleri G6 başlamadan modele göre düzeltir.

## 6. Açık kalanlar

- [ ] 1. bölümdeki manuel kabul (ekip; iyzico adımı anahtarı olan makinede).
- [ ] GitHub secret scanning sonucunun 3. bölüme yazılması.
- [x] g5-18 kartının güncellenmesi ve açık kriterin sonraki göreve (g6-21) aktarılması.
- [ ] Esra'nın onayı bekleyen tasarım kararları (model bazlı ölçü sınırları, omuz ve boy sınırları, bel–göğüs 20 cm eşiği, gizli fermuarın yeri).
- [ ] Katılımcıların yazılması.
- [ ] Bu PR'ın birleşmesi.
- [ ] Plan tablosunda G5 görevlerinin "Bitti" yapılması.
- [x] G6'ya geçiş kararı (19 Aralık 2026, takım lideri).
