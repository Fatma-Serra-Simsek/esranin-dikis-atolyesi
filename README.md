# Esra'nın Dikiş Atölyesi

[![CI](https://github.com/Fatma-Serra-Simsek/esranin-dikis-atolyesi/actions/workflows/ci.yml/badge.svg)](https://github.com/Fatma-Serra-Simsek/esranin-dikis-atolyesi/actions/workflows/ci.yml)

Esra'nın Dikiş Atölyesi; hazır ürün satışı, özel dikim siparişi ve ölçü alma süreçlerini tek bir çevrim içi platformda toplayan bir web uygulamasıdır. Müşteriler ölçülerini girip kumaş ve model seçerek sipariş verebilir; atölye siparişleri tek panelden takip eder. Proje ayrıca dikiş eğitimi içerikleri ve kullanıcılara yardımcı olan bir yapay zekâ asistanı içerir.

## Klasör yapısı

```
.
├── backend/            # .NET Web API
├── frontend/           # React (TypeScript) ön yüz
├── assistant/          # Yapay zekâ asistanı servisi
├── docs/
│   ├── adr/            # Mimari karar kayıtları
│   ├── uml/            # UML diyagramları
│   ├── api/            # API dokümantasyonu
│   ├── wireframes/     # Ekran taslakları
│   ├── scrum/          # Grup kontrolleri, toplantı notları
│   └── ai/             # Yapay zekâ asistanı için hazır istemler
├── load-tests/         # Yük testleri
├── .github/            # PR şablonu ve CI iş akışı (workflows/ci.yml)
├── docker-compose.yml  # Yerel PostgreSQL, Mailpit ve asistan servisi
├── .env.example        # docker-compose için örnek ortam değişkenleri
├── .editorconfig
├── .gitignore
├── AGENTS.md         # Yapay zekâ asistanlarının uyacağı kurallar
├── CONTRIBUTING.md
└── README.md
```

## Kurulum

### Gerekenler

- [Git](https://git-scm.com/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) güncel LTS
- [Python 3.12](https://www.python.org/downloads/) (yalnızca asistan servisini Docker'sız çalıştırmak için)

Ayrıntılı kurulum adımları ekip kanalındaki "Geliştirme Ortamı Kurulum Rehberi"ndedir.

### Adımlar

1. Repoyu OneDrive/iCloud ile eşitlenmeyen kısa bir yola klonlayın (ör. `C:\dev\` veya `~/dev/`):

   ```bash
   git clone https://github.com/Fatma-Serra-Simsek/esranin-dikis-atolyesi.git
   cd esranin-dikis-atolyesi
   ```

2. `.env.example` dosyasını `.env` olarak kopyalayın ve `POSTGRES_PASSWORD` değerini değiştirin:

   ```bash
   cp .env.example .env              # Windows PowerShell: Copy-Item .env.example .env
   ```

   `.env` git'e girmez; gerçek şifreyi hiçbir dosyaya veya koda yazmayın.

3. Docker Desktop'ın çalıştığından emin olun ("Engine running"), sonra servisleri başlatın:

   ```bash
   docker compose up -d
   ```

4. İki servisin çalıştığını kontrol edin. `esra-postgres` için `healthy`, `esra-mailpit` için `running`/`healthy` görmelisiniz:

   ```bash
   docker compose ps
   ```

5. Backend'i derleyin, test edin ve çalıştırın:

   ```bash
   cd backend
   dotnet build
   dotnet test
   dotnet run --project src/EsraAtolye.Api
   ```

   http://localhost:5080/health adresi `Healthy` göstermeli, http://localhost:5080/scalar/v1 açılmalıdır. API bu terminalde çalışmaya devam eder; `Ctrl+C` ile durdurulur.

6. Yeni bir terminalde, repo kökünden ön yüzü kurup çalıştırın:

   ```bash
   cd frontend
   cp .env.example .env              # Windows PowerShell: Copy-Item .env.example .env
   npm ci
   npm run dev
   ```

   http://localhost:5173 açılmalıdır. Ön yüz kontrolleri: `npm run lint`, `npm run typecheck`, `npm run format:check`, `npm run build`.

Ayrıntılar: [backend/README.md](backend/README.md) ve [frontend/README.md](frontend/README.md).

### Servisler

| Servis | Adres | Not |
| --- | --- | --- |
| PostgreSQL 17 | `localhost:5432` | Veriler `pgdata` volume'ünde kalıcıdır |
| Mailpit (SMTP) | `localhost:1025` | Uygulamanın gönderdiği e-postaları yakalar |
| Mailpit (web) | http://localhost:8025 | Yakalanan e-postaları görüntüler |
| Asistan servisi | http://127.0.0.1:8001 | Python (FastAPI); yalnızca API çağırır, tarayıcı doğrudan bağlanmaz |

Veritabanı bağlantı bilgisi (DBeaver gibi bir istemci için):

```
Host=localhost;Port=5432;Database=esra_atolye;Username=esra;Password=<.env'deki şifre>
```

Backend bu dizeyi g2-03'te `dotnet user-secrets` ile kullanacak; bağlantı dizesini koda veya `appsettings.json`'a yazmayın.

### Sık kullanılan komutlar

| Komut | Ne yapar |
| --- | --- |
| `docker compose up -d` | Servisleri arka planda başlatır |
| `docker compose ps` | Servislerin durumunu gösterir |
| `docker compose logs -f postgres` | PostgreSQL loglarını izler |
| `docker compose down` | Servisleri durdurur; veriler kalır |
| `docker compose down -v` | Servisleri durdurur ve **verileri siler** (veritabanını sıfırlar) |

### Sorun giderme

| Belirti | Çözüm |
| --- | --- |
| `docker compose up` 5432 portunun kullanımda olduğunu söylüyor | Bilgisayarda başka bir PostgreSQL çalışıyor. Onu durdurun ya da `.env` içinde `POSTGRES_PORT=5433` yapın (bağlantı dizesindeki portu da değiştirin). |
| `POSTGRES_PASSWORD tanimli olmali` hatası | `.env` dosyası yok veya eksik. 2. adımı tekrarlayın; komutu repo kökünde çalıştırın. |
| `cannot connect to the Docker daemon` / `pipe ... dockerDesktopLinuxEngine` | Docker Desktop açık değil veya henüz başlamadı. Uygulamayı açıp "Engine running" durumunu bekleyin. |
| Windows: "WSL 2 installation is incomplete" / "Virtualization not enabled" | Yönetici PowerShell'de `wsl --update` çalıştırın; BIOS/UEFI'de sanallaştırmanın açık olduğunu kontrol edin. |
| `.env`'deki şifreyi değiştirdim ama bağlanamıyorum | PostgreSQL şifreyi yalnızca ilk kurulumda okur. Veriyi silmek sorun değilse `docker compose down -v` ve `docker compose up -d`. |
| `dotnet restore` var olmayan bir paket klasöründen (ör. DevExpress) söz ediyor | `backend/nuget.config` bunu engeller; komutu `backend/` klasöründe çalıştırdığınızdan emin olun. |

## Asistan servisi

Sohbet penceresinin yanıtlarını üreten ayrı Python 3.12 + FastAPI servisi (`assistant/`, G8). Tarayıcı bu servise doğrudan bağlanmaz; yalnızca .NET API `http://127.0.0.1:8001` adresinden çağırır. Servis veritabanına bağlanmaz: SSS kayıtlarını ve konuşma geçmişini her istekte API gönderir.

| Uç | Ne yapar |
| --- | --- |
| `GET /health` | `{"status":"ok"}` |
| `POST /chat` | `{message, history, faqs}` alır, yanıtı Server-Sent Events akışı olarak döner (`event: done` ile biter) |

### Ortam değişkenleri

`assistant/.env.example` dosyasını `assistant/.env` olarak kopyalayın. `.env` git'e girmez.

| Değişken | Değer |
| --- | --- |
| `ASSISTANT_PROVIDER` | `fake` (anahtarsız sahte yanıtlar; varsayılan, CI ve testler) ya da `gemini` |
| `GEMINI_API_KEY` | Gemini API anahtarı (yalnızca `gemini` için). Anahtarı yalnızca `assistant/.env` dosyasına yazın |
| `GEMINI_MODEL` | Model adı (varsayılan `gemini-2.5-flash`) |
| `LOG_LEVEL` | `INFO`, `DEBUG`, `WARNING` |

### Docker ile

```bash
docker compose up -d assistant
curl http://127.0.0.1:8001/health
```

`assistant/.env` yoksa servis sahte sağlayıcıyla açılır.

### Docker'sız

```bash
cd assistant
python3.12 -m venv .venv
source .venv/bin/activate          # Windows PowerShell: .venv\Scripts\Activate.ps1
pip install -r requirements-dev.txt
cp .env.example .env               # Windows PowerShell: Copy-Item .env.example .env
uvicorn app.main:app --host 127.0.0.1 --port 8001
```

Deneme: `curl -N -X POST http://127.0.0.1:8001/chat -H "Content-Type: application/json" -d '{"message":"Merhaba"}'`

Kontroller (CI'daki `assistant` işiyle aynı): `ruff check .`, `ruff format --check .`, `pytest`.

Paket sürümleri `requirements.txt` (çalışma zamanı) ve `requirements-dev.txt` (geliştirme) dosyalarında sabittir. Yeni paket takım liderinin onayıyla eklenir.

### Değerlendirme (g8-10)

20 soruluk set `assistant/eval/questions.yaml`'dadır (14 bilgi tabanı, 3 fiyat ve tarih tuzağı, 3 konu dışı). Servis açıkken `assistant/` klasöründe:

```bash
python -m eval.run_eval --label gemini-2.5-flash --out ../docs/scrum/g8-degerlendirme.md --min-correct 17 --require-traps
```

Betik soruları servise, `backend/.../Assistant/Seed/faqs.json`'daki SSS'lerle gönderir; yanıtı, ilk parça süresini ve otomatik denetimin sonucunu tabloya yazar ve `--out` dosyasına ekler. "belirsiz" satırları bir kişi okuyup işaretler. `.NET` API üzerinden denemek için `--api http://localhost:5080` (dakikada 10 mesaj sınırında `Retry-After` kadar bekler). CI aynı betiği sahte sağlayıcıyla duman testi olarak koşar.

## Çalışma kuralları

Görev akışı, dal adlandırma, commit mesajları ve PR süreci için [CONTRIBUTING.md](CONTRIBUTING.md) dosyasına bakın. Yapay zekâ asistanı (Cursor, Antigravity) kullanıyorsanız kurallar [AGENTS.md](AGENTS.md) dosyasındadır.

## Ekip

<!-- Her ekip üyesi kendi dalında açtığı PR ile adını bu listeye ekler. -->
