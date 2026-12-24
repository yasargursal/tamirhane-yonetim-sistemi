# Tamirhane Yönetim Sistemi

Sanayideki dükkanlar için sade bir yönetim sistemi. İlk hedef oto tamirhaneleri.
Yaşar bu projeyi kendini geliştirmek ve CV'sine eklemek için yapıyor.

**Durum (24 Aralık 2026):** İlk 4 adım tamamlandı, backend ilk sürüm için hazır. 5. adım (arayüz) bitti, Yaşar gerçek telefonda denedi. 6. adım (canlıya alma): demo https://tamirhane-demo.onrender.com adresinde yayında. 7. adımdan randevu eklendi (API, günlük ve haftalık görünüm, iş emrine dönüştürme). Alış fiyatı ve kâr takibi ile işlem kaydı ekranı da eklendi. Araç hazır olunca WhatsApp ile haber verme düğmesi ve bakım hatırlatma listesi eklendi. Tedarikçi ve satın alma modülü (Yaşar istedi) bitti: tedarikçi kaydı ve alım geçmişi, tedarikçiye borç, satın alma siparişi. Kurulum adımları `README.md` dosyasında.

## Claude için çalışma kuralları

- Türkçe ve sade yaz. Kod, tablo ve değişken adları İngilizce olsun.
- Bu bir öğrenme projesi. Önemli bir karar veya yeni bir kavram geçtiğinde nedenini kısaca açıkla. Yaşar her parçayı mülakatta anlatabilmeli.
- Küçük adımlarla ilerle. Her adımın sonunda çalışan bir şey olsun ve nasıl deneneceğini söyle.
- Kapsam dışında yeni bir modül eklemeden önce sor.
- Yalnızca uydurma müşteri, telefon ve plaka kullan. Şifre ve anahtarları repoya koyma.
- Bir karar değişirse bu dosyayı da güncelle.

## Kararların durumu

| Konu | Durum |
|---|---|
| Sanayi dükkanları için sistem | Yaşar'ın fikri |
| Önce çalışan sürüm, sonra ustalardan gelen geri bildirimle geliştirme | Yaşar'ın kararı |
| Kodun terminalde yazılması | Yaşar'ın kararı |
| İlk dükkan türünün oto tamirhanesi olması | Claude önerdi, Yaşar itiraz etmeden "başlayalım" dedi |
| İlk sürümün kapsamı ve teknolojiler | Claude'un önerisi, Yaşar bu dosyanın bunlarla hazırlanmasını istedi |
| Veritabanı tasarımı ve iş kuralları | Claude'un taslağı, 1. adımda uygulandı. Yaşar ayrıntılı incelemedi |
| Kaldırılan satırın silinmeyip `removed_at` ile işaretlenmesi | Claude önerdi, Yaşar onayladı |

Şu an danışılacak bir dükkan yok. İş akışıyla ilgili varsayımlar gerçek ustalarla doğrulanmadı, bu yüzden değişebilir.

## Çözülen sorun

Birçok küçük dükkanda işler defter, WhatsApp ve ustanın hafızasıyla yürür. "Bu araca geçen sefer ne yaptık?" ve "Kimin ne kadar borcu var?" sorularının cevabı kaybolur. Hazır programlar zaten var, bu projenin farkı sadelik olmalı. Arayüz telefonda rahat kullanılmalı.

Temel akış:

1. Araç gelir, plaka girilir. Kayıtlıysa geçmişi görünür, değilse müşteri ve araç eklenir.
2. İş emri açılır.
3. Parça ve işçilik eklenir. Eklenen parça stoktan düşer.
4. İş biter, müşteriye haber verilir (telefonla veya hazır WhatsApp mesajıyla).
5. Araç teslim edilir. Tutar ödenir veya veresiye kalır.

## İlk sürümün kapsamı

- Müşteri ve araç kaydı, plakayla geçmişi görme
- İş emri: bekliyor, yapılıyor, hazır, teslim edildi
- Parça stoğu
- Veresiye (cari hesap) takibi
- Bunların çalışması için gereken giriş ekranı ve roller

**Sonraya kalanlar:** sesle iş emri (yıldız özellik), fotoğraftan plaka okuma, otomatik müşteri bildirimi.

**Kapsam dışı:** genel muhasebe, e-fatura, insan kaynakları.

## Teknoloji

