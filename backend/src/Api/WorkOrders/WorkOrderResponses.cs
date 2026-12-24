using Api.Data;
using Api.Data.Entities;

namespace Api.WorkOrders;

public record WorkOrderSummary(
    Guid Id, int Number, WorkOrderStatus Status, string Plate, string CustomerName, string Complaint, DateTimeOffset CreatedAt,
    DateOnly? EstimatedDeliveryOn, decimal Total);

public record WorkOrderItemResponse(Guid Id, WorkOrderItemType Type, string Description, decimal Quantity, decimal UnitPrice)
{
    public decimal Total => WorkOrderItem.CalculateTotal(Quantity, UnitPrice);
}

public record WorkOrderResponse(
    Guid Id, int Number, WorkOrderStatus Status, Guid VehicleId, string Plate,
    string? VehicleBrand, string? VehicleModel, int? VehicleYear, DateOnly? NextServiceOn, int? NextServiceKm, Guid CustomerId, string CustomerName, string? CustomerPhone,
    Guid? AssignedUserId, string? AssignedUserName, string Complaint, string? Diagnosis, int? OdometerKm, int? PreviousOdometerKm,
    DateTimeOffset CreatedAt, DateOnly? EstimatedDeliveryOn, DateTimeOffset? DeliveredAt, List<WorkOrderItemResponse> Items)
{
    public decimal Total => Items.Sum(i => i.Total);
}

public static class WorkOrderQueries
{
    public static IQueryable<WorkOrderSummary> SelectSummary(this IQueryable<WorkOrder> workOrders, AppDbContext db) =>
        workOrders.Select(w => new WorkOrderSummary(
            w.Id, w.Number, w.Status,
            db.Vehicles.Single(v => v.Id == w.VehicleId).Plate,
            db.Customers.Single(c => c.Id == w.CustomerId).FullName,
            w.Complaint, w.CreatedAt, w.EstimatedDeliveryOn,
            // Toplam SQL'de hesaplanır. PostgreSQL'in round'u da WorkOrderItem.CalculateTotal gibi 0,005'i yukarı yuvarlar.
            db.WorkOrderItems
                .Where(i => i.WorkOrderId == w.Id && i.RemovedAt == null)
                .Sum(i => Math.Round(i.Quantity * i.UnitPrice, 2))));

    public static IQueryable<WorkOrderResponse> SelectResponse(this IQueryable<WorkOrder> workOrders, AppDbContext db) =>
        workOrders.Select(w => new WorkOrderResponse(
            w.Id, w.Number, w.Status,
            w.VehicleId, db.Vehicles.Single(v => v.Id == w.VehicleId).Plate,
            db.Vehicles.Single(v => v.Id == w.VehicleId).Brand,
            db.Vehicles.Single(v => v.Id == w.VehicleId).Model,
            db.Vehicles.Single(v => v.Id == w.VehicleId).Year,
            db.Vehicles.Single(v => v.Id == w.VehicleId).NextServiceOn,
            db.Vehicles.Single(v => v.Id == w.VehicleId).NextServiceKm,
            w.CustomerId, db.Customers.Single(c => c.Id == w.CustomerId).FullName,
            db.Customers.Single(c => c.Id == w.CustomerId).Phone,
            w.AssignedUserId, db.Users.Where(u => u.Id == w.AssignedUserId).Select(u => u.FullName).SingleOrDefault(),
            w.Complaint, w.Diagnosis, w.OdometerKm,
            // Aynı aracın bundan önceki son kilometresi. Ekran, daha düşük yazılırsa uyarır.
            db.WorkOrders
                .Where(o => o.VehicleId == w.VehicleId && o.Number < w.Number && o.OdometerKm != null)
                .OrderByDescending(o => o.Number)
                .Select(o => o.OdometerKm)
                .FirstOrDefault(),
            w.CreatedAt, w.EstimatedDeliveryOn, w.DeliveredAt,
            db.WorkOrderItems
                .Where(i => i.WorkOrderId == w.Id && i.RemovedAt == null)
                .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
                .Select(i => new WorkOrderItemResponse(i.Id, i.Type, i.Description, i.Quantity, i.UnitPrice))
                .ToList()));
}
