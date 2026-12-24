using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Suppliers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Parts;

public record CreatePartRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(50)] string? Code,
    [Required, MaxLength(20)] string Unit,
    [Range(0, 9_999_999), DecimalPlaces(2)] decimal SalePrice,
    [Range(0, 99_999), DecimalPlaces(3)] decimal MinQuantity = 0,
    [Range(0, 99_999), DecimalPlaces(3)] decimal InitialQuantity = 0,
    [Range(0, 9_999_999), DecimalPlaces(2)] decimal? PurchasePrice = null);

public record UpdatePartRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(50)] string? Code,
    [Required, MaxLength(20)] string Unit,
    [Required, Range(0, 9_999_999), DecimalPlaces(2)] decimal? SalePrice,
    [Required, Range(0, 99_999), DecimalPlaces(3)] decimal? MinQuantity,
    [Required] bool? IsActive);

/// <summary>UnitCost yazılırsa parçanın alış fiyatı da güncellenir, boşsa eskisi kalır.</summary>
/// <param name="PaidWith">Tedarikçiye peşin ödendiyse yöntemi. Boşsa tutar tedarikçiye borç yazılır.</param>
public record PurchaseRequest(
    [Range(0.001, 99_999), DecimalPlaces(3)] decimal Quantity,
    [Range(0, 9_999_999), DecimalPlaces(2)] decimal? UnitCost,
    [MaxLength(500)] string? Note,
    Guid? SupplierId,
    PaymentMethod? PaidWith);

public record PurchaseCancellationRequest([Required, MaxLength(500)] string Note);

public record PartCost([Range(0, 9_999_999), DecimalPlaces(2)] decimal? PurchasePrice);

public record StockCorrectionRequest(
    [Range(-99_999, 99_999), DecimalPlaces(3)] decimal QuantityChange,
    [Required, MaxLength(500)] string Note);

public record PartResponse(
    Guid Id, string Name, string? Code, string Unit, decimal QuantityOnHand, decimal MinQuantity, decimal SalePrice, bool IsActive)
{
    public bool IsLow => QuantityOnHand < MinQuantity;
}

public record StockMovementResponse(
    Guid Id, decimal QuantityChange, StockMovementReason Reason, int? WorkOrderNumber, string? SupplierName, string UserName, string? Note, DateTimeOffset CreatedAt);

public static class PartEndpoints
{
    private const int MaxResults = 100;
    private const decimal MaxPurchaseTotal = 9_999_999;

