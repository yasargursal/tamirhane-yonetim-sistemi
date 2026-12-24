using Api.Common;
using Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

/// <summary>Geliştirme ortamı ve demo sürümü için uydurma veri. Tüm kişi, telefon ve plakalar hayalidir.</summary>
public static class DevSeeder
{
    /// <summary>Demo sürümü yalnızca bu dükkanların verisini silebilir.</summary>
    public static readonly string[] ShopNames = ["Örnek Oto Tamir", "Deneme Oto Servis"];

    public static async Task SeedAsync(AppDbContext db, string demoPassword)
    {
        // Oturum olmadığı için filtre kapatılmazsa hep boş görünür ve veri her açılışta yeniden eklenirdi.
        if (await db.Shops.IgnoreQueryFilters().AnyAsync()) return;

        SeedMainShop(db, demoPassword);
        SeedSecondShop(db, demoPassword);

        // Tek SaveChanges tek transaction'dır: ya hepsi yazılır ya hiçbiri.
        await db.SaveChangesAsync();
    }

    private static void SeedMainShop(AppDbContext db, string password)
    {
        var shop = new Shop { Name = ShopNames[0], Phone = "0500 000 00 00", NextWorkOrderNo = 3 };
        db.Add(shop);

        var owner = NewUser(shop, "Demo Patron", "patron", UserRole.Owner, password);
        var cashier = NewUser(shop, "Demo Kasiyer", "kasiyer", UserRole.Cashier, password);
        var mechanic = NewUser(shop, "Demo Usta", "usta", UserRole.Mechanic, password);
        db.AddRange(owner, cashier, mechanic);

        var ali = new Customer { ShopId = shop.Id, FullName = "Ali Örnek", Phone = "0500 000 00 01" };
        var ayse = new Customer { ShopId = shop.Id, FullName = "Ayşe Deneme", Phone = "0500 000 00 02" };
        var can = new Customer { ShopId = shop.Id, FullName = "Can Uydurma", Phone = "0500 000 00 04" };
        db.AddRange(ali, ayse, can);

        var alisCar = new Vehicle { ShopId = shop.Id, CustomerId = ali.Id, Plate = "34ABC123", Brand = "Renault", Model = "Clio", Year = 2016 };
        var aysesCar = new Vehicle { ShopId = shop.Id, CustomerId = ayse.Id, Plate = "06XYZ456", Brand = "Fiat", Model = "Egea", Year = 2020 };
        var cansCar = new Vehicle { ShopId = shop.Id, CustomerId = can.Id, Plate = "35DEF789", Brand = "Volkswagen", Model = "Golf", Year = 2018 };
        var today = TurkeyTime.Today(TimeProvider.System);
        var cansOldCar = new Vehicle
        {
            ShopId = shop.Id, CustomerId = can.Id, Plate = "16JKL321", Brand = "Ford", Model = "Focus", Year = 2014,
            NextServiceOn = today.AddDays(10), NextServiceKm = 190_000,
        };
        db.AddRange(alisCar, aysesCar, cansCar, cansOldCar);

        db.AddRange(
            new Appointment { ShopId = shop.Id, VehicleId = cansCar.Id, ScheduledOn = today, ScheduledTime = new(14, 0), Complaint = "Klima soğutmuyor" },
            new Appointment { ShopId = shop.Id, VehicleId = alisCar.Id, ScheduledOn = today.AddDays(1), ScheduledTime = new(10, 30), Complaint = "Fren balatası değişecek" });

        // Eldeki miktar = alım - kullanım. Yağ: 20 - 4,5 = 15,5
        var oil = new Part { ShopId = shop.Id, Name = "Motor yağı 5W-30", Code = "YAG-530", Unit = "litre", QuantityOnHand = 15.5m, MinQuantity = 10, SalePrice = 400, PurchasePrice = 280 };
        var filter = new Part { ShopId = shop.Id, Name = "Yağ filtresi", Code = "FLT-001", Unit = "adet", QuantityOnHand = 4, MinQuantity = 2, SalePrice = 350, PurchasePrice = 220 };
        var brakePad = new Part { ShopId = shop.Id, Name = "Ön fren balatası", Code = "BLT-001", Unit = "takım", QuantityOnHand = 1, MinQuantity = 2, SalePrice = 1500, PurchasePrice = 1050 };
        db.AddRange(oil, filter, brakePad);
        var supplier = new Supplier { ShopId = shop.Id, Name = "Uydurma Yedek Parça", ContactName = "Deniz Örnek", Phone = "0500 000 00 05" };
        db.Add(supplier);
        var purchases = new[]
        {
            Purchase(oil, owner, 20, supplier),
            Purchase(filter, owner, 5, supplier),
            Purchase(brakePad, owner, 1, supplier),
        };
        db.AddRange(purchases);
        // Alımların toplamı 5600 + 1100 + 1050 = 7750 TL, 5000 TL'si ödendi, 2750 TL borç.
        db.AddRange(purchases.Select(p => new SupplierTransaction
        {
            ShopId = shop.Id, SupplierId = supplier.Id, UserId = owner.Id, Type = SupplierTransactionType.Purchase,
            StockMovementId = p.Id, Amount = p.QuantityChange * p.UnitCost!.Value,
        }));
        db.Add(new SupplierTransaction
        {
            ShopId = shop.Id, SupplierId = supplier.Id, UserId = owner.Id, Type = SupplierTransactionType.Payment,
            Amount = -5000, PaymentMethod = PaymentMethod.Transfer,
        });

        // Teslim edilmiş iş: 4,5 x 400 + 350 + 750 = 2900 TL, 2000 TL'si ödendi, 900 TL veresiye.
        var delivered = new WorkOrder
        {
            ShopId = shop.Id, Number = 1, CustomerId = ali.Id, VehicleId = alisCar.Id, AssignedUserId = mechanic.Id,
            Status = WorkOrderStatus.Delivered, Complaint = "Periyodik bakım", OdometerKm = 120_000,
            DeliveredAt = DateTimeOffset.UtcNow,
        };
        var oilItem = PartItem(delivered, oil, 4.5m);
        var filterItem = PartItem(delivered, filter, 1);
        db.AddRange(delivered, oilItem, filterItem, Labor(delivered, "Bakım işçiliği", 750));
        db.AddRange(Usage(oilItem, mechanic), Usage(filterItem, mechanic));
        db.AddRange(
            StatusChange(delivered, null, WorkOrderStatus.Waiting, cashier),
            StatusChange(delivered, WorkOrderStatus.Waiting, WorkOrderStatus.InProgress, mechanic),
            StatusChange(delivered, WorkOrderStatus.InProgress, WorkOrderStatus.Ready, mechanic),
            StatusChange(delivered, WorkOrderStatus.Ready, WorkOrderStatus.Delivered, cashier));
        db.AddRange(
            new AccountTransaction { ShopId = shop.Id, CustomerId = ali.Id, WorkOrderId = delivered.Id, UserId = cashier.Id, Type = AccountTransactionType.Charge, Amount = 2900 },
            new AccountTransaction { ShopId = shop.Id, CustomerId = ali.Id, WorkOrderId = delivered.Id, UserId = cashier.Id, Type = AccountTransactionType.Payment, Amount = -2000, PaymentMethod = PaymentMethod.Cash });

        var inProgress = new WorkOrder
        {
            ShopId = shop.Id, Number = 2, CustomerId = ayse.Id, VehicleId = aysesCar.Id, AssignedUserId = mechanic.Id,
            Status = WorkOrderStatus.InProgress, Complaint = "Frenden ses geliyor", OdometerKm = 64_500,
            EstimatedDeliveryOn = today.AddDays(1),
        };
        db.AddRange(inProgress, Labor(inProgress, "Fren kontrolü", 500));
        db.AddRange(
            StatusChange(inProgress, null, WorkOrderStatus.Waiting, cashier),
            StatusChange(inProgress, WorkOrderStatus.Waiting, WorkOrderStatus.InProgress, mechanic));
    }

