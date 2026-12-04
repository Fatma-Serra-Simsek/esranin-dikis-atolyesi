# Katkı Kuralları

Bu belge ekipte dal, commit ve PR süreçlerinin nasıl yürüdüğünü anlatır.

## Dal adlandırma

Her görev ayrı bir dalda yapılır. Dal adı görev türüyle başlar, ardından görev ID'si ve kısa bir ad gelir:

| Tür | Kalıp | Örnek |
| --- | --- | --- |
| Yeni özellik | `feature/<görev-id>-<kisa-ad>` | `feature/g3-04-kumas-api` |
| Hata düzeltme | `fix/<görev-id>-<kisa-ad>` | `fix/g3-07-sepet-toplami` |
| Dokümantasyon | `docs/<görev-id>-<kisa-ad>` | `docs/g2-01-adr-mimari` |

Kısa ad küçük harfle, Türkçe karakter ve boşluk kullanılmadan, kelimeler `-` ile ayrılarak yazılır.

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

## Gizli bilgiler

Şifre, API anahtarı gibi bilgiler asla repoya eklenmez. Ortam değişkenleri `.env` dosyasında tutulur (git'e girmez); örnek değerler `.env.example` dosyasına yazılır.
