using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Suppliers;
using Microsoft.EntityFrameworkCore;

namespace Api.Parts;

/// <summary>Stok miktarını değiştiren tek yer. Miktar ve hareket kaydı hep birlikte yazılır.</summary>
public class StockService(AppDbContext db, CurrentUser currentUser)
{
    /// <summary>Stok yetersizse null, yoksa hareketi döner. Çağıran transaction açmalı, sonra SaveChanges ve Commit yapmalıdır.</summary>
    public async Task<StockMovement?> TryChangeAsync(
        Guid partId, decimal change, StockMovementReason reason, Guid? workOrderItemId = null, string? note = null,
        Guid? idempotencyKey = null, decimal? unitCost = null, Guid? supplierId = null, Guid? cancelsMovementId = null)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Stok yalnızca transaction içinde değiştirilebilir.");

        // Kontrol ve değişiklik tek UPDATE sorgusunda. Son parçayı aynı anda isteyen iki kişiden ikincisi,
        // birincinin bitmesini bekler ve güncel miktarı görür. Dükkan koşulunu query filter ekler.
        var affected = await db.Parts
            .Where(p => p.Id == partId && p.QuantityOnHand + change >= 0)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.QuantityOnHand, p => p.QuantityOnHand + change));
        if (affected == 0) return null;

        var movement = new StockMovement
        {
            ShopId = currentUser.ShopId!.Value,
            UserId = currentUser.Id!.Value,
            PartId = partId,
            QuantityChange = change,
            Reason = reason,
            UnitCost = unitCost,
            SupplierId = supplierId,
            CancelsMovementId = cancelsMovementId,
            WorkOrderItemId = workOrderItemId,
            Note = note?.Trim(),
            IdempotencyKey = idempotencyKey,
        };
        db.Add(movement);
        return movement;
    }

    public const decimal MaxPurchaseTotal = 9_999_999;
    public static IResult PurchaseTooLarge() =>
        Problems.BadRequest("Alımın toplam tutarı çok büyük. Miktarı ve fiyatı kontrol et.");

    /// <summary>
    /// Satın alınan parçayı stoğa ekler. Fiyat yazıldıysa parçanın alış fiyatını günceller, tedarikçi de seçildiyse
    /// borcunu veya peşin ödemesini yazar. Tek stok girişi ve sipariş teslimi aynı yoldan geçer.
    /// </summary>
    public async Task<StockMovement> PurchaseAsync(
        Guid partId, decimal quantity, decimal? unitCost, Guid? supplierId, PaymentMethod? paidWith, string? note, Guid? idempotencyKey = null)
    {
        var movement = await TryChangeAsync(partId, quantity, StockMovementReason.Purchase, note: note,
            idempotencyKey: idempotencyKey, unitCost: unitCost, supplierId: supplierId)
            ?? throw new InvalidOperationException("Stoğa eklenecek parça bulunamadı.");
        if (unitCost is null) return movement;

        await db.Parts.Where(p => p.Id == partId).ExecuteUpdateAsync(set => set.SetProperty(p => p.PurchasePrice, unitCost));
        if (supplierId is not null)
            SupplierAccountEndpoints.AddPurchase(
                supplierId.Value, movement.Id, WorkOrderItem.CalculateTotal(quantity, unitCost.Value), paidWith, db, currentUser);
        return movement;
    }

    /// <summary>Kaldırılan parça satırını stoğa geri koyar.</summary>
    public async Task ReturnAsync(WorkOrderItem item)
    {
        if (await TryChangeAsync(item.PartId!.Value, item.Quantity, StockMovementReason.Return, item.Id) is null)
            throw new InvalidOperationException("İade edilecek parça bulunamadı.");
    }
}
