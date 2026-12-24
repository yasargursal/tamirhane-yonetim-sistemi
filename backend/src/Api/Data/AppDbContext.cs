using System.Linq.Expressions;
using System.Text.Json;
using Api.Auth;
using Api.Data.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, CurrentUser currentUser) : DbContext(options), IDataProtectionKeyContext
{
    // Giriş yapılmamışsa null olur ve filtreler hiçbir kayıt döndürmez.
    private Guid? CurrentShopId => currentUser.ShopId;

    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderItem> WorkOrderItems => Set<WorkOrderItem>();
    public DbSet<WorkOrderStatusChange> WorkOrderStatusChanges => Set<WorkOrderStatusChange>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierTransaction> SupplierTransactions => Set<SupplierTransaction>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<AccountTransaction> AccountTransactions => Set<AccountTransaction>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    /// <summary>Oturum çerezini şifreleyen anahtarlar. Uygulamanın kendisine aittir, dükkanı yoktur.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Para için varsayılan. Miktar alanları aşağıda ayrıca numeric(12,3) yapılır.
        builder.Properties<decimal>().HavePrecision(12, 2);

        builder.Properties<UserRole>().HaveConversion<SnakeCaseEnumConverter<UserRole>>();
        builder.Properties<AppointmentStatus>().HaveConversion<SnakeCaseEnumConverter<AppointmentStatus>>();
        builder.Properties<WorkOrderStatus>().HaveConversion<SnakeCaseEnumConverter<WorkOrderStatus>>();
        builder.Properties<WorkOrderItemType>().HaveConversion<SnakeCaseEnumConverter<WorkOrderItemType>>();
        builder.Properties<StockMovementReason>().HaveConversion<SnakeCaseEnumConverter<StockMovementReason>>();
        builder.Properties<AccountTransactionType>().HaveConversion<SnakeCaseEnumConverter<AccountTransactionType>>();
        builder.Properties<SupplierTransactionType>().HaveConversion<SnakeCaseEnumConverter<SupplierTransactionType>>();
        builder.Properties<PurchaseOrderStatus>().HaveConversion<SnakeCaseEnumConverter<PurchaseOrderStatus>>();
        builder.Properties<AuditAction>().HaveConversion<SnakeCaseEnumConverter<AuditAction>>();
        builder.Properties<PaymentMethod>().HaveConversion<SnakeCaseEnumConverter<PaymentMethod>>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Shop>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            e.HasQueryFilter(x => x.Id == CurrentShopId);
            e.Property(x => x.NextPurchaseOrderNo).HasDefaultValue(1); // tablo doluyken eklendi, eski dükkanlar da 1'den başlar
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_shops_next_work_order_no", "next_work_order_no > 0");
                t.HasCheckConstraint("ck_shops_next_purchase_order_no", "next_purchase_order_no > 0");
            });
        });

        model.Entity<User>(e =>
        {
            ConfigureShopEntity(e);
            // Giriş ekranında dükkan sorulmadığı için kullanıcı adı tüm sistemde tektir.
            e.HasIndex(x => x.Username).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_users_role", EnumCheck<UserRole>("role"));
                t.HasCheckConstraint("ck_users_username", $"username ~ '{User.UsernamePattern}'");
            });
        });

        model.Entity<Customer>(e => ConfigureShopEntity(e));

        model.Entity<Vehicle>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<Vehicle, Customer>(e, x => new { x.ShopId, x.CustomerId });
            e.HasIndex(x => new { x.ShopId, x.Plate }).IsUnique();
            e.HasIndex(x => new { x.ShopId, x.NextServiceOn });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_vehicles_plate", $"plate ~ '{Vehicle.PlatePattern}'");
                t.HasCheckConstraint("ck_vehicles_next_service_km", "next_service_km > 0");
                // Kilometre ve "haber verildi" bilgisi, tarihi olan bir bakım planına aittir.
                t.HasCheckConstraint("ck_vehicles_next_service_on",
                    "next_service_on is not null or (next_service_km is null and service_reminded_on is null)");
            });
        });

        model.Entity<Appointment>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<Appointment, Vehicle>(e, x => new { x.ShopId, x.VehicleId });
            BelongsTo<Appointment, WorkOrder>(e, x => new { x.ShopId, x.WorkOrderId });
            e.HasIndex(x => new { x.ShopId, x.ScheduledOn });
            // Kısmi unique indeks: bir aracın aynı güne tek randevusu olur, iptal edilenler sayılmaz.
            e.HasIndex(x => new { x.ShopId, x.VehicleId, x.ScheduledOn }).IsUnique().HasFilter("status <> 'cancelled'");
            e.HasIndex(x => new { x.ShopId, x.WorkOrderId }).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_appointments_status", EnumCheck<AppointmentStatus>("status"));
                t.HasCheckConstraint("ck_appointments_work_order", "(status = 'arrived') = (work_order_id is not null)");
            });
        });

        model.Entity<WorkOrder>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<WorkOrder, Customer>(e, x => new { x.ShopId, x.CustomerId });
            BelongsTo<WorkOrder, Vehicle>(e, x => new { x.ShopId, x.VehicleId });
            BelongsTo<WorkOrder, User>(e, x => new { x.ShopId, x.AssignedUserId });
            e.HasIndex(x => new { x.ShopId, x.Number }).IsUnique();
            e.HasIndex(x => new { x.ShopId, x.Status });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_work_orders_status", EnumCheck<WorkOrderStatus>("status"));
                t.HasCheckConstraint("ck_work_orders_odometer_km", "odometer_km >= 0");
            });
        });

        model.Entity<Part>(e =>
        {
            ConfigureShopEntity(e);
            e.Property(x => x.QuantityOnHand).HasPrecision(12, 3);
            e.Property(x => x.MinQuantity).HasPrecision(12, 3);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_parts_quantity_on_hand", "quantity_on_hand >= 0");
                t.HasCheckConstraint("ck_parts_min_quantity", "min_quantity >= 0");
                t.HasCheckConstraint("ck_parts_sale_price", "sale_price >= 0");
                t.HasCheckConstraint("ck_parts_purchase_price", "purchase_price >= 0");
            });
        });

        model.Entity<WorkOrderItem>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<WorkOrderItem, WorkOrder>(e, x => new { x.ShopId, x.WorkOrderId });
            BelongsTo<WorkOrderItem, Part>(e, x => new { x.ShopId, x.PartId });
            e.Property(x => x.Quantity).HasPrecision(12, 3);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_work_order_items_quantity", "quantity > 0");
                t.HasCheckConstraint("ck_work_order_items_unit_price", "unit_price >= 0");
                t.HasCheckConstraint("ck_work_order_items_unit_cost", "unit_cost >= 0");
                // Türü de sınırlar: 'part' ve 'labor' dışındaki değerler iki koşula da uymaz.
                t.HasCheckConstraint("ck_work_order_items_type_part_id",
                    "(type = 'part' and part_id is not null) or (type = 'labor' and part_id is null)");
            });
        });

        model.Entity<WorkOrderStatusChange>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<WorkOrderStatusChange, WorkOrder>(e, x => new { x.ShopId, x.WorkOrderId });
            BelongsTo<WorkOrderStatusChange, User>(e, x => new { x.ShopId, x.UserId });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_work_order_status_changes_old_status", EnumCheck<WorkOrderStatus>("old_status"));
                t.HasCheckConstraint("ck_work_order_status_changes_new_status", EnumCheck<WorkOrderStatus>("new_status"));
            });
        });

        model.Entity<Supplier>(e =>
        {
            ConfigureShopEntity(e);
            // Aynı firma iki kez kaydedilirse alım geçmişi ikiye bölünürdü.
            e.HasIndex(x => new { x.ShopId, x.Name }).IsUnique();
        });

        model.Entity<StockMovement>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<StockMovement, Supplier>(e, x => new { x.ShopId, x.SupplierId });
            BelongsTo<StockMovement, StockMovement>(e, x => new { x.ShopId, x.CancelsMovementId });
            // Bir alım en fazla bir kez iptal edilebilir.
            e.HasIndex(x => new { x.ShopId, x.CancelsMovementId }).IsUnique();
            BelongsTo<StockMovement, Part>(e, x => new { x.ShopId, x.PartId });
            BelongsTo<StockMovement, WorkOrderItem>(e, x => new { x.ShopId, x.WorkOrderItemId });
            BelongsTo<StockMovement, User>(e, x => new { x.ShopId, x.UserId });
            e.Property(x => x.QuantityChange).HasPrecision(12, 3);
            e.HasIndex(x => new { x.ShopId, x.IdempotencyKey }).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_stock_movements_quantity_change", "quantity_change <> 0");
                t.HasCheckConstraint("ck_stock_movements_unit_cost", "unit_cost >= 0");
                t.HasCheckConstraint("ck_stock_movements_supplier", "supplier_id is null or reason = 'purchase'");
                t.HasCheckConstraint("ck_stock_movements_cancels", "(reason = 'purchase_cancellation') = (cancels_movement_id is not null)");
                t.HasCheckConstraint("ck_stock_movements_reason", EnumCheck<StockMovementReason>("reason"));
            });
        });

        model.Entity<PurchaseOrder>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<PurchaseOrder, Supplier>(e, x => new { x.ShopId, x.SupplierId });
            BelongsTo<PurchaseOrder, User>(e, x => new { x.ShopId, x.UserId });
            e.HasIndex(x => new { x.ShopId, x.Number }).IsUnique();
            e.HasIndex(x => new { x.ShopId, x.Status });
            e.HasIndex(x => new { x.ShopId, x.IdempotencyKey }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("ck_purchase_orders_status", EnumCheck<PurchaseOrderStatus>("status")));
        });

        model.Entity<PurchaseOrderItem>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<PurchaseOrderItem, PurchaseOrder>(e, x => new { x.ShopId, x.PurchaseOrderId });
            BelongsTo<PurchaseOrderItem, Part>(e, x => new { x.ShopId, x.PartId });
            BelongsTo<PurchaseOrderItem, StockMovement>(e, x => new { x.ShopId, x.StockMovementId });
            e.HasIndex(x => new { x.ShopId, x.PurchaseOrderId, x.PartId }).IsUnique();
            e.HasIndex(x => new { x.ShopId, x.StockMovementId }).IsUnique();
            e.Property(x => x.Quantity).HasPrecision(12, 3);
            e.ToTable(t => t.HasCheckConstraint("ck_purchase_order_items_quantity", "quantity > 0"));
        });

        model.Entity<SupplierTransaction>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<SupplierTransaction, Supplier>(e, x => new { x.ShopId, x.SupplierId });
            BelongsTo<SupplierTransaction, StockMovement>(e, x => new { x.ShopId, x.StockMovementId });
            BelongsTo<SupplierTransaction, User>(e, x => new { x.ShopId, x.UserId });
            BelongsTo<SupplierTransaction, SupplierTransaction>(e, x => new { x.ShopId, x.CancelsTransactionId });
            e.HasIndex(x => new { x.ShopId, x.CancelsTransactionId }).IsUnique();
            // Bir stok girişi en fazla bir kez borç yazabilir.
            e.HasIndex(x => x.StockMovementId).IsUnique().HasFilter("type = 'purchase'");
            e.HasIndex(x => new { x.ShopId, x.IdempotencyKey }).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_supplier_transactions_type_amount",
                    "(type = 'purchase' and amount > 0 and stock_movement_id is not null) or (type = 'payment' and amount < 0) or (type in ('correction', 'cancellation') and amount <> 0)");
                t.HasCheckConstraint("ck_supplier_transactions_cancels", "(type = 'cancellation') = (cancels_transaction_id is not null)");
                t.HasCheckConstraint("ck_supplier_transactions_payment_method", EnumCheck<PaymentMethod>("payment_method"));
            });
        });

        model.Entity<AccountTransaction>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<AccountTransaction, Customer>(e, x => new { x.ShopId, x.CustomerId });
            BelongsTo<AccountTransaction, WorkOrder>(e, x => new { x.ShopId, x.WorkOrderId });
            BelongsTo<AccountTransaction, User>(e, x => new { x.ShopId, x.UserId });
            BelongsTo<AccountTransaction, AccountTransaction>(e, x => new { x.ShopId, x.CancelsTransactionId });
            // Bir ödeme en fazla bir kez iptal edilebilir.
            e.HasIndex(x => new { x.ShopId, x.CancelsTransactionId }).IsUnique();
            // Kısmi unique indeks: bir iş emri en fazla bir kez borç yazabilir, ödemeler sınırsızdır.
            e.HasIndex(x => x.WorkOrderId).IsUnique().HasFilter("type = 'charge'");
            // Teslimde yazılan kayıtlarda anahtar boştur, PostgreSQL boş değerleri birbirinin aynısı saymaz.
            e.HasIndex(x => new { x.ShopId, x.IdempotencyKey }).IsUnique();
            e.ToTable(t =>
            {
                // İşareti ve türü birlikte denetler.
                t.HasCheckConstraint("ck_account_transactions_type_amount",
                    "(type = 'charge' and amount > 0) or (type = 'payment' and amount < 0) or (type = 'correction' and amount <> 0) or (type = 'cancellation' and amount > 0)");
                t.HasCheckConstraint("ck_account_transactions_cancels", "(type = 'cancellation') = (cancels_transaction_id is not null)");
                t.HasCheckConstraint("ck_account_transactions_payment_method", EnumCheck<PaymentMethod>("payment_method"));
            });
        });

        model.Entity<AuditEntry>(e =>
        {
            ConfigureShopEntity(e);
            BelongsTo<AuditEntry, User>(e, x => new { x.ShopId, x.UserId });
            e.ToTable(t => t.HasCheckConstraint("ck_audit_entries_action", EnumCheck<AuditAction>("action")));
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureOwnShop();
        AddAuditEntries();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureOwnShop();
        AddAuditEntries();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Query filter yalnızca okumayı korur. Bu kontrol, hatalı bir kodun başka dükkana yazmasını engeller.
    /// Oturum yoksa (başlangıç verisi gibi) kontrol yapılmaz.
    /// </summary>
    private void EnsureOwnShop()
    {
        if (CurrentShopId is not { } shopId) return;

        var foreign = ChangeTracker.Entries<ShopEntity>().FirstOrDefault(e =>
            e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && e.Entity.ShopId != shopId);
        if (foreign is not null)
            throw new InvalidOperationException($"{foreign.Metadata.ClrType.Name} kaydı oturumdaki dükkana ait değil.");
    }

    /// <summary>Oturum yoksa (başlangıç verisi gibi) işlemi yapan biri de yoktur, kayıt tutulmaz.</summary>
    private void AddAuditEntries()
    {
        if (ChangeTracker.Entries<AuditEntry>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("İşlem kaydı değiştirilemez ve silinemez.");
        if (currentUser is { ShopId: { } shopId, Id: { } userId })
            AddRange(AuditLog.Collect(ChangeTracker, shopId, userId));
    }

    private void ConfigureShopEntity<T>(EntityTypeBuilder<T> e) where T : ShopEntity
    {
        e.Property(x => x.Id).ValueGeneratedNever();
        e.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        // Dükkan ayrımı: bu tablolara giden her EF sorgusuna "shop_id = oturumdaki dükkan" eklenir. Ham SQL'e eklenmez.
        e.HasQueryFilter(x => x.ShopId == CurrentShopId);
        // unique (shop_id, id): başka tabloların bileşik foreign key ile bağlanabilmesi için.
        e.HasAlternateKey(x => new { x.ShopId, x.Id });
        e.HasOne<Shop>().WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>
    /// (shop_id, xxx_id) → (shop_id, id) ilişkisi. Bir dükkanın kaydı başka dükkanınkine bağlanamaz.
    /// </summary>
    private static void BelongsTo<T, TParent>(EntityTypeBuilder<T> e, Expression<Func<T, object?>> foreignKey)
        where T : ShopEntity where TParent : ShopEntity =>
        e.HasOne<TParent>().WithMany()
            .HasForeignKey(foreignKey)
            .HasPrincipalKey(p => new { p.ShopId, p.Id })
            .OnDelete(DeleteBehavior.Restrict);

    private static string EnumCheck<TEnum>(string column) where TEnum : struct, Enum =>
        $"{column} in ({string.Join(", ", Enum.GetValues<TEnum>().Select(v => $"'{SnakeCaseEnumConverter<TEnum>.ToDb(v)}'"))})";
}

/// <summary>Enum'ları okunur metin olarak saklar: InProgress → in_progress.</summary>
public class SnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(v => ToDb(v), s => FromDb(s))
    where TEnum : struct, Enum
{
    public static string ToDb(TEnum value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
    private static TEnum FromDb(string value) => Enum.Parse<TEnum>(value.Replace("_", ""), ignoreCase: true);
}
