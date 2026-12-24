using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Api.Data;

public record AuditChange(string Field, object? Old, object? New);

/// <summary>
/// İşlem kaydını üretir. AppDbContext her SaveChanges'ta çağırır, bu yüzden endpoint'ler ayrıca bir şey yazmaz
/// ve kayıt, işlemin kendisiyle aynı transaction'dadır. ExecuteUpdate ve ham SQL buradan geçmez:
/// stok miktarı ve girişte güncellenen alış fiyatı, stok hareketinin kaydından okunur.
/// </summary>
public static class AuditLog
{
    /// <param name="Fields">Eski ve yeni değeri yazılan alanlar.</param>
    /// <param name="Skipped">Bilerek yazılmayanlar. Yeni alan iki listede de yoksa test düşer.</param>
    public record Rule(Func<ShopEntity, Guid> Subject, string[] Fields, string[] Skipped);

    private static readonly Dictionary<Type, Rule> Rules = new()
    {
        [typeof(Customer)] = new(e => e.Id, [nameof(Customer.FullName), nameof(Customer.Phone), nameof(Customer.Note)], []),
        [typeof(Vehicle)] = new(e => e.Id,
            [nameof(Vehicle.Plate), nameof(Vehicle.CustomerId), nameof(Vehicle.Brand), nameof(Vehicle.Model), nameof(Vehicle.Year),
                nameof(Vehicle.NextServiceOn), nameof(Vehicle.NextServiceKm), nameof(Vehicle.ServiceRemindedOn)], []),
        [typeof(Appointment)] = new(e => ((Appointment)e).VehicleId,
            [nameof(Appointment.Status), nameof(Appointment.ScheduledOn), nameof(Appointment.ScheduledTime), nameof(Appointment.Complaint), nameof(Appointment.CancelReason)],
            [nameof(Appointment.VehicleId), nameof(Appointment.WorkOrderId)]),
        [typeof(WorkOrder)] = new(e => e.Id,
            [nameof(WorkOrder.Status), nameof(WorkOrder.Complaint), nameof(WorkOrder.Diagnosis), nameof(WorkOrder.OdometerKm), nameof(WorkOrder.EstimatedDeliveryOn), nameof(WorkOrder.AssignedUserId)],
            [nameof(WorkOrder.Number), nameof(WorkOrder.CustomerId), nameof(WorkOrder.VehicleId), nameof(WorkOrder.DeliveredAt)]),
        [typeof(WorkOrderItem)] = new(e => ((WorkOrderItem)e).WorkOrderId,
            [nameof(WorkOrderItem.Type), nameof(WorkOrderItem.Description), nameof(WorkOrderItem.Quantity), nameof(WorkOrderItem.UnitPrice)],
            [nameof(WorkOrderItem.WorkOrderId), nameof(WorkOrderItem.PartId), nameof(WorkOrderItem.UnitCost), nameof(WorkOrderItem.RemovedAt)]),
        [typeof(Part)] = new(e => e.Id,
            [nameof(Part.Name), nameof(Part.Code), nameof(Part.Unit), nameof(Part.SalePrice), nameof(Part.PurchasePrice), nameof(Part.MinQuantity), nameof(Part.IsActive)],
            [nameof(Part.QuantityOnHand)]),
        [typeof(Supplier)] = new(e => e.Id,
            [nameof(Supplier.Name), nameof(Supplier.ContactName), nameof(Supplier.Phone), nameof(Supplier.Note), nameof(Supplier.IsActive)], []),
        [typeof(StockMovement)] = new(e => ((StockMovement)e).PartId,
            [nameof(StockMovement.Reason), nameof(StockMovement.QuantityChange), nameof(StockMovement.UnitCost), nameof(StockMovement.SupplierId), nameof(StockMovement.Note)],
            [nameof(StockMovement.PartId), nameof(StockMovement.WorkOrderItemId), nameof(StockMovement.CancelsMovementId), nameof(StockMovement.UserId), nameof(StockMovement.IdempotencyKey)]),
        [typeof(PurchaseOrder)] = new(e => e.Id,
            [nameof(PurchaseOrder.Status), nameof(PurchaseOrder.SupplierId), nameof(PurchaseOrder.Note)],
            [nameof(PurchaseOrder.Number), nameof(PurchaseOrder.UserId), nameof(PurchaseOrder.IdempotencyKey)]),
        [typeof(SupplierTransaction)] = new(e => ((SupplierTransaction)e).SupplierId,
            [nameof(SupplierTransaction.Type), nameof(SupplierTransaction.Amount), nameof(SupplierTransaction.PaymentMethod), nameof(SupplierTransaction.Note)],
            [nameof(SupplierTransaction.SupplierId), nameof(SupplierTransaction.StockMovementId), nameof(SupplierTransaction.UserId), nameof(SupplierTransaction.CancelsTransactionId), nameof(SupplierTransaction.IdempotencyKey)]),
        [typeof(AccountTransaction)] = new(e => ((AccountTransaction)e).CustomerId,
            [nameof(AccountTransaction.Type), nameof(AccountTransaction.Amount), nameof(AccountTransaction.PaymentMethod), nameof(AccountTransaction.Note)],
            [nameof(AccountTransaction.CustomerId), nameof(AccountTransaction.WorkOrderId), nameof(AccountTransaction.UserId), nameof(AccountTransaction.CancelsTransactionId), nameof(AccountTransaction.IdempotencyKey)]),
        [typeof(User)] = new(e => e.Id,
            [nameof(User.FullName), nameof(User.Username), nameof(User.Role), nameof(User.IsActive)],
            [nameof(User.PasswordHash)]), // değeri asla yazılmaz, yalnızca değiştiği yazılır
    };

