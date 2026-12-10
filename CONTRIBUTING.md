# Katkı Kuralları

Bu belge ekipte dal, commit ve PR süreçlerinin nasıl yürüdüğünü anlatır.

## Görev akışı

Her iş bir ClickUp görevine bağlıdır ve şu sırayla yürür. Grup sırası 10 günlük görev planındadır: bir grubun kontrol görevi bitmeden sonraki gruba geçilmez.

1. **Görevi al.** ClickUp'ta görevin "waiting on" ilişkisindeki görevlerin tamamlandığını kontrol et ve durumu **in progress** yap.
2. **Dal aç.** `main`'den, aşağıdaki kurala göre bir dal aç (ör. `feature/g2-07-giris-ekranlari`).
3. **Çalış.** Kartın kapsamına göre çalış. Yapay zekâ asistanı kullanıyorsan aşağıdaki "Yapay zekâ asistanıyla çalışma" bölümüne uy.
4. **Kontrol et.** Kartın kabul kriterlerini ve ilgili kontrol komutlarını (backend: `dotnet build`, `dotnet test`; frontend: `npm run lint`, `npm run typecheck`, `npm run format:check`, `npm run build`) yerelde çalıştır.
5. **PR aç.** Dalı GitHub'a gönder, şablonu doldurarak `main`'e PR aç; ClickUp'ta durumu **review** yap.
6. **İncelemeyi karşıla.** Yorumları aynı dalda yeni commit'lerle düzelt.
7. **Kapat.** PR birleşince ClickUp'ta durumu **complete**, görev planı tablosunda "Durum" sütununu **Bitti** yap.

## Dal adlandırma

Her görev için `main`'den bir dal açılır. Dal adı görev türüyle başlar, ardından görev ID'si ve kısa bir ad gelir:

| Tür | Kalıp | Örnek |
| --- | --- | --- |
| Yeni özellik | `feature/<görev-id>-<kisa-ad>` | `feature/g3-04-kumas-api` |
| Hata düzeltme | `fix/<görev-id>-<kisa-ad>` | `fix/g3-07-sepet-toplami` |
| Dokümantasyon | `docs/<görev-id>-<kisa-ad>` | `docs/g2-13-adr-kimlik` |

Kısa ad küçük harfle, Türkçe karakter ve boşluk kullanılmadan, kelimeler `-` ile ayrılarak yazılır.

Aynı gruptaki birbirine bağlı birkaç görev tek dalda ve tek PR'da yapılabilir. Bu durumda:

- Dal adında görev ID'leri grup önekiyle bir kez yazılır: `feature/g2-05-06-07-08-onyuz-temel`.
- Her commit, ait olduğu görevin ID'siyle başlar; bir commit'te birden fazla görevin işi olmaz.
- PR şablonundaki "Görev ID" satırına bütün görevler yazılır; kabul kriterleri her görev için ayrı ayrı sağlanır.
- Bir görevin önce bitmesi gereken görevleri ya aynı dalda yer alır ya da `main`'e birleşmiş olur.

## Commit mesajı

Commit mesajı görev ID'si ile başlar, ardından iki nokta ve kısa bir açıklama gelir:

```
g1-03: React projesi oluşturuldu
```

## PR süreci

1. `main` dalından güncel bir dal açın: `git switch main && git pull && git switch -c feature/<görev-id>-<kisa-ad>`
2. Değişikliklerinizi bu dalda commit'leyin ve dalı GitHub'a gönderin.
3. `main`'e bir Pull Request açın. PR şablonundaki bölümleri doldurun.
4. PR'ı takım lideri (@Fatma-Serra-Simsek) inceler ve onaylar; `.github/CODEOWNERS` sayesinde her PR'da otomatik olarak inceleyici atanır. Yeni commit gelirse onayın yenilenmesi gerekir.
5. Tüm yorumlar çözüldükten sonra PR `main`'e birleştirilir.

`main` dalına doğrudan push yapılamaz; force push ve dal silme kapalıdır.

## Yapay zekâ asistanıyla çalışma

- Asistanların (Cursor, Antigravity) uyacağı kurallar kökteki [AGENTS.md](AGENTS.md) dosyasında, klasöre özel kurallar [backend/AGENTS.md](backend/AGENTS.md) ve [frontend/AGENTS.md](frontend/AGENTS.md) dosyalarındadır. Repoyu kök klasöründen aç.
- Göreve başlarken, PR'dan önce ve asistan kapsam dışına çıktığında kullanılacak hazır mesajlar [docs/ai/istem-sablonlari.md](docs/ai/istem-sablonlari.md) dosyasındadır.
- Asistanın yazdığı kodu PR açan kişi okur, anlar ve savunabilir; sorumluluk PR'ı açandadır.
- Kartta olmayan bir iş, yeni bir paket ya da API sözleşmesi değişikliği gerekiyorsa asistana yaptırmadan önce takım liderine sor.

## Gizli bilgiler

Şifre, API anahtarı gibi bilgiler asla repoya eklenmez. Ortam değişkenleri `.env` dosyasında tutulur (git'e girmez); örnek değerler `.env.example` dosyasına yazılır. Backend sırları (bağlantı dizesi, JWT anahtarı, seed hesap şifreleri) `dotnet user-secrets` ile tutulur.
