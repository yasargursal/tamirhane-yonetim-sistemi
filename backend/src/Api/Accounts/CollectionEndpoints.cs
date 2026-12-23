using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Accounts;

public record CollectionTotals(decimal Cash, decimal Card, decimal Transfer)
{
    public decimal Total => Cash + Card + Transfer;
}

public record CollectionsResponse(CollectionTotals Today, CollectionTotals Month);

public static class CollectionEndpoints
{
    public static void MapCollectionEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/collections", GetAsync).WithTags("Borç ve ödeme").RequireAuthorization(AuthSetup.OwnerOnly);

    /// <summary>Bugün ve bu ay alınan ödemeler. Hesap düzeltmesi ve iptal edilen ödeme sayılmaz.</summary>
    private static async Task<CollectionsResponse> GetAsync(AppDbContext db, TimeProvider clock)
    {
        var today = TurkeyTime.Today(clock);
        var todayStart = TurkeyTime.StartOfDay(today);
        var monthStart = TurkeyTime.StartOfDay(today.AddDays(1 - today.Day));

        // Ödeme eksi tutarla saklanır, burada artıya çevrilir.
        var totals = await db.AccountTransactions
            .Where(t => t.Type == AccountTransactionType.Payment && t.CreatedAt >= monthStart
                && !db.AccountTransactions.Any(c => c.CancelsTransactionId == t.Id))
            .GroupBy(t => t.PaymentMethod)
            .Select(g => new
            {
                Method = g.Key,
                Month = -g.Sum(t => t.Amount),
                Today = -g.Sum(t => t.CreatedAt >= todayStart ? t.Amount : 0),
            })
            .ToListAsync();

        decimal Month(PaymentMethod method) => totals.SingleOrDefault(t => t.Method == method)?.Month ?? 0;
        decimal Today(PaymentMethod method) => totals.SingleOrDefault(t => t.Method == method)?.Today ?? 0;
        return new CollectionsResponse(
            new(Today(PaymentMethod.Cash), Today(PaymentMethod.Card), Today(PaymentMethod.Transfer)),
            new(Month(PaymentMethod.Cash), Month(PaymentMethod.Card), Month(PaymentMethod.Transfer)));
    }
}