    public static void MapPartEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parts").WithTags("Stok");
        group.MapGet("/", SearchAsync); // usta da iş emrine eklemek için parçaları görür
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync).RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization(AuthSetup.OwnerOnly);
        // Alış fiyatı PartResponse'a eklenmez: o yanıtı usta ve kasiyer de alır.
        group.MapGet("/{id:guid}/cost", GetCostAsync).RequireAuthorization(AuthSetup.OwnerOnly);
        group.MapPut("/{id:guid}/cost", UpdateCostAsync).RequireAuthorization(AuthSetup.OwnerOnly);
        group.MapGet("/{id:guid}/movements", ListMovementsAsync).RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapPost("/{id:guid}/purchases", PurchaseAsync).RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapPost("/{id:guid}/purchases/{movementId:guid}/cancellation", CancelPurchaseAsync).RequireAuthorization(AuthSetup.OwnerOnly);
        group.MapPost("/{id:guid}/corrections", CorrectAsync).RequireAuthorization(AuthSetup.OwnerOnly);
    }

    private static Task<List<PartResponse>> SearchAsync(string? search, bool? low, bool? includeInactive, AppDbContext db)
    {
        var parts = db.Parts.AsQueryable();
        if (includeInactive != true) parts = parts.Where(p => p.IsActive);
        if (low == true) parts = parts.Where(p => p.QuantityOnHand < p.MinQuantity);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = SearchText.Normalize(search);
            parts = parts.Where(p =>
                p.Name.Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLower().Contains(text)
                || p.Code!.Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLower().Contains(text));
        }

        return SelectResponse(parts.OrderBy(p => p.Name).ThenBy(p => p.Id).Take(MaxResults)).ToListAsync();
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db) =>
        await SelectResponse(db.Parts.Where(p => p.Id == id)).SingleOrDefaultAsync() is { } part
            ? Results.Ok(part)
            : PartNotFound();

    private static async Task<IResult> CreateAsync(
        CreatePartRequest request, AppDbContext db, CurrentUser currentUser, StockService stock)
    {
        var part = new Part
        {
            ShopId = currentUser.ShopId!.Value,
            Name = request.Name.Trim(),
            Code = request.Code?.Trim(),
            Unit = request.Unit.Trim(),
            SalePrice = request.SalePrice,
            MinQuantity = request.MinQuantity,
            PurchasePrice = request.PurchasePrice,
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Add(part);
        await db.SaveChangesAsync();
        if (request.InitialQuantity > 0)
        {
            await stock.TryChangeAsync(part.Id, request.InitialQuantity, StockMovementReason.Purchase, note: "İlk stok", unitCost: request.PurchasePrice);
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();

        return Results.Created($"/api/parts/{part.Id}", await ReadAsync(part.Id, db));
    }

    /// <summary>Miktar buradan değişmez; stok girişi veya düzeltme gerekir. Eski iş emirlerinin fiyatı da değişmez.</summary>
    private static async Task<IResult> UpdateAsync(Guid id, UpdatePartRequest request, AppDbContext db)
    {
        var part = await db.Parts.SingleOrDefaultAsync(p => p.Id == id);
        if (part is null) return PartNotFound();

        part.Name = request.Name.Trim();
        part.Code = request.Code?.Trim();
        part.Unit = request.Unit.Trim();
        part.SalePrice = request.SalePrice!.Value;
        part.MinQuantity = request.MinQuantity!.Value;
        part.IsActive = request.IsActive!.Value;
        await db.SaveChangesAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static async Task<IResult> GetCostAsync(Guid id, AppDbContext db) =>
        await db.Parts.Where(p => p.Id == id).Select(p => new PartCost(p.PurchasePrice)).SingleOrDefaultAsync() is { } cost
            ? Results.Ok(cost)
            : PartNotFound();

    /// <summary>Yalnızca bundan sonra eklenecek satırları etkiler. Eski iş emirlerinin kârı değişmez.</summary>
    private static async Task<IResult> UpdateCostAsync(Guid id, PartCost request, AppDbContext db)
    {
        var part = await db.Parts.SingleOrDefaultAsync(p => p.Id == id);
        if (part is null) return PartNotFound();

        part.PurchasePrice = request.PurchasePrice;
        await db.SaveChangesAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static async Task<IResult> ListMovementsAsync(Guid id, AppDbContext db)
    {
        if (!await db.Parts.AnyAsync(p => p.Id == id)) return PartNotFound();

        return Results.Ok(await db.StockMovements
            .Where(m => m.PartId == id)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Take(MaxResults)
            .Select(m => new StockMovementResponse(
                m.Id, m.QuantityChange, m.Reason,
                (from i in db.WorkOrderItems
                 join w in db.WorkOrders on i.WorkOrderId equals w.Id
                 where i.Id == m.WorkOrderItemId
                 select (int?)w.Number).SingleOrDefault(),
                db.Suppliers.Where(s => s.Id == m.SupplierId).Select(s => s.Name).SingleOrDefault(),
                db.Users.Single(u => u.Id == m.UserId).FullName,
                m.Note, m.CreatedAt))
            .ToListAsync());
    }

    private static async Task<IResult> PurchaseAsync(
        Guid id, PurchaseRequest request, [FromHeader(Name = Idempotency.Header)] Guid? key,
        AppDbContext db, CurrentUser currentUser, StockService stock) =>
        request.PaidWith is not null && (request.SupplierId is null || request.UnitCost is null)
            ? Problems.BadRequest("Ödeme yazmak için tedarikçi ve alış fiyatı gerekli.")
            : request.Quantity * request.UnitCost > MaxPurchaseTotal
            ? Problems.BadRequest("Alımın toplam tutarı çok büyük. Miktarı ve fiyatı kontrol et.")
            : await ChangeStockAsync(id, key, request.Quantity, StockMovementReason.Purchase, request.Note, db, currentUser, stock,
                request.UnitCost, request.SupplierId, request.PaidWith);

    /// <summary>
    /// Yanlış girilen alımı geri alır: miktar stoktan düşer, tedarikçiye yazılan borç ve peşin ödeme ters kayıtla kapanır.
    /// Parçanın son alış fiyatı değişmez, gerekirse patron düzeltir.
    /// </summary>
    private static async Task<IResult> CancelPurchaseAsync(
        Guid id, Guid movementId, PurchaseCancellationRequest request, AppDbContext db, CurrentUser currentUser, StockService stock)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Stok girişiyle aynı sıra: önce parça, sonra tedarikçi. Ters sırada iki işlem birbirini kilitleyebilirdi.
        if (await LockPartAsync(id, currentUser.ShopId!.Value, db) is null) return PartNotFound();
        var purchase = await db.StockMovements.AsNoTracking().SingleOrDefaultAsync(m =>
            m.Id == movementId && m.PartId == id && m.Reason == StockMovementReason.Purchase);
        if (purchase is null) return Problems.NotFound("Stok girişi bulunamadı.");

        if (!await db.StockMovements.AnyAsync(m => m.CancelsMovementId == movementId))
        {
            if (purchase.SupplierId is { } supplierId)
                await SupplierAccountEndpoints.LockAsync(supplierId, currentUser.ShopId!.Value, db);
            if (await stock.TryChangeAsync(id, -purchase.QuantityChange, StockMovementReason.PurchaseCancellation,
                note: request.Note, cancelsMovementId: movementId) is null)
                return Problems.Conflict("Bu alımdan gelen parçanın bir kısmı kullanılmış, stok yetmediği için iptal edilemez.");
            await SupplierAccountEndpoints.CancelPurchaseAsync(movementId, request.Note, db, currentUser);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        return Results.Ok(await ReadAsync(id, db));
    }

    /// <summary>Parça kilitlenir: aynı anda gelen iki kopyadan ikincisi, birincinin yazdığı hareketi görür.</summary>
    private static Task<Part?> LockPartAsync(Guid id, Guid shopId, AppDbContext db) =>
        db.Parts
            .FromSql($"SELECT * FROM parts WHERE id = {id} AND shop_id = {shopId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();

    private static async Task<IResult> CorrectAsync(
        Guid id, StockCorrectionRequest request, [FromHeader(Name = Idempotency.Header)] Guid? key,
        AppDbContext db, CurrentUser currentUser, StockService stock) =>
        request.QuantityChange == 0
            ? Problems.BadRequest("Düzeltme miktarı sıfır olamaz.")
            : await ChangeStockAsync(id, key, request.QuantityChange, StockMovementReason.Correction, request.Note, db, currentUser, stock);

    private static async Task<IResult> ChangeStockAsync(
        Guid id, Guid? key, decimal change, StockMovementReason reason, string? note,
        AppDbContext db, CurrentUser currentUser, StockService stock, decimal? unitCost = null, Guid? supplierId = null, PaymentMethod? paidWith = null)
    {
        if (key is null) return Idempotency.KeyMissing();

        var shopId = currentUser.ShopId!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (await LockPartAsync(id, shopId, db) is null) return PartNotFound();

        var earlier = await db.StockMovements.AsNoTracking().SingleOrDefaultAsync(m => m.IdempotencyKey == key);
        if (earlier is not null)
            return earlier.PartId == id && earlier.Reason == reason && earlier.QuantityChange == change
                && earlier.UnitCost == unitCost && earlier.SupplierId == supplierId
                && await PaidWithAsync(earlier.Id, db) == paidWith
                ? Results.Ok(await ReadAsync(id, db))
                : Idempotency.KeyReused();

        if (supplierId is { } supplier && await SupplierAccountEndpoints.LockAsync(supplier, shopId, db) is not { IsActive: true })
            return Problems.BadRequest("Tedarikçi bulunamadı.");

        var movement = await stock.TryChangeAsync(id, change, reason, note: note, idempotencyKey: key, unitCost: unitCost, supplierId: supplierId);
        if (movement is null)
            return Problems.Conflict("Stok sıfırın altına düşemez.");
        if (unitCost is not null)
            await db.Parts.Where(p => p.Id == id).ExecuteUpdateAsync(set => set.SetProperty(p => p.PurchasePrice, unitCost));
        if (supplierId is not null && unitCost is not null)
            SupplierAccountEndpoints.AddPurchase(
                supplierId.Value, movement.Id, WorkOrderItem.CalculateTotal(change, unitCost.Value), paidWith, db, currentUser);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static Task<PaymentMethod?> PaidWithAsync(Guid movementId, AppDbContext db) =>
        db.SupplierTransactions
            .Where(t => t.StockMovementId == movementId && t.Type == SupplierTransactionType.Payment)
            .Select(t => t.PaymentMethod)
            .SingleOrDefaultAsync();

    private static Task<PartResponse> ReadAsync(Guid id, AppDbContext db) =>
        SelectResponse(db.Parts.Where(p => p.Id == id)).SingleAsync();

    private static IQueryable<PartResponse> SelectResponse(IQueryable<Part> parts) =>
        parts.Select(p => new PartResponse(p.Id, p.Name, p.Code, p.Unit, p.QuantityOnHand, p.MinQuantity, p.SalePrice, p.IsActive));

    private static IResult PartNotFound() => Problems.NotFound("Parça bulunamadı.");
}
