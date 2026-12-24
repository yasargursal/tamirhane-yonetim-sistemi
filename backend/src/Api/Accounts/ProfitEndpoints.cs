using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Accounts;

/// <summary>
/// Brüt kâr: satılan parçanın alış fiyatı düşülür; kira ve maaş gibi giderler düşülmez.
/// Alış fiyatı bilinmeyen parça kâra katılmaz, satışı ayrıca bildirilir. Sıfır maliyet sayılsaydı kâr şişerdi.
/// </summary>
public record ProfitTotals(decimal PartSales, decimal PartCost, decimal Labor, decimal UnknownCostSales)
{
    public decimal Total => PartSales - PartCost + Labor;
}

public record ProfitResponse(ProfitTotals Today, ProfitTotals Month);

public static class ProfitEndpoints
{
    public static void MapProfitEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Kâr").RequireAuthorization(AuthSetup.OwnerOnly);
        group.MapGet("/profit", GetAsync);
        group.MapGet("/work-orders/{id:guid}/profit", GetForOrderAsync);
    }

    /// <summary>Bugün ve bu ay teslim edilen işlerin kârı. Ödemesi alınmamış iş de sayılır.</summary>
    private static async Task<ProfitResponse> GetAsync(AppDbContext db, TimeProvider clock)
    {
        var today = TurkeyTime.Today(clock);
        return new ProfitResponse(
            await DeliveredSinceAsync(TurkeyTime.StartOfDay(today)),
            await DeliveredSinceAsync(TurkeyTime.StartOfDay(today.AddDays(1 - today.Day))));

        Task<ProfitTotals> DeliveredSinceAsync(DateTimeOffset start) =>
            SumAsync(db.WorkOrders.Where(w => w.DeliveredAt >= start), db);
    }

    private static async Task<IResult> GetForOrderAsync(Guid id, AppDbContext db)
    {
        var order = db.WorkOrders.Where(w => w.Id == id);
        return await order.AnyAsync()
            ? Results.Ok(await SumAsync(order, db))
            : Problems.NotFound("İş emri bulunamadı.");
    }

    private static async Task<ProfitTotals> SumAsync(IQueryable<WorkOrder> workOrders, AppDbContext db)
    {
        var items =
            from i in db.WorkOrderItems
            join w in workOrders on i.WorkOrderId equals w.Id
            where i.RemovedAt == null
            select new
            {
                i.Type,
                i.UnitCost,
                Sale = Math.Round(i.Quantity * i.UnitPrice, 2),
                Cost = Math.Round(i.Quantity * (i.UnitCost ?? 0), 2),
            };
        return await items
            .GroupBy(_ => 1)
            .Select(g => new ProfitTotals(
                g.Sum(i => i.Type == WorkOrderItemType.Part && i.UnitCost != null ? i.Sale : 0),
                g.Sum(i => i.Cost),
                g.Sum(i => i.Type == WorkOrderItemType.Labor ? i.Sale : 0),
                g.Sum(i => i.Type == WorkOrderItemType.Part && i.UnitCost == null ? i.Sale : 0)))
            .SingleOrDefaultAsync() ?? new ProfitTotals(0, 0, 0, 0);
    }
}
