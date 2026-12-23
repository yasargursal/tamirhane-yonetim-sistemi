# Tamirhane Yönetim Sistemi

Oto tamirhaneleri için sade bir yönetim sistemi: plakayla araç geçmişi, iş emri, stok ve veresiye takibi.

**Durum:** Geliştiriliyor. API hazır: giriş ve roller, dükkan ayrımı, müşteri, araç, iş emri, stok ve veresiye. Arayüzde araç geçmişi, iş emri, servis formu, müşteri, stok, borç, özet ve kullanıcı yönetimi ekranları hazır. Sırada canlıya alma var.

## Teknolojiler

ASP.NET Core (.NET 10), EF Core, PostgreSQL, Docker Compose, xUnit, Testcontainers, React, TypeScript, Vite, TanStack Query ve Router, Tailwind CSS

## Kurulum

Gerekenler: .NET 10 SDK, Node.js 22 veya üstü ve Docker.

1. `.env.example` dosyasını `.env` adıyla kopyala ve içine bir veritabanı şifresi yaz.
2. API'nin şifrelerini bilgisayarına kaydet. Bunlar repoya girmez:

   ```bash
   cd backend/src/Api
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=tamirhane;Username=tamirhane;Password=ENV_DOSYASINDAKI_SIFRE"
   dotnet user-secrets set "Seed:DemoPassword" "DEMO_KULLANICI_SIFRESI"
   ```

3. Arayüzün paketlerini kur:

   ```bash
   cd frontend
   npm install
   ```

## Çalıştırma

Proje klasöründe:

```bash
docker compose up -d --wait
dotnet run --project backend/src/Api
```

API geliştirme ortamında açılırken tabloları oluşturur ve uydurma veriyi yükler. Kontrol için:

```bash
curl http://localhost:5154/health
```

`Healthy` yanıtı, API'nin veritabanına bağlanabildiğini gösterir.

Arayüz için ikinci bir terminalde:

```bash
cd frontend
npm run dev
```

Sonra tarayıcıda http://localhost:5173 adresini aç. Aynı Wi-Fi'daki telefondan denemek için `npm run dev -- --host` yaz ve ekranda çıkan "Network" adresini telefonda aç.

API'yi doğrudan denemek için (demo kullanıcıları: `patron`, `kasiyer`, `usta`; ikinci dükkanın patronu: `patron2`):

```bash
curl -c cookies.txt -H 'Content-Type: application/json' \
  -d '{"username":"patron","password":"DEMO_KULLANICI_SIFRESI"}' http://localhost:5154/api/auth/login
curl -b cookies.txt http://localhost:5154/api/vehicles/by-plate/34ABC123
```

Tablolara bakmak için:

```bash
docker compose exec db psql -U tamirhane
```

API belgeleri: http://localhost:5154/docs

## Canlıdaki haliyle deneme

`.env` dosyasına `DEMO_PASSWORD` satırını ekle (örneği `.env.example` içinde). Sonra:

```bash
docker compose -f docker-compose.prod.yml up -d --build
```

Uygulama http://localhost:8080 adresinde açılır. Safari, http adresinde oturum çerezini kabul etmeyebilir; Chrome veya Firefox kullan. Arayüz ve API tek pakettedir. Tabloları ayrı bir `migrate` adımı günceller, o bitmeden uygulama açılmaz. Veritabanı geliştirme veritabanından ayrıdır. Paket demo sürümü olarak açılır: veriler her gün başa döner ve kullanıcılar değiştirilemez. Kapatmak için:

```bash
docker compose -f docker-compose.prod.yml down
```

Uygulama bir ters vekilin (reverse proxy) arkasındaysa `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` ayarını ver. Vekil yoksa verme, yoksa kullanıcı kendi IP adresini uydurabilir.

## Testler

Docker açıkken:

```bash
dotnet test backend
cd frontend && npm test
```

Backend testleri geçici bir PostgreSQL'de koşar, geliştirme verisine dokunmaz.

## Veritabanı şemasını değiştirme

```bash
cd backend/src/Api
dotnet ef migrations add DegisikliginAdi -o Data/Migrations
```

## Lisans notu

Arayüzün bileşenleri [Shadcn Admin](https://github.com/satnaing/shadcn-admin) projesinden alınmıştır (MIT). Lisans metni: `frontend/LICENSE.shadcn-admin`.
