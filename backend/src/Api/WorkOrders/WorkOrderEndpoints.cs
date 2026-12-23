using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.WorkOrders;

public record CreateWorkOrderRequest(
    [Required] Guid? VehicleId,
    [Required, MaxLength(1000)] string Complaint,
    [Range(0, 9_999_999)] int? OdometerKm,
    Guid? AssignedUserId);

public record UpdateWorkOrderRequest(
    [Required, MaxLength(1000)] string Complaint,
    [Range(0, 9_999_999)] int? OdometerKm,
    Guid? AssignedUserId);

public record ChangeStatusRequest([Required] WorkOrderStatus? Status);

public record AddLaborRequest(
    [Required, MaxLength(200)] string Description,
    [Range(0, 9_999_999)] decimal UnitPrice,
    [Range(0.001, 9_999)] decimal Quantity = 1);

public record AssigneeResponse(Guid Id, string FullName, UserRole Role);

public static class WorkOrderEndpoints
{
    private const int MaxResults = 100;

    public static void MapWorkOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/work-orders");
        group.MapGet("/", ListAsync);
        group.MapGet("/assignees", ListAssigneesAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPut("/{id:guid}/status", ChangeStatusAsync);
        group.MapPost("/{id:guid}/labor", AddLaborAsync);
        group.MapDelete("/{id:guid}/items/{itemId:guid}", RemoveItemAsync);
    }

    /// <summary>Örnek: ?status=waiting&amp;status=in_progress. Durum verilmezse hepsi gelir.</summary>
    private static async Task<IResult> ListAsync(string[]? status, AppDbContext db)
    {
        var workOrders = db.WorkOrders.AsQueryable();
        if (status is { Length: > 0 })
        {
            var statuses = Enum.GetValues<WorkOrderStatus>()
                .Where(s => status.Contains(SnakeCaseEnumConverter<WorkOrderStatus>.ToDb(s)))
                .ToList();
            if (statuses.Count != status.Distinct().Count()) return Problems.BadRequest("Geçersiz iş emri durumu.");
            workOrders = workOrders.Where(w => statuses.Contains(w.Status));
        }

        return Results.Ok(await workOrders
            .OrderByDescending(w => w.Number)
            .Take(MaxResults)
            .Select(w => new WorkOrderSummary(
                w.Id, w.Number, w.Status,
                db.Vehicles.Single(v => v.Id == w.VehicleId).Plate,
                db.Customers.Single(c => c.Id == w.CustomerId).FullName,
                w.Complaint, w.CreatedAt))
            .ToListAsync());
    }

