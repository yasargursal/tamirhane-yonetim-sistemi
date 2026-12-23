using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Accounts;

public record PaymentRequest(
    [Range(0.01, 9_999_999), DecimalPlaces(2)] decimal Amount,
    [Required] PaymentMethod? Method,
    [MaxLength(500)] string? Note);

/// <summary>Artı tutar borcu artırır, eksi tutar azaltır.</summary>
public record AccountCorrectionRequest(
    [Range(-9_999_999, 9_999_999), DecimalPlaces(2)] decimal Amount,
    [Required, MaxLength(500)] string Note);

public record DebtorResponse(Guid CustomerId, string FullName, string? Phone, decimal Balance);

public record AccountTransactionResponse(
    Guid Id, AccountTransactionType Type, decimal Amount, PaymentMethod? PaymentMethod,
    int? WorkOrderNumber, string UserName, string? Note, DateTimeOffset CreatedAt);

public record AccountResponse(Guid CustomerId, string FullName, string? Phone, decimal Balance, List<AccountTransactionResponse> Transactions);

public static class AccountEndpoints
{
    private const string IdempotencyHeader = "Idempotency-Key";

    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapGet("/debtors", ListDebtorsAsync);
        group.MapGet("/customers/{id:guid}/account", GetAccountAsync);
        group.MapPost("/customers/{id:guid}/payments", AddPaymentAsync);
        group.MapPost("/customers/{id:guid}/corrections", AddCorrectionAsync).RequireAuthorization(AuthSetup.OwnerOnly);
    }

    /// <summary>"Kimin ne kadar borcu var?" sorusunun cevabı. En çok borcu olan başta.</summary>
    private static Task<List<DebtorResponse>> ListDebtorsAsync(AppDbContext db) =>
        db.Customers
            .Select(c => new
            {
                Customer = c,
                Balance = db.AccountTransactions.Where(t => t.CustomerId == c.Id).Sum(t => t.Amount),
            })
            .Where(x => x.Balance > 0)
            .OrderByDescending(x => x.Balance).ThenBy(x => x.Customer.FullName)
            .Select(x => new DebtorResponse(x.Customer.Id, x.Customer.FullName, x.Customer.Phone, x.Balance))
            .ToListAsync();

    private static async Task<IResult> GetAccountAsync(Guid id, AppDbContext db) =>
        await ReadAsync(id, db) is { } account ? Results.Ok(account) : CustomerNotFound();

    private static Task<IResult> AddPaymentAsync(
        Guid id, PaymentRequest request, [FromHeader(Name = IdempotencyHeader)] Guid? key, AppDbContext db, CurrentUser currentUser) =>
        AddTransactionAsync(id, key, db, currentUser, balance => request.Amount > balance
            ? Problems.Conflict($"Ödeme borçtan fazla olamaz. Güncel borç: {balance:0.00} TL")
            : null,
            new AccountTransaction
            {
                Type = AccountTransactionType.Payment,
                Amount = -request.Amount,
                PaymentMethod = request.Method,
                Note = request.Note?.Trim(),
            });

    private static async Task<IResult> AddCorrectionAsync(
        Guid id, AccountCorrectionRequest request, [FromHeader(Name = IdempotencyHeader)] Guid? key, AppDbContext db, CurrentUser currentUser) =>
        request.Amount == 0
            ? Problems.BadRequest("Düzeltme tutarı sıfır olamaz.")
            : await AddTransactionAsync(id, key, db, currentUser, _ => null, new AccountTransaction
            {
                Type = AccountTransactionType.Correction,
                Amount = request.Amount,
                Note = request.Note.Trim(),
            });

    private static async Task<IResult> AddTransactionAsync(
        Guid customerId, Guid? key, AppDbContext db, CurrentUser currentUser, Func<decimal, IResult?> check, AccountTransaction entry)
    {
        if (key is null) return Problems.BadRequest($"{IdempotencyHeader} başlığı zorunlu.");

        var shopId = currentUser.ShopId!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Müşteri kilitlenir: aynı anda gelen iki ödeme sırayla işlenir, ikisi de eski borcu görüp geçemez.
        var customer = await db.Customers
            .FromSql($"SELECT * FROM customers WHERE id = {customerId} AND shop_id = {shopId} FOR UPDATE")
            .SingleOrDefaultAsync();
        if (customer is null) return CustomerNotFound();

        // Yanıtı yolda kaybolan istek yeniden gönderilmiş olabilir. Bakiyeden önce bakılır: ilk ödeme borcu
        // kapattıysa ikincisi "borçtan fazla" hatası değil, başarılı yanıt almalı.
        var earlier = await db.AccountTransactions.AsNoTracking().SingleOrDefaultAsync(t => t.IdempotencyKey == key);
        if (earlier is not null)
        {
            var sameRequest = earlier.CustomerId == customerId && earlier.Type == entry.Type
                && earlier.Amount == entry.Amount && earlier.PaymentMethod == entry.PaymentMethod;
            return sameRequest
                ? Results.Ok(await ReadAsync(customerId, db))
                : Problems.Conflict("Bu formdaki işlem daha önce kaydedildi. Hesap hareketlerine bak, gerekirse formu yeniden aç.");
        }

        var balance = await db.AccountTransactions.Where(t => t.CustomerId == customerId).SumAsync(t => t.Amount);
        if (check(balance) is { } error) return error;

        entry.ShopId = shopId;
        entry.CustomerId = customerId;
        entry.UserId = currentUser.Id!.Value;
        entry.IdempotencyKey = key;
        db.Add(entry);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(customerId, db));
    }

    private static async Task<AccountResponse?> ReadAsync(Guid customerId, AppDbContext db)
    {
        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId);
        if (customer is null) return null;

        var transactions = await db.AccountTransactions
            .Where(t => t.CustomerId == customerId)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new AccountTransactionResponse(
                t.Id, t.Type, t.Amount, t.PaymentMethod,
                db.WorkOrders.Where(w => w.Id == t.WorkOrderId).Select(w => (int?)w.Number).SingleOrDefault(),
                db.Users.Single(u => u.Id == t.UserId).FullName,
                t.Note, t.CreatedAt))
            .ToListAsync();
        return new AccountResponse(customerId, customer.FullName, customer.Phone, transactions.Sum(t => t.Amount), transactions);
    }

    private static IResult CustomerNotFound() => Problems.NotFound("Müşteri bulunamadı.");
}
