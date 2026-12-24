using Api.Accounts;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Suppliers;

public record SupplierBalanceResponse(Guid SupplierId, decimal Balance);

public record SupplierTransactionResponse(
    Guid Id, SupplierTransactionType Type, decimal Amount, PaymentMethod? PaymentMethod, string? PartName,
    string UserName, string? Note, DateTimeOffset CreatedAt, bool IsCancelled);

/// <param name="Balance">Artıysa dükkan tedarikçiye borçludur.</param>
public record SupplierAccountResponse(Guid SupplierId, decimal Balance, List<SupplierTransactionResponse> Transactions);

/// <summary>Müşteri hesabıyla aynı kurallar. Tutarlar alış fiyatını ele verdiği için yalnızca patrona açıktır.</summary>
public static class SupplierAccountEndpoints
{
    public static void MapSupplierAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/suppliers").WithTags("Tedarikçi hesabı").RequireAuthorization(AuthSetup.OwnerOnly);
        group.MapGet("/balances", ListBalancesAsync);
        group.MapGet("/{id:guid}/account", GetAsync);
        group.MapPost("/{id:guid}/payments", AddPaymentAsync);
        group.MapPost("/{id:guid}/payments/{paymentId:guid}/cancellation", CancelPaymentAsync);
        group.MapPost("/{id:guid}/corrections", AddCorrectionAsync);
    }

    /// <summary>Hesabı kapalı olmayan tedarikçiler.</summary>
    private static Task<List<SupplierBalanceResponse>> ListBalancesAsync(AppDbContext db) =>
        db.SupplierTransactions
            .GroupBy(t => t.SupplierId)
            .Select(g => new { SupplierId = g.Key, Balance = g.Sum(t => t.Amount) })
            .Where(x => x.Balance != 0)
            .Select(x => new SupplierBalanceResponse(x.SupplierId, x.Balance))
            .ToListAsync();

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db) =>
        await db.Suppliers.AnyAsync(s => s.Id == id) ? Results.Ok(await ReadAsync(id, db)) : SupplierNotFound();

    private static Task<IResult> AddPaymentAsync(
        Guid id, PaymentRequest request, [FromHeader(Name = Idempotency.Header)] Guid? key, AppDbContext db, CurrentUser currentUser) =>
        AddTransactionAsync(id, key, db, currentUser, balance => request.Amount > balance
            ? Problems.Conflict($"Ödeme borçtan fazla olamaz. Güncel borç: {balance:0.00} TL")
            : null,
            new SupplierTransaction
            {
                Type = SupplierTransactionType.Payment,
                Amount = -request.Amount,
                PaymentMethod = request.Method,
                Note = request.Note?.Trim(),
            });

    private static async Task<IResult> AddCorrectionAsync(
        Guid id, AccountCorrectionRequest request, [FromHeader(Name = Idempotency.Header)] Guid? key, AppDbContext db, CurrentUser currentUser) =>
        request.Amount == 0
            ? Problems.BadRequest("Düzeltme tutarı sıfır olamaz.")
            : await AddTransactionAsync(id, key, db, currentUser, _ => null, new SupplierTransaction
            {
                Type = SupplierTransactionType.Correction,
                Amount = request.Amount,
                Note = request.Note.Trim(),
            });

    private static async Task<IResult> AddTransactionAsync(
        Guid supplierId, Guid? key, AppDbContext db, CurrentUser currentUser, Func<decimal, IResult?> check, SupplierTransaction entry)
    {
        if (key is null) return Idempotency.KeyMissing();

        var shopId = currentUser.ShopId!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await LockAsync(supplierId, shopId, db) is null) return SupplierNotFound();

        // Bakiyeden önce bakılır: ilk ödeme borcu kapattıysa tekrarı "borçtan fazla" hatası almamalı.
        var earlier = await db.SupplierTransactions.AsNoTracking().SingleOrDefaultAsync(t => t.IdempotencyKey == key);
        if (earlier is not null)
            return earlier.SupplierId == supplierId && earlier.Type == entry.Type
                && earlier.Amount == entry.Amount && earlier.PaymentMethod == entry.PaymentMethod
                ? Results.Ok(await ReadAsync(supplierId, db))
                : Idempotency.KeyReused();

        if (check(await BalanceAsync(supplierId, db)) is { } error) return error;

        entry.ShopId = shopId;
        entry.SupplierId = supplierId;
        entry.UserId = currentUser.Id!.Value;
        entry.IdempotencyKey = key;
        db.Add(entry);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(supplierId, db));
    }

    /// <summary>Bir ödeme bir kez iptal edilebilir. Tekrar gelen istek yeni kayıt yazmaz, güncel hesabı alır.</summary>
    private static async Task<IResult> CancelPaymentAsync(
        Guid id, Guid paymentId, PaymentCancellationRequest request, AppDbContext db, CurrentUser currentUser)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await LockAsync(id, currentUser.ShopId!.Value, db) is null) return SupplierNotFound();

        var payment = await db.SupplierTransactions.AsNoTracking().SingleOrDefaultAsync(t =>
            t.Id == paymentId && t.SupplierId == id && t.Type == SupplierTransactionType.Payment);
        if (payment is null) return Problems.NotFound("Ödeme bulunamadı.");

        if (!await db.SupplierTransactions.AnyAsync(t => t.CancelsTransactionId == paymentId))
        {
            db.Add(NewCancellation(payment, currentUser, request.Note));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        return Results.Ok(await ReadAsync(id, db));
    }

    /// <summary>
    /// Stok girişinin borcunu yazar. Peşin ödendiyse ödeme de yazılır, böylece hesap geçmişinde ikisi de görünür.
    /// Açık bir transaction içinde ve tedarikçi kilitliyken çağrılır, kaydetmek çağıranın işidir.
    /// </summary>
    internal static void AddPurchase(
        Guid supplierId, Guid movementId, decimal total, PaymentMethod? paidWith, AppDbContext db, CurrentUser currentUser)
    {
        if (total == 0) return; // bedelsiz gelen parça
        db.Add(New(SupplierTransactionType.Purchase, total));
        if (paidWith is not null) db.Add(New(SupplierTransactionType.Payment, -total));

        SupplierTransaction New(SupplierTransactionType type, decimal amount) => new()
        {
            ShopId = currentUser.ShopId!.Value,
            SupplierId = supplierId,
            Type = type,
            Amount = amount,
            PaymentMethod = type == SupplierTransactionType.Payment ? paidWith : null,
            StockMovementId = movementId,
            UserId = currentUser.Id!.Value,
        };
    }

    /// <summary>
    /// İptal edilen stok girişinin borcunu ve peşin ödemesini geri alır. Sonradan yapılan ödemelere dokunulmaz,
    /// çünkü o para gerçekten verildi: hesap eksiye düşerse tedarikçi dükkana borçludur.
    /// </summary>
    internal static async Task CancelPurchaseAsync(Guid movementId, string note, AppDbContext db, CurrentUser currentUser)
    {
        var entries = await db.SupplierTransactions.AsNoTracking()
            .Where(t => t.StockMovementId == movementId && t.Type != SupplierTransactionType.Cancellation
                && !db.SupplierTransactions.Any(c => c.CancelsTransactionId == t.Id))
            .ToListAsync();
        foreach (var entry in entries)
        {
            var cancellation = NewCancellation(entry, currentUser, note);
            cancellation.StockMovementId = movementId;
            db.Add(cancellation);
        }
    }

    private static SupplierTransaction NewCancellation(SupplierTransaction cancelled, CurrentUser currentUser, string note) => new()
    {
        ShopId = cancelled.ShopId,
        SupplierId = cancelled.SupplierId,
        Type = SupplierTransactionType.Cancellation,
        Amount = -cancelled.Amount,
        PaymentMethod = cancelled.PaymentMethod,
        CancelsTransactionId = cancelled.Id,
        UserId = currentUser.Id!.Value,
        Note = note.Trim(),
    };

    /// <summary>Hesabı değiştiren her işlem önce tedarikçiyi kilitler, işlemler sırayla yapılır.</summary>
    internal static Task<Supplier?> LockAsync(Guid id, Guid shopId, AppDbContext db) =>
        db.Suppliers
            .FromSql($"SELECT * FROM suppliers WHERE id = {id} AND shop_id = {shopId} FOR UPDATE")
            .SingleOrDefaultAsync();

    internal static Task<decimal> BalanceAsync(Guid id, AppDbContext db) =>
        db.SupplierTransactions.Where(t => t.SupplierId == id).SumAsync(t => t.Amount);

    private static async Task<SupplierAccountResponse> ReadAsync(Guid id, AppDbContext db)
    {
        var transactions = await db.SupplierTransactions
            .Where(t => t.SupplierId == id)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new SupplierTransactionResponse(
                t.Id, t.Type, t.Amount, t.PaymentMethod,
                (from m in db.StockMovements
                 join p in db.Parts on m.PartId equals p.Id
                 where m.Id == t.StockMovementId
                 select p.Name).SingleOrDefault(),
                db.Users.Single(u => u.Id == t.UserId).FullName,
                t.Note, t.CreatedAt,
                db.SupplierTransactions.Any(c => c.CancelsTransactionId == t.Id)))
            .ToListAsync();
        return new SupplierAccountResponse(id, transactions.Sum(t => t.Amount), transactions);
    }

    private static IResult SupplierNotFound() => Problems.NotFound("Tedarikçi bulunamadı.");
}
