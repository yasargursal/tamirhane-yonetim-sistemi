# Tamirhane Yönetim Sistemi

Oto tamirhaneleri için sade bir yönetim sistemi: plakayla araç geçmişi, iş emri, stok ve veresiye takibi.

**Durum:** Geliştiriliyor. API hazır: giriş ve roller, dükkan ayrımı, müşteri, araç, iş emri, stok ve veresiye. Arayüz henüz yok.

## Teknolojiler

ASP.NET Core (.NET 10), EF Core, PostgreSQL, Docker Compose, xUnit, Testcontainers

## Kurulum

Gerekenler: .NET 10 SDK ve Docker.

1. `.env.example` dosyasını `.env` adıyla kopyala ve içine bir veritabanı şifresi yaz.
2. API'nin şifrelerini bilgisayarına kaydet. Bunlar repoya girmez:

   ```bash
   cd backend/src/Api
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=tamirhane;Username=tamirhane;Password=ENV_DOSYASINDAKI_SIFRE"
   dotnet user-secrets set "Seed:DemoPassword" "DEMO_KULLANICI_SIFRESI"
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

Giriş yapmak için (demo kullanıcıları: `patron`, `kasiyer`, `usta`; ikinci dükkanın patronu: `patron2`):

```bash
curl -c cookies.txt -H 'Content-Type: application/json' \
  -d '{"username":"patron","password":"DEMO_KULLANICI_SIFRESI"}' http://localhost:5154/api/auth/login
curl -b cookies.txt http://localhost:5154/api/vehicles/by-plate/34ABC123
```

Tablolara bakmak için:

```bash
docker compose exec db psql -U tamirhane
```

## Testler

Docker açıkken:

```bash
dotnet test backend
```

Testler geçici bir PostgreSQL'de koşar, geliştirme verisine dokunmaz.

## Veritabanı şemasını değiştirme

```bash
cd backend/src/Api
dotnet ef migrations add DegisikliginAdi -o Data/Migrations
```
