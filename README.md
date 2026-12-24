# Tamirhane Yönetim Sistemi

**Canlı demo:** https://tamirhane-demo.onrender.com (şifre gerekmez, giriş ekranından bir rol seç). Ücretsiz sunucu kullanılmadığında uyur, ilk açılış bir dakika kadar sürebilir. Veriler uydurmadır ve her gün başa döner.

Oto tamirhaneleri için sade bir yönetim sistemi. Küçük dükkanlarda defterde ve hafızada duran iki soruya cevap verir: **"Bu araca geçen sefer ne yaptık?"** ve **"Kimin ne kadar borcu var?"**

![Ana sayfa: dükkandaki araçlar ve durumları](docs/ana-sayfa.png)

| Araç geçmişi | İş emri | Borçlar |
|---|---|---|
| ![Plakayla araç geçmişi](docs/arac-telefon.png) | ![İş emri](docs/is-emri-telefon.png) | ![Borçlar](docs/borc-telefon.png) |

![Patronun özet ekranı](docs/ozet.png)

Görüntülerdeki bütün kişi, telefon ve plakalar uydurmadır.

## Neler yapar

- Plakayla araç geçmişi, iş emri, arıza tespiti ve durum geçmişi
- Randevu: günlük ve haftalık görünüm, aynı saat uyarısı, araç gelince tek dokunuşla iş emri
- Parça ve işçilik; eklenen parça stoktan düşer, iptalde geri döner
- Veresiye takibi, kısmi ödeme, ödeme iptali, patron için günlük ve aylık özet
- Alış fiyatı ve kâr takibi, yalnızca patrona açık
- Tedarikçi kaydı, alım geçmişi, tedarikçiye borç ve ödeme takibi
- Azalan parçalardan satın alma siparişi hazırlama, WhatsApp ile gönderme, gelen malı tek seferde stoğa ekleme
- Araç hazır olunca müşteriye hazır WhatsApp mesajı
- Bakım hatırlatma: zamanı yaklaşan araçların listesi, tek dokunuşla mesaj veya randevu
- İşlem kaydı: kim, neyi, ne zaman değiştirdi
- Yazdırılabilir servis formu
- Usta, kasiyer ve patron rolleri; telefonda rahat kullanılan arayüz

## Öne çıkan teknik kararlar

- **Son parçayı iki kişi aynı anda isterse** yalnızca biri alır. Stok, "yeterliyse düş" diyen tek bir SQL sorgusuyla azalır; veritabanı kısıtı da eksiye düşmeyi engeller. ([StockService](backend/src/Api/Parts/StockService.cs))
- **Bağlantı kopup ödeme iki kez gönderilirse** bir kez kaydedilir. Her form tek seferlik bir anahtar (`Idempotency-Key`) taşır. ([AccountEndpoints](backend/src/Api/Accounts/AccountEndpoints.cs))
- **Bir dükkan diğerinin verisini göremez.** Dükkan bilgisi istekten değil oturumdan okunur, her sorguya kendiliğinden eklenir ve ilişkiler veritabanında da dükkana göre kurulur. ([AppDbContext](backend/src/Api/Data/AppDbContext.cs))
- **Stok ve hesap hareketleri silinmez,** hatalar ters kayıtla düzeltilir. Borç ayrı bir alanda tutulmaz, hareketlerin toplamıdır.
- **Testler gerçek PostgreSQL'de koşar** (Testcontainers), eşzamanlı istekler dahil.

Proje, Claude Code ile birlikte geliştirildi. Kararların gerekçeleri `CLAUDE.md` dosyasında.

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

## Demo sürümünü yayınlama

`render.yaml`, uygulamayı Render'ın ücretsiz planına kurar. Veritabanı için ayrı bir PostgreSQL gerekir (örneğin Neon); adresi yalnızca Render ekranındaki `ConnectionStrings__Default` alanına girilir.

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