| Katman | Seçim | Not |
|---|---|---|
| Backend | ASP.NET Core, .NET 10 (LTS) | .NET 8 ve 9'un desteği Kasım 2026'da bitti |
| Veri erişimi | EF Core 10 + Npgsql | Şema migration ile yönetilir |
| Veritabanı | PostgreSQL | Docker ile çalışır |
| Arayüz | React + TypeScript, [Shadcn Admin](https://github.com/satnaing/shadcn-admin) | MIT lisanslı; lisans metnini repoda koru, README'de belirt |
| Test | xUnit + Testcontainers | Stok ve yetki testleri gerçek PostgreSQL'de koşmalı |
| Çalıştırma | Docker Compose | |

Arayüz kuralları:

- Shadcn Admin'den yalnızca ayar dosyaları ve `components/ui` alındı. Demo sayfaları ve yan menü alınmadı. Yeni bir bileşen gerekirse aynı yerden eklenir.
- Sayfa düzeni önce telefona göre yapılır. Bölümler telefonda alt menüde, geniş ekranda sol menüdedir. Dokunulan öğeler en az 44 piksel yüksekliğindedir. Açık tema varsayılandır, koyu tema kullanıcı menüsünden seçilir ve cihazda hatırlanır (Yaşar siyah görünümü beğenmedi).
- Uygulama telefonun ana ekranına eklenebilir (`public/manifest.webmanifest`). Çevrimdışı çalışmaz, çünkü eski stok ve borç bilgisi göstermek yanıltıcı olur. Uygulamanın adı değişirse `index.html`, bu dosya ve giriş ekranı birlikte güncellenir.
- API çağrıları `src/lib/api.ts`, sorgular `src/lib/queries.ts` üzerinden yapılır. Sunucu verisi TanStack Query'de tutulur.
- Bir konuya ait formlar `src/features/<konu>` içindedir. İş emrini değiştiren her işlem `useChangeOrder` üzerinden yapılır; hata olsa da ekran sunucudaki son hali yeniden çeker.
- Başarılı her değişiklikte "Kaydedildi" bildirimi `main.tsx` içinden kendiliğinden çıkar. İstemeyen işlem `meta: { silent: true }` yazar. Hatalar bildirimle değil, formun içinde gösterilir.
- Kullanıcının yazdığı sayılar `parseNumber` ile okunur (`1.250,50` ve `4,5`). Sayı alanları `NumberField` ile yapılır: harf girmez, birim (`TL`, `km`) sağda görünür, kilometre yazarken noktayla ayrılır. Fiyat yazarken kendiliğinden noktalanmaz, çünkü `12.5` yazan kişinin tutarı `125` olabilirdi.
- Plaka `PlateField` ile üç kutuya yazılır: il kodu, harf, rakam.
- Adresler `src/routes` içindeki dosyalardan üretilir. `_authenticated` altındaki sayfalar giriş ister.

Önerilen klasör yapısı:

```
backend/
  src/Api/          tek proje; modüller klasörlerle ayrılır
  tests/Api.Tests/
frontend/
docker-compose.yml
CLAUDE.md
README.md
```

Tek backend projesiyle başla. Katmanlı mimari veya mikroservis bu boyut için gereksiz karmaşıklık getirir.

## Veritabanı tasarımı (taslak)

Genel kurallar:

- Anahtarlar `uuid`. Zamanlar `timestamptz` ve UTC; ekranda Türkiye saatiyle gösterilir.
- Para `numeric(12,2)`, miktar `numeric(12,3)` (litreyle satılan yağ gibi). `float` kullanma.
- `shops` ve `data_protection_keys` (oturum çerezinin anahtarları, uygulamaya aittir) dışındaki her tabloda `shop_id` bulunur. Çok dükkan desteğini sonradan eklemek zordur, o yüzden baştan konur.
- Bir dükkanın kaydı başka dükkanın kaydına bağlanamasın diye ilişkiler `(shop_id, id)` üzerinden kurulur. Bunun için hedef tabloda `unique (shop_id, id)` gerekir.

```mermaid
erDiagram
  shops ||--o{ users : ""
  shops ||--o{ customers : ""
  shops ||--o{ parts : ""
  customers ||--o{ vehicles : ""
  customers ||--o{ work_orders : ""
  vehicles ||--o{ work_orders : ""
  vehicles ||--o{ appointments : ""
  work_orders |o--o| appointments : ""
  work_orders ||--o{ work_order_items : ""
  work_orders ||--o{ work_order_status_changes : ""
  parts ||--o{ work_order_items : ""
  parts ||--o{ stock_movements : ""
  shops ||--o{ suppliers : ""
  suppliers ||--o{ stock_movements : ""
  suppliers ||--o{ supplier_transactions : ""
  stock_movements ||--o{ supplier_transactions : ""
  suppliers ||--o{ purchase_orders : ""
  purchase_orders ||--o{ purchase_order_items : ""
  parts ||--o{ purchase_order_items : ""
  stock_movements |o--o| purchase_order_items : ""
  work_order_items ||--o{ stock_movements : ""
  customers ||--o{ account_transactions : ""
  work_orders ||--o{ account_transactions : ""
  users ||--o{ audit_entries : ""
```

Aşağıda `shop_id` ve `created_at` tekrar yazılmadı. `?` boş bırakılabilen alanı gösterir.

| Tablo | Alanlar |
|---|---|
| `shops` | id, name, phone?, next_work_order_no, next_purchase_order_no |
| `users` | id, full_name, username (unique), password_hash, role (`owner`, `cashier`, `mechanic`), is_active |
| `customers` | id, full_name, phone?, note? |
| `vehicles` | id, customer_id, plate, brand?, model?, year?, next_service_on?, next_service_km?, service_reminded_on? |
| `appointments` | id, vehicle_id, scheduled_on, scheduled_time, status, complaint, cancel_reason?, work_order_id? |
| `work_orders` | id, number, customer_id, vehicle_id, assigned_user_id?, status, complaint, diagnosis?, odometer_km?, estimated_delivery_on?, delivered_at? |
| `work_order_status_changes` | id, work_order_id, old_status?, new_status, user_id |
| `work_order_items` | id, work_order_id, type (`part`, `labor`), part_id?, description, quantity, unit_price, unit_cost?, removed_at? |
| `parts` | id, name, code?, unit, quantity_on_hand, min_quantity, sale_price, purchase_price?, is_active |
| `suppliers` | id, name, contact_name?, phone?, note?, is_active |
| `stock_movements` | id, part_id, supplier_id?, quantity_change, reason (`purchase`, `work_order`, `return`, `correction`, `purchase_cancellation`), unit_cost?, work_order_item_id?, cancels_movement_id?, user_id, note?, idempotency_key? |
| `purchase_orders` | id, number, supplier_id, status (`open`, `received`, `cancelled`), note?, user_id, idempotency_key? |
| `purchase_order_items` | id, purchase_order_id, part_id, quantity, stock_movement_id? |
| `supplier_transactions` | id, supplier_id, type (`purchase`, `payment`, `correction`, `cancellation`), amount, payment_method?, stock_movement_id?, cancels_transaction_id?, user_id, note?, idempotency_key? |
| `account_transactions` | id, customer_id, work_order_id?, type (`charge`, `payment`, `correction`, `cancellation`), amount, payment_method?, cancels_transaction_id?, user_id, note?, idempotency_key? |
| `audit_entries` | id, user_id, action (`created`, `updated`, `removed`), entity, entity_id, subject_id, changes (jsonb) |

Kısıtlar ve indeksler:

- `vehicles`: `unique (shop_id, plate)`. Plaka boşluksuz ve büyük harfle saklanır (`34ABC123`), ekranda boşluklu gösterilir. API yalnızca Türk plakası kabul eder (il kodu 01-81, 1-3 harf, 2-5 rakam; Yaşar'ın kararı). Yabancı plaka şimdilik girilemez.
- `appointments`: bir aracın aynı güne tek randevusu olur (kısmi unique indeks: `where status <> 'cancelled'`). `work_order_id` yalnızca `arrived` durumunda doludur.
- `work_orders`: `unique (shop_id, number)`; ayrıca `(shop_id, status)` ve `(shop_id, vehicle_id)` indeksleri.
- `parts`: `check (quantity_on_hand >= 0)`.
- `stock_movements`: `unique (shop_id, idempotency_key)`.
- `suppliers`: `unique (shop_id, name)`. `stock_movements.supplier_id` yalnızca `purchase` hareketinde dolu olabilir.
- `supplier_transactions`: `purchase` artı, `payment` eksi tutardır. Bir stok girişi bir kez borç yazar (kısmi unique indeks), bir kayıt bir kez iptal edilir. Alım iptali de `unique (shop_id, cancels_movement_id)` ile bir kez yapılır.
- `purchase_orders`: `unique (shop_id, number)`. `purchase_order_items`: bir parça siparişte bir kez geçer, bir stok hareketi tek satıra bağlanır.
- `work_order_items`: `quantity > 0`. `part` satırında `part_id` dolu, `labor` satırında boş olmalı.
- `account_transactions`: `(shop_id, customer_id)` indeksi, `unique (shop_id, idempotency_key)`. `charge` artı, `payment` eksi tutardır; `correction` iki yönde olabilir, `cancellation` artıdır ve `cancels_transaction_id` ile iptal ettiği ödemeye bağlanır (`unique (shop_id, cancels_transaction_id)`). `payment_method`: `cash`, `card`, `transfer`.

## İş kuralları

**Randevu**
- Durumlar: `expected`, `arrived`, `cancelled`. Yalnızca `expected` randevu değişir. Gelmeyen müşterinin randevusu iptal edilir, nedeni yazılabilir.
- Randevuyu dükkan girer. Müşterinin kendisinin randevu alması kapsam dışıdır (herkese açık sayfa, SMS doğrulama ve KVKK gerektirir).
- Aynı saate birden çok randevu verilebilir, çünkü dükkanda birden çok usta olabilir. Ekran uyarır, API engellemez.
- Gün ve saat dükkanın duvar saatidir (`date` ve `time`), UTC'ye çevrilmez. Geçmiş güne randevu verilmez.
- Müşteri ayrıca saklanmaz, aracın sahibinden okunur.
- Randevu formu araç sayfasındadır (`/vehicles/$plate?appointment=gün`). Randevular sayfası yalnızca plakayı sorar; plaka kayıtlı değilse önce araç kaydedilir, sonra form kendiliğinden açılır.
- "Araç geldi, iş emri aç" düğmesi bugünün ve geçmiş günlerin beklenen randevularında çıkar. Araç sayfasında o gün randevu varsa "Yeni iş emri" yerine bu düğme görünür, yoksa randevu "bekleniyor" kalırdı.
- Haftalık görünüm (`/appointments?view=week`) yalnızca genel bakıştır, pazartesi başlar ve iptal edilenleri göstermez. Düzenleme, iptal ve "Araç geldi" günlük listede yapılır.
- Günü geçtiği halde `expected` kalan randevu ekranda "Gelmedi" görünür.
- Araç gelince iş emri aynı transaction içinde açılır ve randevuya bağlanır. İstek tekrar gelirse ikinci iş emri açılmaz, ilki döner.
- Geniş ekranda sol menüde kendi bölümü olur. Telefonda alt menü dolu olduğu için Araçlar sayfasının üstünde "Bugün beklenenler" olarak görünür (Yaşar'ın kararı).

**İş emri**
- Durumlar: `waiting`, `in_progress`, `ready`, `delivered`. Sohbette olmayan `cancelled` durumunu da öneriyorum, çünkü müşteri vazgeçebilir.
- Araç satılıp sahibi değişebilir. Bu yüzden iş emri, o günkü müşteriyi kendi üzerinde de tutar. Müşteri sayfasında araçlar bugünkü sahibine, iş emirleri o günkü müşteriye göre görünür.
- `GET /api/customers/{id}` ustaya da açıktır, bu yüzden borç içermez. Ekran borcu `/account` üzerinden, yalnızca patron ve kasiyer için okur.
- Parça adı ve fiyatı satıra kopyalanır. Parçanın fiyatı sonradan değişince eski iş emirleri değişmez.
- Satır silinmez, `removed_at` doldurulur. Stok hareketleri satıra bağlı kaldığı için silmeye veritabanı da izin vermez. Toplam hesaplanırken kaldırılan satırlar atlanır.
- Teslim edilen iş emrinin satırları kilitlenir.
- Numara, `shops.next_work_order_no` aynı transaction içinde artırılarak alınır.
- `waiting`, `in_progress` ve `ready` arasında serbestçe geçilir. `delivered` ve `cancelled` son durumdur, iş emri bir daha değişmez.
- İş emrini değiştiren her işlem önce satırı `FOR UPDATE` ile kilitler (`ChangeOpenOrderAsync`).
- Her durum değişikliği `work_order_status_changes` tablosuna yazılır (`ChangeOpenOrderAsync` içinde, tek yerden). Kayıtlar değiştirilmez ve silinmez.
- Kilometre önceki kayıttan düşükse ekran uyarır ve onay ister, API engellemez.
- `ready` durumunda "WhatsApp ile haber ver" düğmesi çıkar. Ücretli API yerine `wa.me` bağlantısı kullanılır: mesaj hazır gelir, göndere kullanıcı basar. Gönderilip gönderilmediği bilinemediği için kaydı tutulmaz. Kendiliğinden giden bildirim hâlâ kapsam dışıdır.
- Tahmini teslim tarihi yalnızca gündür ve bağlayıcı değildir. Geçerse açık iş emrinde uyarı rengiyle görünür, hiçbir işlemi engellemez.
- İş emri listesi numaraya göre sayfalanır (`before` ve `limit`), kaç kaydın atlanacağına göre değil.
- Servis formu (`/work-orders/$id/print`) ayrı kütüphane kullanmaz, PDF'i tarayıcının yazdırma ekranı üretir. Ödeme ve kalan borç yazmaz, çünkü borç iş emrine değil müşteriye bağlıdır ve usta göremez.
- Şikayet (`complaint`) müşterinin sözü, arıza tespiti (`diagnosis`) ustanın bulduğudur.
- Satır tutarı kuruşa yuvarlanır, toplam yuvarlanmış tutarlardan hesaplanır.

**Bakım hatırlatma**
- Bir aracın tek bakım planı vardır ve `vehicles` üzerindedir. Eski planlar işlem kaydında görünür. Teslim formunda veya araç sayfasında yazılır; teslimde boş bırakılırsa kayıtlı plan değişmez.
- Hatırlatmayı tarih tetikler, kilometre isteğe bağlıdır. Kilometre ancak araç dükkana gelince öğrenildiği için tek başına plan olamaz.
- Liste (`/api/service-reminders`) her okumada hesaplanır, arka plan görevi yoktur. Bakımına en fazla 30 gün kalan, günü geçen veya son gelişinde kilometresi dolmuş araçlar girer. Dükkanda açık iş emri olan araç girmez.
- Mesajın gönderildiği bilinemez, "Haber verildi" işaretini kullanıcı koyar ve geri alabilir. Plan değişince işaret silinir. Randevusu olan araca haber verilmesi istenmez.
- Plan geçmiş bir güne veya 5 yıldan sonrasına yazılamaz.
- Bütün roller görür ve düzeltir. Geniş ekranda sol menüde "Bakım" bölümüdür, telefonda Araçlar sayfasından açılır (`/reminders`).

**Stok**
- Parça iş emrine eklenince stok düşer, satır kaldırılınca veya iş emri iptal edilince geri gelir.
- Parça silinmez. Patron "Parçayı kaldır" düğmesiyle `is_active` alanını kapatır ve istediğinde geri getirir.
- `quantity_on_hand` yalnızca bir `stock_movements` kaydıyla aynı transaction içinde değişir. Hareketler silinmez, hatalar ters kayıtla düzeltilir.
- Stok girişi ve düzeltme isteği de ödeme gibi `Idempotency-Key` ister (`Common/Idempotency.cs`).
- İki kişi son parçayı aynı anda kullanabilir. Önce okuyup sonra yazmak yerine tek sorgu kullan:

```sql
UPDATE parts
SET quantity_on_hand = quantity_on_hand - @qty
WHERE id = @partId AND shop_id = @shopId AND quantity_on_hand >= @qty;
```

  Etkilenen satır sayısı 0 ise "stok yetersiz" hatası dön (HTTP 409) ve transaction'ı geri al. Kodda bunu yalnızca `StockService` yapar, stok başka yerden değiştirilmez.

**Tedarikçi**
- Tedarikçi stok girişinde seçilir ve isteğe bağlıdır. Alım geçmişi ayrı tabloda tutulmaz, `purchase` hareketlerinden okunur.
- Tedarikçi silinmez, patron `is_active` ile kaldırır ve geri getirebilir. Kaldırılan tedarikçiye yeni alım yazılamaz.
- Kasiyer tedarikçiyi görür, ekler ve düzeltir. Alım geçmişi alış fiyatı içerdiği için yalnızca patrona açıktır (`/suppliers/{id}/purchases`). Usta tedarikçileri göremez.
- Tedarikçi ve alış fiyatı yazılan stok girişi tedarikçiye borç yazar (miktar x fiyat). Peşin ödendiyse (`paidWith`) aynı transaction içinde ödeme de yazılır. Fiyat yazılmazsa borç oluşmaz.
- Borç hareketlerin toplamıdır, müşteri hesabıyla aynı kurallar geçerlidir: ödeme borçtan fazla olamaz, `Idempotency-Key` istenir, hatalı kayıt ters kayıtla düzeltilir. Arayüzde de aynı formlar kullanılır (`account-forms.tsx`, farklar `account-target.ts` içinde).
- Yanlış alımı patron iptal eder: miktar stoktan düşer, o alımla yazılan borç ve peşin ödeme geri alınır. Sonradan yapılan ödemeye dokunulmaz, hesap eksiye düşerse tedarikçi dükkana borçludur. Parça kullanıldıysa ve stok yetmiyorsa alım iptal edilemez. Parçanın son alış fiyatı değişmez.
- Kilit sırası önce parça, sonra tedarikçidir. Ters sırada iki işlem birbirini kilitleyebilir.
- Hesabı kapalı olmayan tedarikçi kaldırılamaz.
- Tedarikçi borcu ve hesabı yalnızca patrona açıktır, çünkü tutarlar alış fiyatını ele verir. Kasiyer stok girişinde peşin veya veresiye seçebilir.
- Tedarikçiye ödenen para özetteki tahsilattan ve kârdan düşülmez. Kâr, parça satılınca alış fiyatıyla zaten hesaplanır; ödeme de düşülseydi maliyet iki kez sayılırdı.
- Telefonda alt menü dolu olduğu için Stok sayfasından açılır (`/suppliers`).

**Satın alma siparişi**
- Sipariş stoğu ve borcu değiştirmez. İkisi de mal gelince, tekli stok girişiyle aynı kodla (`StockService.PurchaseAsync`) ve tek transaction içinde yazılır.
- "Sipariş verilmesi gerekenler" (`/api/purchase-needs`) her okumada hesaplanır: eldeki miktar ile açık siparişlerde beklenen miktarın toplamı en az miktarın altındaysa parça listeye girer. Öneri en az miktara tamamlar, yukarı yuvarlanır ve değiştirilebilir. Tedarikçi olarak parçanın son alındığı firma önerilir. Sipariş kendiliğinden verilmez.
- Kaydedilen siparişin satırları değişmez; yanlışsa iptal edilip yeniden verilir. Teslim alınan ve iptal edilen sipariş son durumdadır.
- Teslimde gelen miktar ve alış fiyatı yazılır. Sipariş bir kez teslim alınır: eksik gelen parça için açık kalmaz, parça hâlâ azsa listeye yeniden düşer. Hiçbiri gelmediyse sipariş iptal edilir.
- Peşin ödeme için gelen her parçanın fiyatı gerekir. Yanlış teslim, alım iptaliyle parça parça düzeltilir.
- Sipariş yanıtlarında alış fiyatı yoktur, çünkü kasiyer de görür. Usta siparişleri göremez.
- Sipariş verirken de kilit sırası önce parçalar (kimlik sırasıyla), sonra tedarikçidir. Test, ters sırada kilitlenme olduğunu gösterdi.
- Açık siparişi olan tedarikçi kaldırılamaz.
- WhatsApp mesajı `wa.me` ile hazırlanır, göndere kullanıcı basar; gönderildiği bilinemez.
- Stok sayfasından açılır (`/purchase-orders`).

**Veresiye**
- Teslimde iş emrinin toplamı kadar `charge` yazılır. Ödeme alındıysa aynı transaction içinde `payment` de yazılır.
- Yalnızca `ready` durumundaki iş emri teslim edilir. Tutarı sıfırsa `charge` yazılmaz.
- Ödeme borçtan fazla olamaz. Aynı anda gelen ödemeler için müşteri satırı `FOR UPDATE` ile kilitlenir.
- Müşterinin borcu, hareketlerinin toplamıdır. Bakiye ayrı bir alanda tutulmaz.
- Ödeme ve hesap düzeltme isteği `Idempotency-Key` başlığı ister. Aynı anahtar ikinci kez gelirse yeni kayıt yazılmaz, güncel hesap döner. Anahtar aynı ama tutar farklıysa 409 döner.
- Özet ekranındaki gün ve ay Türkiye saatine göre başlar. Yalnızca `payment` sayılır, `correction` kasaya giren para değildir. İptal edilen ödeme sayılmaz, ödemenin alındığı günün toplamından da çıkar.
- Yanlış girilen ödemeyi patron, nedenini yazarak iptal eder. Ödeme silinmez, ters kayıt (`cancellation`) yazılır ve borç geri gelir. Bir ödeme bir kez iptal edilebildiği için bu istek `Idempotency-Key` istemez. İptal geri alınamaz, gerekirse ödeme yeniden girilir.
- Kısmi ödeme mümkündür. Bir iş emri için ikinci kez `charge` yazılamaz (kısmi unique indeks: `where type = 'charge'`).

**Alış fiyatı ve kâr**
- `parts.purchase_price` son alış fiyatıdır, boşsa bilinmiyor demektir. Stok girişinde yazılırsa güncellenir, yazılmazsa eskisi kalır. Ortalama maliyet hesaplanmaz.
- Parça iş emrine eklenince alış fiyatı da satıra kopyalanır (`unit_cost`). Sonraki alımlar eski işlerin kârını değiştirmez.
- Alış fiyatı bilinmeyen parça kâra katılmaz, satış tutarı ayrıca gösterilir. Sıfır maliyet sayılsaydı kâr şişerdi.
- Kâr = parça satışı - parça alışı + işçilik. Teslim gününe göre sayılır, ödemeye bakılmaz. Kira ve maaş gibi giderler ile hesap düzeltmeleri düşülmez.
- Alış fiyatı ve kâr yalnızca patrona açıktır. `PartResponse`, `WorkOrderResponse` ve stok hareketlerine eklenmez, ayrı adreslerden okunur (`/parts/{id}/cost`, `/profit`, `/work-orders/{id}/profit`). Kasiyer stok girişinde alış fiyatı yazabilir ama okuyamaz.

**İşlem kaydı**
- `AppDbContext.SaveChanges` her ekleme ve değişikliği `AuditLog` ile kendiliğinden `audit_entries` tablosuna yazar. Endpoint'lerde ayrıca kod yazılmaz. Kayıt, işlemle aynı transaction'dadır: işlem geri alınırsa kaydı da kalmaz.
- Yeni tablo veya alan eklenince `AuditLog` içinde yazılacak ya da bilerek atlanacak diye belirtilir, yoksa test düşer.
- `ExecuteUpdate` ve ham SQL kayda geçmez. Stok miktarı ve girişte güncellenen alış fiyatı bu yüzden stok hareketinin kaydından okunur. Bunlarla yeni bir değişiklik yapılacaksa kaydı ayrıca düşün.
- Şifre ve özeti asla yazılmaz, yalnızca "şifresi değişti" bilgisi tutulur.
- Teslimin borcu, stok girişinin tedarikçiye yazdığı borç ve iş emrinden gelen stok hareketleri ayrıca yazılmaz, çünkü asıl işlem zaten kayıtlıdır. Giriş ve çıkışlar kaydedilmez.
- Kayıtlar uygulamadan değiştirilemez ve silinemez. Yalnızca patrona açıktır (`/activity`), hesap menüsünden açılır. Eski telefon ve adları da tuttuğu için KVKK çalışmasında saklama süresi belirlenmeli.

**Yetki**

| İşlem | Usta | Kasiyer | Patron |
|---|:-:|:-:|:-:|
| Müşteri, araç, randevu, bakım planı ve iş emri görme, ekleme | ✓ | ✓ | ✓ |
| İş emrine parça ve işçilik ekleme | ✓ | ✓ | ✓ |
| Teslim etme, ödeme alma, borçları görme | | ✓ | ✓ |
| Stok girişi, satın alma siparişi, tedarikçi görme ve düzeltme | | ✓ | ✓ |
| Fiyat, stok ve hesap düzeltme, ödeme iptali, kullanıcı yönetimi | | | ✓ |
| Özet ekranı, alış fiyatı, alım geçmişi ve iptali, tedarikçi hesabı, kâr ve işlem kaydı | | | ✓ |

- `shop_id` hiçbir zaman istekten alınmaz, oturumdaki kullanıcıdan okunur. EF Core global query filter ile tüm sorgulara uygulanır. Ham SQL'de filtreyi elle yaz. `IgnoreQueryFilters` yalnızca giriş, oturum doğrulama ve başlangıç verisinde kullanılır. Başka dükkana yazmayı `AppDbContext.SaveChanges` içindeki kontrol engeller.
- Yetki kontrolü backend'de yapılır, arayüzde düğmeyi gizlemek yetmez.
- Giriş için ASP.NET Core Identity'nin şifre özetleme aracını ve HttpOnly çerez kullan. Giriş denemeleri IP başına dakikada 10 ile sınırlıdır.
- Yetkisi belirtilmeyen her endpoint giriş ister. Herkese açık olanlar `AllowAnonymous` ile işaretlenir.
- Oturum 12 saat sürer. Kullanıcı kapatılınca, rolü veya şifresi değişince açık oturumu hemen düşer.
- Kullanıcı adı tüm sistemde tektir ve küçük harflidir (`a-z 0-9 . _ -`). Kullanıcı silinmez, `is_active` ile kapatılır.
- Demo sürümü (`Demo:Enabled`) yalnızca herkese açık deneme adresinde açılır: kullanıcılar değiştirilemez, veri her gün Türkiye saatiyle gece yarısından sonra silinip yeniden yüklenir, giriş ekranı şifresiz giriş sunar. Veritabanında demo olmayan bir dükkan varsa hiçbir şey silinmez.
- Patron kendi rolünü değiştiremez ve kendi hesabını kapatamaz.

## Yol haritası

1. **İskelet ve veritabanı:** repo, Docker Compose ile PostgreSQL, API projesi, tablolar, migration, uydurma başlangıç verisi.
   *Bitti sayılır:* tek komutla veritabanı kalkıyor, API sağlık kontrolü yanıt veriyor, tablolar oluşuyor.
2. **Giriş, roller ve dükkan ayrımı.**
   *Bitti sayılır:* bir dükkanın kullanıcısının diğerinin verisini göremediğini gösteren test geçiyor.
3. **Müşteri, araç ve iş emri API'si.**
   *Bitti sayılır:* plakayla aracın geçmişi geliyor.
4. **Stok ve veresiye.**
   *Bitti sayılır:* son parçayı aynı anda isteyen iki istekten yalnızca biri başarılı oluyor ve bunu test kanıtlıyor.
5. **Arayüz:** giriş, plaka arama, iş emri, stok ve borç ekranları. Telefonda denenir.
6. **Canlıya alma:** demo adresi, test kullanıcısı, README. Ters proxy arkasında `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` ver, yoksa giriş sınırı tüm kullanıcılara ortak uygulanır; Render'da araya Cloudflare ve birden çok vekil girdiği için bu tek başına yetmez, `ReverseProxy__ClientIpHeader=CF-Connecting-IP` de verilir. Bu başlığı yalnızca Cloudflare arkasında kullan, yoksa ziyaretçi kendi IP'sini uydurabilir. Sunucu değişirse giriş sınırını orada yeniden dene. Çerez anahtarları veritabanında durur. Demo adresi: uygulama Render, veritabanı Neon (ikisi de ücretsiz plan), ayarlar `render.yaml` içinde. Render'ın ücretsiz planında ayrı migration adımı olmadığı için orada `Migrate__OnStart=true` kullanılır. **Bu noktada CV'ye yazılabilir.**
7. **Sonrası:** sesle iş emri, plaka okuma ve ustalardan gelen istekler.

## Açık sorular

Bunlar 1. adımı engellemez. Yanında, cevap gelene kadar kullanılacak varsayım var.

- KDV ayrı gösterilecek mi? *Varsayım:* fiyatlar KDV dahil girilir, ayrı hesap yapılmaz.
- Stokta görünmeyen parça takılabilecek mi? *Varsayım:* hayır, önce stok girişi yapılır.
- İş bitmeden kapora (ön ödeme) alınacak mı? *Varsayım:* hayır, ödeme teslimde veya sonrasında alınır.
- Usta, müşteri ve araç bilgilerini düzeltebilecek mi? *Varsayım:* evet, şu an düzeltebiliyor.
- Uygulamanın adı ne olacak?

Bir dükkanla konuşma fırsatı çıkınca sorulacaklar:

1. Gelen işi nereye yazıyorsun?
2. En çok neyi unutuyor veya karıştırıyorsun?
3. Veresiyeyi nasıl takip ediyorsun?
4. Daha önce program denedin mi, neden bıraktın?

Ad, telefon ve plaka kişisel veridir. Gerçek bir dükkana kurmadan önce KVKK konusu ayrıca ele alınmalı.