    /// <summary>Kendisi zaten kayıt olan tablolar. Sipariş satırları da değişmez, siparişin içinde görünür.</summary>
    private static readonly Type[] Unlogged = [typeof(AuditEntry), typeof(WorkOrderStatusChange), typeof(PurchaseOrderItem)];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>Tablo bilerek dışarıda bırakıldıysa null. Unutulmuş tabloda hata verir.</summary>
    public static Rule? RuleFor(Type type) =>
        Unlogged.Contains(type) ? null
        : Rules.GetValueOrDefault(type) ?? throw new InvalidOperationException($"{type.Name} için AuditLog kuralı yazılmamış.");

    public static List<AuditEntry> Collect(ChangeTracker tracker, Guid shopId, Guid userId)
    {
        var entries = new List<AuditEntry>();
        foreach (var entry in tracker.Entries<ShopEntity>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            if (RuleFor(entry.Metadata.ClrType) is not { } rule || IsRepeated(entry.Entity)) continue;

            var action = entry.State == EntityState.Added ? AuditAction.Created
                : entry.Entity is WorkOrderItem { RemovedAt: not null } ? AuditAction.Removed
                : AuditAction.Updated;
            var changes = Changes(entry, action, rule);
            if (changes.Count == 0) continue; // "Kaydet"e basıldı ama bir şey değişmedi

            entries.Add(new AuditEntry
            {
                ShopId = shopId,
                UserId = userId,
                Action = action,
                Entity = JsonNamingPolicy.SnakeCaseLower.ConvertName(entry.Metadata.ClrType.Name),
                EntityId = entry.Entity.Id,
                SubjectId = rule.Subject(entry.Entity),
                Changes = JsonSerializer.SerializeToElement(changes, Json),
            });
        }
        return entries;
    }

    /// <summary>
    /// Başka bir satırın sonucu olan kayıtlar: teslimin borcu, iş emri parçasının stok hareketi,
    /// stok girişinin tedarikçiye yazdığı borç ve alım iptaliyle geri alınanlar.
    /// </summary>
    private static bool IsRepeated(ShopEntity entity) => entity
        is AccountTransaction { Type: AccountTransactionType.Charge }
        or StockMovement { WorkOrderItemId: not null }
        or SupplierTransaction { Type: SupplierTransactionType.Purchase }
        or SupplierTransaction { Type: SupplierTransactionType.Cancellation, StockMovementId: not null };

    private static List<AuditChange> Changes(EntityEntry entry, AuditAction action, Rule rule)
    {
        var changes = new List<AuditChange>();
        foreach (var name in rule.Fields)
        {
            var property = entry.Property(name);
            var field = JsonNamingPolicy.CamelCase.ConvertName(name);
            if (action == AuditAction.Updated)
            {
                if (property.IsModified) changes.Add(new(field, property.OriginalValue, property.CurrentValue));
            }
            else if (property.CurrentValue is { } value)
            {
                // Kaldırılan satırın ne olduğu da görünsün diye değerleri "eski" olarak yazılır.
                changes.Add(action == AuditAction.Created ? new(field, null, value) : new(field, value, null));
            }
        }
        if (action == AuditAction.Updated && entry.Entity is User && entry.Property(nameof(User.PasswordHash)).IsModified)
            changes.Add(new("password", null, null));
        return changes;
    }
}
