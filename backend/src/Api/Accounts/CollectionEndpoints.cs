using Api.Auth;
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
    private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static void MapCollectionEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/collections", GetAsync).RequireAuthorization(AuthSetup.OwnerOnly);

    /// <summary>Bugün ve bu ay alınan ödemeler. Hesap düzeltmesi kasaya giren para olmadığı için sayılmaz.</summary>
    private static async Task<CollectionsResponse> GetAsync(AppDbContext db, TimeProvider clock)
    {
        // Zamanlar UTC saklanır ama gün Türkiye saatine göre başlar. UTC'ye göre bölünseydi
        // gece 00:00 ile 03:00 arasında alınan ödeme bir önceki güne yazılırdı.
        var today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Turkey).Date;
        var todayStart = StartOfDay(today);
        var monthStart = StartOfDay(today.AddDays(1 - today.Day));

        // Ödeme eksi tutarla saklanır, burada artıya çevrilir.
        var totals = await db.AccountTransactions
            .Where(t => t.Type == AccountTransactionType.Payment && t.CreatedAt >= monthStart)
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

    private static DateTimeOffset StartOfDay(DateTime day) =>
        new DateTimeOffset(day, Turkey.GetUtcOffset(day)).ToUniversalTime();
}
