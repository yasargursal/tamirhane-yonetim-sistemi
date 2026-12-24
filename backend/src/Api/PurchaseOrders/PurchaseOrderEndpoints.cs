using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Parts;
using Api.Suppliers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.PurchaseOrders;

public record PurchaseOrderItemRequest([Required] Guid? PartId, [Range(0.001, 99_999), DecimalPlaces(3)] decimal Quantity);

public record CreatePurchaseOrderRequest(
    [Required] Guid? SupplierId,
    [Required, MinLength(1), MaxLength(100)] List<PurchaseOrderItemRequest> Items,
    [MaxLength(500)] string? Note);

/// <param name="Quantity">Gelen miktar. Parça gelmediyse sıfır.</param>
public record ReceivedItemRequest(
    [Required] Guid? ItemId,
    [Range(0, 99_999), DecimalPlaces(3)] decimal Quantity,
    [Range(0, 9_999_999), DecimalPlaces(2)] decimal? UnitCost);

/// <param name="PaidWith">Peşin ödendiyse yöntemi. Boşsa tutar tedarikçiye borç yazılır.</param>
public record ReceivePurchaseOrderRequest([Required, MaxLength(100)] List<ReceivedItemRequest> Items, PaymentMethod? PaidWith);

/// <param name="OnOrder">Açık siparişlerde beklenen miktar.</param>
/// <param name="SupplierId">Parçanın en son alındığı tedarikçi.</param>
public record PurchaseNeedResponse(
    Guid PartId, string PartName, string? Code, string Unit, decimal QuantityOnHand, decimal MinQuantity, decimal OnOrder,
    Guid? SupplierId, string? SupplierName)
{
    /// <summary>En az miktara tamamlayacak kadar, tam sayıya yukarı yuvarlanır. Kullanıcı değiştirebilir.</summary>
    public decimal SuggestedQuantity => Math.Ceiling(MinQuantity - QuantityOnHand - OnOrder);
}

public record PurchaseOrderSummary(
    Guid Id, int Number, PurchaseOrderStatus Status, string SupplierName, int ItemCount, DateTimeOffset CreatedAt);

/// <param name="ReceivedQuantity">Sipariş açıkken veya parça gelmediyse boştur.</param>
/// <param name="IsCancelled">Gelen parçanın alımı sonradan iptal edildi.</param>
public record PurchaseOrderItemResponse(
    Guid Id, Guid PartId, string PartName, string? Code, string Unit, decimal Quantity, decimal? ReceivedQuantity, bool IsCancelled);

public record PurchaseOrderResponse(
    Guid Id, int Number, PurchaseOrderStatus Status, SupplierResponse Supplier, string? Note, string UserName,
    DateTimeOffset CreatedAt, List<PurchaseOrderItemResponse> Items);

/// <summary>Yanıtlarda alış fiyatı yoktur, çünkü siparişi kasiyer de görür.</summary>
public static class PurchaseOrderEndpoints
{
    private const int MaxResults = 100;

