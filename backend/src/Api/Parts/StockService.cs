using Api.Auth;
using Api.Data;
using Api.Data.Entities;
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

    /// <summary>Kaldırılan parça satırını stoğa geri koyar.</summary>
    public async Task ReturnAsync(WorkOrderItem item)
    {
        if (await TryChangeAsync(item.PartId!.Value, item.Quantity, StockMovementReason.Return, item.Id) is null)
            throw new InvalidOperationException("İade edilecek parça bulunamadı.");
    }
}