    /// <summary>İşin verilebileceği kişiler. /api/users yalnızca patrona açık olduğu için ayrı.</summary>
    private static Task<List<AssigneeResponse>> ListAssigneesAsync(AppDbContext db) =>
        db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new AssigneeResponse(u.Id, u.FullName, u.Role))
            .ToListAsync();

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db) =>
        await ReadAsync(id, db) is { } workOrder ? Results.Ok(workOrder) : WorkOrderNotFound();

    private static async Task<IResult> CreateAsync(CreateWorkOrderRequest request, AppDbContext db, CurrentUser currentUser)
    {
        var shopId = currentUser.ShopId!.Value;
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(v => v.Id == request.VehicleId);
        if (vehicle is null) return Problems.BadRequest("Araç bulunamadı.");
        if (request.AssignedUserId is { } userId && !await IsAssignableAsync(userId, db)) return UserNotAssignable();

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Artırma ve okuma tek sorguda. Aynı anda açılan ikinci iş emri, bu transaction bitene kadar bekler
        // ve bir sonraki numarayı alır. Kayıt başarısız olursa numara da geri alınır, sırada boşluk kalmaz.
        var numbers = await db.Database.SqlQuery<int>($"""
            UPDATE shops SET next_work_order_no = next_work_order_no + 1
            WHERE id = {shopId}
            RETURNING next_work_order_no - 1 AS "Value"
            """).ToListAsync();

        var workOrder = new WorkOrder
        {
            ShopId = shopId,
            Number = numbers.Single(),
            VehicleId = vehicle.Id,
            CustomerId = vehicle.CustomerId, // aracın bugünkü sahibi
            AssignedUserId = request.AssignedUserId,
            Status = WorkOrderStatus.Waiting,
            Complaint = request.Complaint.Trim(),
            OdometerKm = request.OdometerKm,
        };
        db.Add(workOrder);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Created($"/api/work-orders/{workOrder.Id}", await ReadAsync(workOrder.Id, db));
    }

    private static Task<IResult> UpdateAsync(Guid id, UpdateWorkOrderRequest request, AppDbContext db, CurrentUser currentUser) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            // İşi yapan kişi sonradan ayrılmış olabilir; atama değişmiyorsa sorun sayılmaz.
            if (request.AssignedUserId is { } userId && userId != workOrder.AssignedUserId && !await IsAssignableAsync(userId, db))
                return UserNotAssignable();

            workOrder.Complaint = request.Complaint.Trim();
            workOrder.OdometerKm = request.OdometerKm;
            workOrder.AssignedUserId = request.AssignedUserId;
            return null;
        });

    private static Task<IResult> ChangeStatusAsync(Guid id, ChangeStatusRequest request, AppDbContext db, CurrentUser currentUser) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            // Teslim borç kaydı da yazar, kendi yetkisi ve endpoint'i olacak (yol haritası 4. adım).
            if (request.Status == WorkOrderStatus.Delivered)
                return Problems.BadRequest("Teslim işlemi buradan yapılamaz.");
            // Parçalar stoğa dönmeden iptal edilirse stok yanlış kalır (yol haritası 4. adım).
            if (request.Status == WorkOrderStatus.Cancelled && await db.WorkOrderItems.AnyAsync(i =>
                    i.WorkOrderId == id && i.Type == WorkOrderItemType.Part && i.RemovedAt == null))
                return Problems.Conflict("Parça eklenmiş iş emri henüz iptal edilemiyor.");

            workOrder.Status = request.Status!.Value;
            return null;
        });

    private static Task<IResult> AddLaborAsync(Guid id, AddLaborRequest request, AppDbContext db, CurrentUser currentUser) =>
        ChangeOpenOrderAsync(id, db, currentUser, workOrder =>
        {
            db.Add(new WorkOrderItem
            {
                ShopId = workOrder.ShopId,
                WorkOrderId = workOrder.Id,
                Type = WorkOrderItemType.Labor,
                Description = request.Description.Trim(),
                Quantity = request.Quantity,
                UnitPrice = request.UnitPrice,
            });
            return Task.FromResult<IResult?>(null);
        });

    private static Task<IResult> RemoveItemAsync(Guid id, Guid itemId, AppDbContext db, CurrentUser currentUser) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            var item = await db.WorkOrderItems.SingleOrDefaultAsync(i =>
                i.Id == itemId && i.WorkOrderId == workOrder.Id && i.RemovedAt == null);
            if (item is null) return Problems.NotFound("Satır bulunamadı.");
            // Parça stoğa da dönmeli (yol haritası 4. adım).
            if (item.Type == WorkOrderItemType.Part) return Problems.Conflict("Parça satırı henüz kaldırılamıyor.");

            item.RemovedAt = DateTimeOffset.UtcNow;
            return null;
        });

    /// <summary>
    /// Açık bir iş emrini kilitleyip değiştirir ve son halini döner. Kilit (FOR UPDATE) sayesinde
    /// biri iş emrini kapatırken bir başkası aynı anda satır ekleyemez.
    /// </summary>
    private static async Task<IResult> ChangeOpenOrderAsync(
        Guid id, AppDbContext db, CurrentUser currentUser, Func<WorkOrder, Task<IResult?>> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var workOrder = await db.WorkOrders
            .FromSql($"SELECT * FROM work_orders WHERE id = {id} AND shop_id = {currentUser.ShopId} FOR UPDATE")
            .SingleOrDefaultAsync();
        if (workOrder is null) return WorkOrderNotFound();
        if (workOrder.Status is WorkOrderStatus.Delivered or WorkOrderStatus.Cancelled)
            return Problems.Conflict("Teslim veya iptal edilmiş iş emri değiştirilemez.");

        // Hata dönerse commit edilmez, transaction kapanırken geri alınır.
        if (await change(workOrder) is { } error) return error;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static Task<WorkOrderResponse?> ReadAsync(Guid id, AppDbContext db) =>
        db.WorkOrders.Where(w => w.Id == id).SelectResponse(db).SingleOrDefaultAsync();

    private static Task<bool> IsAssignableAsync(Guid userId, AppDbContext db) =>
        db.Users.AnyAsync(u => u.Id == userId && u.IsActive);

    private static IResult UserNotAssignable() => Problems.BadRequest("İş bu kullanıcıya verilemez.");
    private static IResult WorkOrderNotFound() => Problems.NotFound("İş emri bulunamadı.");
}