    public static void MapPurchaseOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/purchase-needs", ListNeedsAsync).WithTags("Satın alma").RequireAuthorization(AuthSetup.CashierOrOwner);
        var group = app.MapGroup("/api/purchase-orders").WithTags("Satın alma").RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPost("/{id:guid}/receipt", ReceiveAsync);
        group.MapPost("/{id:guid}/cancellation", CancelAsync);
    }

    /// <summary>
    /// Azalan ve açık siparişi de yetmeyen parçalar. Kayıt tutulmaz, stoktan her seferinde hesaplanır:
    /// parça gelince veya sipariş verilince listeden kendiliğinden çıkar.
    /// </summary>
    private static async Task<List<PurchaseNeedResponse>> ListNeedsAsync(AppDbContext db) =>
        await db.Parts
            .Where(p => p.IsActive && p.QuantityOnHand < p.MinQuantity)
            .Select(p => new
            {
                Part = p,
                OnOrder = (from i in db.PurchaseOrderItems
                           join o in db.PurchaseOrders on i.PurchaseOrderId equals o.Id
                           where i.PartId == p.Id && o.Status == PurchaseOrderStatus.Open
                           select i.Quantity).Sum(),
                Supplier = (from m in db.StockMovements
                            join s in db.Suppliers on m.SupplierId equals s.Id
                            where m.PartId == p.Id && s.IsActive && !db.StockMovements.Any(c => c.CancelsMovementId == m.Id)
                            orderby m.Id descending
                            select s).FirstOrDefault(),
            })
            .Where(x => x.Part.QuantityOnHand + x.OnOrder < x.Part.MinQuantity)
            .OrderBy(x => x.Part.Name).ThenBy(x => x.Part.Id)
            .Take(MaxResults)
            .Select(x => new PurchaseNeedResponse(
                x.Part.Id, x.Part.Name, x.Part.Code, x.Part.Unit, x.Part.QuantityOnHand, x.Part.MinQuantity, x.OnOrder,
                x.Supplier == null ? null : x.Supplier.Id, x.Supplier == null ? null : x.Supplier.Name))
            .ToListAsync();

    /// <summary>En yeni başta. Sonraki sayfa için son satırın numarası before olarak gönderilir.</summary>
    private static Task<List<PurchaseOrderSummary>> ListAsync(bool? open, int? before, int? limit, AppDbContext db)
    {
        var orders = db.PurchaseOrders.AsQueryable();
        if (open == true) orders = orders.Where(o => o.Status == PurchaseOrderStatus.Open);
        if (before is not null) orders = orders.Where(o => o.Number < before);
        return orders
            .OrderByDescending(o => o.Number)
            .Take(Math.Clamp(limit ?? MaxResults, 1, MaxResults))
            .Select(o => new PurchaseOrderSummary(
                o.Id, o.Number, o.Status, db.Suppliers.Single(s => s.Id == o.SupplierId).Name,
                db.PurchaseOrderItems.Count(i => i.PurchaseOrderId == o.Id), o.CreatedAt))
            .ToListAsync();
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db) =>
        await ReadAsync(id, db) is { } order ? Results.Ok(order) : OrderNotFound();

    private static async Task<IResult> CreateAsync(
        CreatePurchaseOrderRequest request, [FromHeader(Name = Idempotency.Header)] Guid? key, AppDbContext db, CurrentUser currentUser)
    {
        if (key is null) return Idempotency.KeyMissing();
        var partIds = request.Items.Select(i => i.PartId!.Value).ToList();
        if (partIds.Distinct().Count() != partIds.Count) return Problems.BadRequest("Aynı parça siparişe iki kez yazılamaz.");

        var shopId = currentUser.ShopId!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Kilit sırası stok girişiyle aynıdır: önce parçalar, sonra tedarikçi. Ters sırada iki işlem birbirini beklerdi.
        await db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM parts WHERE shop_id = {shopId} AND id = ANY({partIds}) ORDER BY id FOR KEY SHARE");
        // Tedarikçi kilitlenir: aynı anda gelen kopya, birincinin yazdığı siparişi görür. Kaldırılması da beklenir.
        var supplier = await SupplierAccountEndpoints.LockAsync(request.SupplierId!.Value, shopId, db);
        if (supplier is null) return Problems.BadRequest("Tedarikçi bulunamadı.");

        var earlier = await db.PurchaseOrders.AsNoTracking().SingleOrDefaultAsync(o => o.IdempotencyKey == key);
        if (earlier is not null)
        {
            var items = await db.PurchaseOrderItems.Where(i => i.PurchaseOrderId == earlier.Id)
                .Select(i => new { i.PartId, i.Quantity }).ToListAsync();
            var same = earlier.SupplierId == supplier.Id
                && items.Select(i => (i.PartId, i.Quantity)).ToHashSet().SetEquals(request.Items.Select(i => (i.PartId!.Value, i.Quantity)));
            return same ? Results.Ok(await ReadAsync(earlier.Id, db)) : Idempotency.KeyReused();
        }

        if (!supplier.IsActive) return Problems.BadRequest("Tedarikçi bulunamadı.");
        if (await db.Parts.CountAsync(p => partIds.Contains(p.Id) && p.IsActive) != partIds.Count)
            return Problems.BadRequest("Siparişteki parçalardan biri bulunamadı veya kaldırılmış.");

        // İş emri numarası gibi: artırma ve okuma tek sorguda, kayıt başarısız olursa numara da geri alınır.
        var numbers = await db.Database.SqlQuery<int>($"""
            UPDATE shops SET next_purchase_order_no = next_purchase_order_no + 1
            WHERE id = {shopId}
            RETURNING next_purchase_order_no - 1 AS "Value"
            """).ToListAsync();
        var order = new PurchaseOrder
        {
            ShopId = shopId,
            Number = numbers.Single(),
            SupplierId = supplier.Id,
            Note = request.Note?.Trim(),
            UserId = currentUser.Id!.Value,
            IdempotencyKey = key,
        };
        db.Add(order);
        db.AddRange(request.Items.Select(i => new PurchaseOrderItem
        {
            ShopId = shopId,
            PurchaseOrderId = order.Id,
            PartId = i.PartId!.Value,
            Quantity = i.Quantity,
        }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Created($"/api/purchase-orders/{order.Id}", await ReadAsync(order.Id, db));
    }

    /// <summary>
    /// Gelen parçaları tek transaction'da stoğa ekler, borcu veya peşin ödemeyi yazar ve siparişi kapatır.
    /// Eksik gelen parça için sipariş açık kalmaz: parça hâlâ azsa ihtiyaç listesine yeniden düşer.
    /// </summary>
    private static async Task<IResult> ReceiveAsync(
        Guid id, ReceivePurchaseOrderRequest request, AppDbContext db, CurrentUser currentUser, StockService stock)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var order = await LockAsync(id, db, currentUser);
        if (order is null) return OrderNotFound();
        if (order.Status != PurchaseOrderStatus.Open) return OrderClosed();

        var items = await db.PurchaseOrderItems.Where(i => i.PurchaseOrderId == id).ToListAsync();
        if (request.Items.Count != items.Count || !request.Items.Select(r => r.ItemId!.Value).ToHashSet().SetEquals(items.Select(i => i.Id)))
            return Problems.BadRequest("Siparişteki her parça için gelen miktarı yaz.");
        var received = request.Items.Where(r => r.Quantity > 0).ToList();
        if (received.Count == 0) return Problems.BadRequest("Hiç parça gelmediyse siparişi iptal et.");
        if (received.Any(r => r.Quantity * r.UnitCost > StockService.MaxPurchaseTotal)) return StockService.PurchaseTooLarge();
        if (request.PaidWith is not null && received.Any(r => r.UnitCost is null))
            return Problems.BadRequest("Peşin ödeme için gelen her parçanın alış fiyatı gerekli.");

        // Parçalar hep aynı sırayla kilitlenir, tedarikçi en son. Sıra değişseydi iki işlem birbirini beklerken kilitlenebilirdi.
        foreach (var (item, line) in received
            .Select(r => (Item: items.Single(i => i.Id == r.ItemId), Line: r))
            .OrderBy(x => x.Item.PartId))
        {
            var movement = await stock.PurchaseAsync(
                item.PartId, line.Quantity, line.UnitCost, order.SupplierId, request.PaidWith, $"Sipariş {order.Number}");
            item.StockMovementId = movement.Id;
        }
        order.Status = PurchaseOrderStatus.Received;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static async Task<IResult> CancelAsync(Guid id, AppDbContext db, CurrentUser currentUser)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var order = await LockAsync(id, db, currentUser);
        if (order is null) return OrderNotFound();
        if (order.Status != PurchaseOrderStatus.Open) return OrderClosed();
        order.Status = PurchaseOrderStatus.Cancelled;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    /// <summary>Sipariş kilitlenir: iki kişi aynı anda teslim alırsa mal stoğa iki kez girmez.</summary>
    private static Task<PurchaseOrder?> LockAsync(Guid id, AppDbContext db, CurrentUser currentUser) =>
        db.PurchaseOrders
            .FromSql($"SELECT * FROM purchase_orders WHERE id = {id} AND shop_id = {currentUser.ShopId} FOR UPDATE")
            .SingleOrDefaultAsync();

    private static async Task<PurchaseOrderResponse?> ReadAsync(Guid id, AppDbContext db)
    {
        var items = await (
            from i in db.PurchaseOrderItems
            join p in db.Parts on i.PartId equals p.Id
            where i.PurchaseOrderId == id
            orderby p.Name, i.Id
            select new PurchaseOrderItemResponse(
                i.Id, p.Id, p.Name, p.Code, p.Unit, i.Quantity,
                db.StockMovements.Where(m => m.Id == i.StockMovementId).Select(m => (decimal?)m.QuantityChange).SingleOrDefault(),
                db.StockMovements.Any(m => m.CancelsMovementId != null && m.CancelsMovementId == i.StockMovementId)))
            .ToListAsync();
        return await (
            from o in db.PurchaseOrders
            join s in db.Suppliers on o.SupplierId equals s.Id
            where o.Id == id
            select new PurchaseOrderResponse(
                o.Id, o.Number, o.Status, new SupplierResponse(s.Id, s.Name, s.ContactName, s.Phone, s.Note, s.IsActive),
                o.Note, db.Users.Single(u => u.Id == o.UserId).FullName, o.CreatedAt, items))
            .SingleOrDefaultAsync();
    }

    private static IResult OrderNotFound() => Problems.NotFound("Sipariş bulunamadı.");
    private static IResult OrderClosed() => Problems.Conflict("Bu sipariş daha önce teslim alınmış veya iptal edilmiş.");
}
