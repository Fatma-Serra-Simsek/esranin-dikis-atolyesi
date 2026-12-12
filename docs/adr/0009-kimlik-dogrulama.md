# ADR-009: Kimlik doğrulama

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-12
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Ön yüz ayrı bir SPA'dır (ADR-004); API'yi farklı bir kökenden (origin) çağırır.
- Üç tür kullanıcı vardır: müşteri, atölye yöneticisi Esra ve sistem yöneticisi. Esra paneli yalnızca Workshop ve Admin rollerine, admin paneli yalnızca Admin rolüne açılmalıdır (FR-1.3, NFR-11).
- API durumsuz (stateless) olmalı ve yatay çoğaltılabilmelidir; oturum durumu sunucuda tutulmamalıdır (NFR-05).
- Şifreler düz metin saklanmamalıdır (NFR-10).
- Repo herkese açıktır; imza anahtarı ve başlangıç hesaplarının bilgileri hiçbir dosyaya yazılmamalıdır.
- Prototip 10 günde çıkacak; e-posta doğrulama ve şifre sıfırlama v1.0'dadır (FR-1.5).

## Seçenekler

### 1. Cookie tabanlı oturum (ASP.NET Core cookie authentication)

- **Artıları**
  - Tarayıcıda `HttpOnly` cookie, JavaScript'ten okunamadığı için token çalınmasına karşı güçlüdür.
  - Çıkış yapınca oturum sunucuda hemen geçersiz kılınabilir.
- **Eksileri**
  - SPA ile API farklı kökenlerde olduğu için CORS ve `SameSite` ayarları karmaşıklaşır.
  - CSRF koruması ayrıca kurulmalıdır.
  - Oturum geçersiz kılma ve çoklu örnekte paylaşım için sunucu tarafı durum ya da paylaşılan anahtar deposu gerekir; NFR-05 ile çelişir.

### 2. JWT (ASP.NET Core Identity + JWT Bearer)

- **Artıları**
  - Durumsuzdur: her istek kendi token'ını taşır; API yatay çoğaltılabilir (NFR-05).
  - SPA ve farklı kökenle sorunsuz çalışır; `Authorization: Bearer` başlığı yeterlidir.
  - Kullanıcı, şifre hash'i ve rol yönetimi ASP.NET Core Identity ile hazır gelir (NFR-10).
  - Roller token içinde taşınır; politika tabanlı yetkilendirme (`[Authorize(Policy = ...)]`) doğrudan kullanılır.
- **Eksileri**
  - Token süresi dolmadan geri alınamaz; çalınan token süresi boyunca geçerlidir.
  - Token tarayıcıda JavaScript'in erişebildiği bir yerde tutulur; XSS'e karşı dikkat gerekir.
  - Uzun oturum için refresh token akışı ayrıca yazılmalıdır.

### 3. Harici kimlik sağlayıcı (ör. Auth0, Microsoft Entra ID, Keycloak)

- **Artıları**
  - Giriş, kayıt, e-posta doğrulama, şifre sıfırlama ve sosyal giriş hazır gelir.
  - Güvenlik güncellemeleri sağlayıcının sorumluluğundadır.
- **Eksileri**
  - Ücretli katmanlar ya da (Keycloak'ta) ayrı bir sunucu işletme yükü vardır.
  - Kullanıcı verisi dış sistemde durur; KVKK açısından ek değerlendirme gerekir.
  - Yapılandırma ve yerel geliştirme ortamı 10 günlük prototip için ağırdır; ders açısından kimlik kodu görünmez olur.

## Karar

**ASP.NET Core Identity + JWT** kullanılacak.

- **Roller:** `Customer` (müşteri), `Workshop` (Esra), `Admin` (sistem yöneticisi). Kayıt olan kullanıcıya `Customer` rolü verilir; Workshop ve Admin hesapları başlangıç verisiyle (seed) oluşturulur.
- **Politikalar:** `WorkshopOnly` (Workshop veya Admin) Esra paneli uçlarında (`/api/workshop/*`), `AdminOnly` (yalnızca Admin) admin paneli uçlarında (`/api/admin/*`) kullanılır.
- **Token:** 60 dakika geçerlidir (`Jwt:ExpirationMinutes`); simetrik anahtarla imzalanır. Issuer, Audience, imza ve süre doğrulanır. Roller `role` claim'inde taşınır.
- **Refresh token yok:** süre dolunca kullanıcı yeniden giriş yapar.
- **Ön yüzde saklama:** token `sessionStorage`'da tutulur; sekme kapanınca silinir.
- **Sırlar:** JWT imza anahtarı (`Jwt:SigningKey`, en az 32 bayt) ve başlangıç hesaplarının e-posta ve şifreleri (`Seed:*`) yalnızca `dotnet user-secrets` ile girilir; `appsettings*.json` dosyalarında değeri boştur.

## Gerekçe

- API durumsuz kalır; sunucuda oturum tutulmaz ve yatay çoğaltma mümkündür (NFR-05).
- SPA ve farklı kökenle cookie, CORS ve CSRF karmaşası olmadan çalışır.
- ASP.NET Core Identity şifre hash'leme, kullanıcı ve rol yönetimini hazır sağlar; ek ücret ya da dış sistem gerekmez.
- 60 dakikalık kısa süre, refresh token olmamasının ve token'ın çalınma riskinin etkisini sınırlar.
- `sessionStorage`, `localStorage`'a göre token'ın tarayıcıda daha kısa yaşamasını sağlar.

## Sonuçlar

### Olumlu

- API durumsuzdur (NFR-05); yetki kontrolü politikalarla tek yerde tanımlanır (NFR-11).
- Kimlik kodu Identity modülünde durur; roller ve politikalar entegrasyon testleriyle sınanabilir.

### Olumsuz

- Kullanıcı 60 dakikada bir ve her yeni sekmede yeniden giriş yapar.
- Çıkış yapmak token'ı yalnızca tarayıcıdan siler; token süresi dolana kadar sunucuda geçerlidir.
- `sessionStorage` XSS'e karşı korumasızdır; ön yüzde güvenilmeyen HTML basılmamalıdır.

### Takip edilecekler

- v1.0'a kalanlar: e-posta doğrulama, şifre sıfırlama (FR-1.5) ve refresh token.
- v1.0'da giriş ucunda hız sınırlama ve zorunlu HTTPS (NFR-12).
- Ön yüzdeki `sessionStorage` saklaması g2-05–08'de uygulanıyor (`feature/g2-05-06-07-08` dalı); dal `main`'e birleşince bu kararın karşılığı repoda tamamlanır.
