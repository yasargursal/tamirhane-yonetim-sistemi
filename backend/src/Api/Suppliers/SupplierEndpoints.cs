using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Suppliers;

public record SupplierRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(100)] string? ContactName,
    [MaxLength(30)] string? Phone,
    [MaxLength(1000)] string? Note);

public record SupplierActiveRequest([Required] bool? IsActive);

public record SupplierResponse(Guid Id, string Name, string? ContactName, string? Phone, string? Note, bool IsActive);

/// <param name="Total">Alış fiyatı yazılmadıysa boştur, sıfır değildir.</param>
public record SupplierPurchaseResponse(
    Guid Id, Guid PartId, string PartName, string Unit, decimal Quantity, decimal? UnitCost, decimal? Total,
    string UserName, string? Note, DateTimeOffset CreatedAt, bool IsCancelled);

public static class SupplierEndpoints
{
    private const int MaxResults = 100;

    public static void MapSupplierEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/suppliers").WithTags("Tedarikçi").RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPut("/{id:guid}/active", SetActiveAsync).RequireAuthorization(AuthSetup.OwnerOnly);
        // Alış fiyatı göründüğü için yalnızca patrona açık.
        group.MapGet("/{id:guid}/purchases", ListPurchasesAsync).RequireAuthorization(AuthSetup.OwnerOnly);
    }

    /// <summary>Bir dükkanın tedarikçisi az olduğu için arama ve sayfalama yoktur.</summary>
    private static Task<List<SupplierResponse>> ListAsync(bool? includeInactive, AppDbContext db) =>
        db.Suppliers
            .Where(s => s.IsActive || includeInactive == true)
            .OrderBy(s => s.Name).ThenBy(s => s.Id)
            .Select(s => new SupplierResponse(s.Id, s.Name, s.ContactName, s.Phone, s.Note, s.IsActive))
            .ToListAsync();

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db) =>
        await db.Suppliers.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id) is { } supplier
            ? Results.Ok(ToResponse(supplier))
            : SupplierNotFound();

    private static async Task<IResult> CreateAsync(SupplierRequest request, AppDbContext db, CurrentUser currentUser)
    {
        var supplier = new Supplier { ShopId = currentUser.ShopId!.Value, Name = "" };
        db.Add(supplier);
        return await SaveAsync(supplier, request, db)
            ?? Results.Created($"/api/suppliers/{supplier.Id}", ToResponse(supplier));
    }

    private static async Task<IResult> UpdateAsync(Guid id, SupplierRequest request, AppDbContext db)
    {
        var supplier = await db.Suppliers.SingleOrDefaultAsync(s => s.Id == id);
        if (supplier is null) return SupplierNotFound();
        return await SaveAsync(supplier, request, db) ?? Results.Ok(ToResponse(supplier));
    }

    private static async Task<IResult> SetActiveAsync(Guid id, SupplierActiveRequest request, AppDbContext db, CurrentUser currentUser)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var supplier = await SupplierAccountEndpoints.LockAsync(id, currentUser.ShopId!.Value, db);
        if (supplier is null) return SupplierNotFound();
        // Kaldırılan firma listeden çıkar, açık kalan borç unutulurdu.
        if (request.IsActive == false && await SupplierAccountEndpoints.BalanceAsync(id, db) != 0)
            return Problems.Conflict("Bu tedarikçinin hesabı kapalı değil. Kaldırmadan önce borcu öde veya hesabı düzelt.");
        if (request.IsActive == false && await db.PurchaseOrders.AnyAsync(o => o.SupplierId == id && o.Status == PurchaseOrderStatus.Open))
            return Problems.Conflict("Bu tedarikçiye verilmiş açık sipariş var. Önce siparişi teslim al veya iptal et.");
        supplier.IsActive = request.IsActive!.Value;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(ToResponse(supplier));
    }

    /// <summary>
    /// En yeni alım başta. Sonraki sayfa için son satırın id'si before olarak gönderilir:
    /// id'ler uuid v7 olduğundan zamana göre sıralıdır.
    /// </summary>
    private static async Task<IResult> ListPurchasesAsync(Guid id, Guid? before, int? limit, AppDbContext db)
    {
        if (!await db.Suppliers.AnyAsync(s => s.Id == id)) return SupplierNotFound();

        var purchases = db.StockMovements.Where(m => m.SupplierId == id);
        if (before is { } lastId) purchases = purchases.Where(m => m.Id < lastId);
        return Results.Ok(await (
            from m in purchases
            join p in db.Parts on m.PartId equals p.Id
            join u in db.Users on m.UserId equals u.Id
            orderby m.Id descending
            select new SupplierPurchaseResponse(
                m.Id, p.Id, p.Name, p.Unit, m.QuantityChange, m.UnitCost,
                m.UnitCost == null ? null : Math.Round(m.QuantityChange * m.UnitCost.Value, 2),
                u.FullName, m.Note, m.CreatedAt,
                db.StockMovements.Any(c => c.CancelsMovementId == m.Id)))
            .Take(Math.Clamp(limit ?? MaxResults, 1, MaxResults))
            .ToListAsync());
    }

    /// <summary>Sorun varsa hata yanıtını, yoksa null döner.</summary>
    private static async Task<IResult?> SaveAsync(Supplier supplier, SupplierRequest request, AppDbContext db)
    {
        supplier.Name = request.Name.Trim();
        supplier.ContactName = request.ContactName?.Trim();
        supplier.Phone = request.Phone?.Trim();
        supplier.Note = request.Note?.Trim();
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return Problems.Conflict("Bu adla bir tedarikçi zaten kayıtlı. Listede yoksa kaldırılmış olabilir.");
        }
    }

    private static SupplierResponse ToResponse(Supplier s) => new(s.Id, s.Name, s.ContactName, s.Phone, s.Note, s.IsActive);
    private static IResult SupplierNotFound() => Problems.NotFound("Tedarikçi bulunamadı.");
}