    /// <summary>Dükkanların birbirinin verisini göremediğini denemek için ikinci dükkan.</summary>
    private static void SeedSecondShop(AppDbContext db, string password)
    {
        var shop = new Shop { Name = ShopNames[1] };
        var customer = new Customer { ShopId = shop.Id, FullName = "Mehmet Hayali", Phone = "0500 000 00 03" };
        db.AddRange(shop, customer,
            NewUser(shop, "Diğer Patron", "patron2", UserRole.Owner, password),
            // Aynı plaka bilerek iki dükkanda da var: araç iki yere de gitmiş olabilir.
            new Vehicle { ShopId = shop.Id, CustomerId = customer.Id, Plate = "34ABC123", Brand = "Renault", Model = "Clio" });
    }

    private static User NewUser(Shop shop, string fullName, string username, UserRole role, string password)
    {
        var user = new User { ShopId = shop.Id, FullName = fullName, Username = username, Role = role };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }

    private static StockMovement Purchase(Part part, User user, decimal quantity, Supplier supplier) => new()
    {
        ShopId = part.ShopId, PartId = part.Id, UserId = user.Id,
        QuantityChange = quantity, Reason = StockMovementReason.Purchase, UnitCost = part.PurchasePrice,
        SupplierId = supplier.Id,
    };

    private static WorkOrderItem PartItem(WorkOrder order, Part part, decimal quantity) => new()
    {
        ShopId = order.ShopId, WorkOrderId = order.Id, Type = WorkOrderItemType.Part, PartId = part.Id,
        Description = part.Name, Quantity = quantity, UnitPrice = part.SalePrice, UnitCost = part.PurchasePrice,
    };

    private static WorkOrderItem Labor(WorkOrder order, string description, decimal price) => new()
    {
        ShopId = order.ShopId, WorkOrderId = order.Id, Type = WorkOrderItemType.Labor,
        Description = description, Quantity = 1, UnitPrice = price,
    };

    private static WorkOrderStatusChange StatusChange(WorkOrder order, WorkOrderStatus? from, WorkOrderStatus to, User user) => new()
    {
        ShopId = order.ShopId, WorkOrderId = order.Id, OldStatus = from, NewStatus = to, UserId = user.Id,
    };

    private static StockMovement Usage(WorkOrderItem item, User user) => new()
    {
        ShopId = item.ShopId, PartId = item.PartId!.Value, WorkOrderItemId = item.Id, UserId = user.Id,
        QuantityChange = -item.Quantity, Reason = StockMovementReason.WorkOrder,
    };
}
