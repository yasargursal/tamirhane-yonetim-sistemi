using System.ComponentModel.DataAnnotations;
using Api.Accounts;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Parts;
using Api.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace Api.WorkOrders;

public record CreateWorkOrderRequest(
    [Required] Guid? VehicleId,
    [Required, MaxLength(1000)] string Complaint,
    [Range(0, 9_999_999)] int? OdometerKm,
    DateOnly? EstimatedDeliveryOn,
    Guid? AssignedUserId);

public record UpdateWorkOrderRequest(
    [Required, MaxLength(1000)] string Complaint,
    [MaxLength(1000)] string? Diagnosis,
    [Range(0, 9_999_999)] int? OdometerKm,
    DateOnly? EstimatedDeliveryOn,
    Guid? AssignedUserId);

public record ChangeStatusRequest([Required] WorkOrderStatus? Status);

public record AddLaborRequest(
    [Required, MaxLength(200)] string Description,
    [Range(0, 9_999_999), DecimalPlaces(2)] decimal UnitPrice,
    [Range(0.001, 9_999), DecimalPlaces(3)] decimal Quantity = 1);

public record AddPartRequest([Required] Guid? PartId, [Range(0.001, 9_999), DecimalPlaces(3)] decimal Quantity);

/// <summary>Ödeme boşsa tutarın tamamı veresiye kalır. Sonraki bakım boşsa aracın kayıtlı planı değişmez.</summary>
public record DeliverRequest(PaymentRequest? Payment, NextServiceRequest? NextService);

public record StatusChangeResponse(Guid Id, WorkOrderStatus NewStatus, string UserName, DateTimeOffset CreatedAt);

public record AssigneeResponse(Guid Id, string FullName, UserRole Role);

public static class WorkOrderEndpoints
{
    private const int MaxResults = 100;

    public static void MapWorkOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/work-orders").WithTags("İş emri");
        group.MapGet("/", ListAsync);
        group.MapGet("/assignees", ListAssigneesAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapGet("/{id:guid}/status-changes", ListStatusChangesAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPut("/{id:guid}/status", ChangeStatusAsync);
        group.MapPost("/{id:guid}/labor", AddLaborAsync);
        group.MapPost("/{id:guid}/parts", AddPartAsync);
        group.MapPost("/{id:guid}/delivery", DeliverAsync).RequireAuthorization(AuthSetup.CashierOrOwner);
        group.MapDelete("/{id:guid}/items/{itemId:guid}", RemoveItemAsync);
    }

    /// <summary>
    /// Örnek: ?status=waiting&amp;status=in_progress. Verilmeyen filtre uygulanmaz. En yeni başta gelir.
    /// Sonraki sayfa için son satırın numarası before olarak gönderilir. "İlk 30'u atla" denseydi,
    /// o sırada yeni iş emri açılınca satırlar kayar ve biri iki kez görünürdü.
    /// </summary>
    private static async Task<IResult> ListAsync(
        string[]? status, string? search, DateOnly? from, DateOnly? to, int? before, int? limit, AppDbContext db)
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

        if (!string.IsNullOrWhiteSpace(search))
        {
            var name = SearchText.Normalize(search);
            var plate = Vehicle.NormalizePlate(search);
            int? number = int.TryParse(search, out var parsed) ? parsed : null;
            workOrders = workOrders.Where(w =>
                w.Number == number
                || (plate != "" && db.Vehicles.Any(v => v.Id == w.VehicleId && v.Plate.Contains(plate)))
                || db.Customers.Any(c => c.Id == w.CustomerId
                    && c.FullName.Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLower().Contains(name)));
        }
        if (from is { } firstDay)
        {
            var start = TurkeyTime.StartOfDay(firstDay);
            workOrders = workOrders.Where(w => w.CreatedAt >= start);
        }
        if (to is { } lastDay && lastDay < DateOnly.MaxValue)
        {
            var end = TurkeyTime.StartOfDay(lastDay.AddDays(1)); // son gün de dahil
            workOrders = workOrders.Where(w => w.CreatedAt < end);
        }
        if (before is not null) workOrders = workOrders.Where(w => w.Number < before);

        return Results.Ok(await workOrders
            .OrderByDescending(w => w.Number)
            .Take(Math.Clamp(limit ?? MaxResults, 1, MaxResults))
            .SelectSummary(db)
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

    /// <summary>En son değişiklik başta.</summary>
    private static async Task<IResult> ListStatusChangesAsync(Guid id, AppDbContext db)
    {
        if (!await db.WorkOrders.AnyAsync(w => w.Id == id)) return WorkOrderNotFound();

        return Results.Ok(await db.WorkOrderStatusChanges
            .Where(c => c.WorkOrderId == id)
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Select(c => new StatusChangeResponse(
                c.Id, c.NewStatus, db.Users.Single(u => u.Id == c.UserId).FullName, c.CreatedAt))
            .ToListAsync());
    }

    private static async Task<IResult> CreateAsync(CreateWorkOrderRequest request, AppDbContext db, CurrentUser currentUser)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(v => v.Id == request.VehicleId);
        if (vehicle is null) return Problems.BadRequest("Araç bulunamadı.");
        if (request.AssignedUserId is { } userId && !await IsAssignableAsync(userId, db)) return UserNotAssignable();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var workOrder = await AddNewAsync(vehicle, request.Complaint, db, currentUser);
        workOrder.AssignedUserId = request.AssignedUserId;
        workOrder.OdometerKm = request.OdometerKm;
        workOrder.EstimatedDeliveryOn = request.EstimatedDeliveryOn;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Created($"/api/work-orders/{workOrder.Id}", await ReadAsync(workOrder.Id, db));
    }

    /// <summary>Numara verip iş emrini ekler. Açık bir transaction içinde çağrılır, kaydetmek çağıranın işidir.</summary>
    internal static async Task<WorkOrder> AddNewAsync(Vehicle vehicle, string complaint, AppDbContext db, CurrentUser currentUser)
    {
        // Artırma ve okuma tek sorguda. Aynı anda açılan ikinci iş emri, bu transaction bitene kadar bekler
        // ve bir sonraki numarayı alır. Kayıt başarısız olursa numara da geri alınır, sırada boşluk kalmaz.
        var numbers = await db.Database.SqlQuery<int>($"""
            UPDATE shops SET next_work_order_no = next_work_order_no + 1
            WHERE id = {vehicle.ShopId}
            RETURNING next_work_order_no - 1 AS "Value"
            """).ToListAsync();

        var workOrder = new WorkOrder
        {
            ShopId = vehicle.ShopId,
            Number = numbers.Single(),
            VehicleId = vehicle.Id,
            CustomerId = vehicle.CustomerId, // aracın bugünkü sahibi
            Status = WorkOrderStatus.Waiting,
            Complaint = complaint.Trim(),
        };
        db.Add(workOrder);
        db.Add(NewStatusChange(workOrder, null, currentUser));
        return workOrder;
    }

    private static Task<IResult> UpdateAsync(Guid id, UpdateWorkOrderRequest request, AppDbContext db, CurrentUser currentUser) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            // İşi yapan kişi sonradan ayrılmış olabilir; atama değişmiyorsa sorun sayılmaz.
            if (request.AssignedUserId is { } userId && userId != workOrder.AssignedUserId && !await IsAssignableAsync(userId, db))
                return UserNotAssignable();

            workOrder.Complaint = request.Complaint.Trim();
            workOrder.Diagnosis = string.IsNullOrWhiteSpace(request.Diagnosis) ? null : request.Diagnosis.Trim();
            workOrder.OdometerKm = request.OdometerKm;
            workOrder.EstimatedDeliveryOn = request.EstimatedDeliveryOn;
            workOrder.AssignedUserId = request.AssignedUserId;
            return null;
        });

    private static Task<IResult> ChangeStatusAsync(
        Guid id, ChangeStatusRequest request, AppDbContext db, CurrentUser currentUser, StockService stock) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            // Teslim borç kaydı da yazar, bu yüzden ayrı yetkisi ve endpoint'i var.
            if (request.Status == WorkOrderStatus.Delivered)
                return Problems.BadRequest("Teslim için teslim etme işlemini kullan.");

            if (request.Status == WorkOrderStatus.Cancelled)
            {
                // Satırlar kayıtta kalır, yalnızca parçalar stoğa döner. Hep aynı sırayla güncellenir ki
                // aynı anda iptal edilen iki iş emri birbirini beklerken kilitlenmesin (deadlock).
                var parts = await db.WorkOrderItems
                    .Where(i => i.WorkOrderId == id && i.Type == WorkOrderItemType.Part && i.RemovedAt == null)
                    .OrderBy(i => i.PartId)
                    .ToListAsync();
                foreach (var item in parts) await stock.ReturnAsync(item);
            }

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

    private static Task<IResult> AddPartAsync(
        Guid id, AddPartRequest request, AppDbContext db, CurrentUser currentUser, StockService stock) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            var part = await db.Parts.AsNoTracking().SingleOrDefaultAsync(p => p.Id == request.PartId && p.IsActive);
            if (part is null) return Problems.BadRequest("Parça bulunamadı.");

            var item = new WorkOrderItem
            {
                ShopId = workOrder.ShopId,
                WorkOrderId = workOrder.Id,
                Type = WorkOrderItemType.Part,
                PartId = part.Id,
                Description = part.Name,
                Quantity = request.Quantity,
                UnitPrice = part.SalePrice,
                UnitCost = part.PurchasePrice,
            };
            db.Add(item);
            return await stock.TryChangeAsync(part.Id, -request.Quantity, StockMovementReason.WorkOrder, item.Id) is not null
                ? null
                : Problems.Conflict($"Stok yetersiz: {part.Name}");
        });

    /// <summary>Teslim, borç ve varsa ödeme tek transaction'dadır: ya hepsi kaydolur ya hiçbiri.</summary>
    private static Task<IResult> DeliverAsync(
        Guid id, DeliverRequest request, AppDbContext db, CurrentUser currentUser, TimeProvider clock) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            if (workOrder.Status != WorkOrderStatus.Ready)
                return Problems.Conflict("Yalnızca hazır durumundaki iş emri teslim edilebilir.");

            var items = await db.WorkOrderItems.AsNoTracking()
                .Where(i => i.WorkOrderId == id && i.RemovedAt == null)
                .ToListAsync();
            var total = items.Sum(i => WorkOrderItem.CalculateTotal(i.Quantity, i.UnitPrice));
            if (request.Payment is { } p && p.Amount > total)
                return Problems.BadRequest("Ödeme iş emrinin tutarından fazla olamaz.");
            if (request.NextService is { } nextService)
            {
                var vehicle = await db.Vehicles.SingleAsync(v => v.Id == workOrder.VehicleId);
                if (ServiceReminderEndpoints.SetNextService(vehicle, nextService, clock) is { } error) return error;
            }

            workOrder.Status = WorkOrderStatus.Delivered;
            workOrder.DeliveredAt = DateTimeOffset.UtcNow;

            // Garanti kapsamındaki iş gibi ücretsiz işlerde borç oluşmaz.
            if (total > 0) db.Add(NewTransaction(AccountTransactionType.Charge, total));
            if (request.Payment is { } payment)
            {
                var entry = NewTransaction(AccountTransactionType.Payment, -payment.Amount);
                entry.PaymentMethod = payment.Method;
                entry.Note = payment.Note?.Trim();
                db.Add(entry);
            }
            return null;

            AccountTransaction NewTransaction(AccountTransactionType type, decimal amount) => new()
            {
                ShopId = workOrder.ShopId,
                CustomerId = workOrder.CustomerId,
                WorkOrderId = workOrder.Id,
                UserId = currentUser.Id!.Value,
                Type = type,
                Amount = amount,
            };
        });

    private static Task<IResult> RemoveItemAsync(
        Guid id, Guid itemId, AppDbContext db, CurrentUser currentUser, StockService stock) =>
        ChangeOpenOrderAsync(id, db, currentUser, async workOrder =>
        {
            var item = await db.WorkOrderItems.SingleOrDefaultAsync(i =>
                i.Id == itemId && i.WorkOrderId == workOrder.Id && i.RemovedAt == null);
            if (item is null) return Problems.NotFound("Satır bulunamadı.");

            item.RemovedAt = DateTimeOffset.UtcNow;
            if (item.Type == WorkOrderItemType.Part) await stock.ReturnAsync(item);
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

        var oldStatus = workOrder.Status;

        // Hata dönerse commit edilmez, transaction kapanırken geri alınır.
        if (await change(workOrder) is { } error) return error;

        // Durum hangi işlemle değişirse değişsin (teslim ve iptal dahil) geçmişe buradan yazılır.
        if (workOrder.Status != oldStatus) db.Add(NewStatusChange(workOrder, oldStatus, currentUser));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    private static WorkOrderStatusChange NewStatusChange(WorkOrder workOrder, WorkOrderStatus? oldStatus, CurrentUser currentUser) => new()
    {
        ShopId = workOrder.ShopId,
        WorkOrderId = workOrder.Id,
        OldStatus = oldStatus,
        NewStatus = workOrder.Status,
        UserId = currentUser.Id!.Value,
    };

    internal static Task<WorkOrderResponse?> ReadAsync(Guid id, AppDbContext db) =>
        db.WorkOrders.Where(w => w.Id == id).SelectResponse(db).SingleOrDefaultAsync();

    private static Task<bool> IsAssignableAsync(Guid userId, AppDbContext db) =>
        db.Users.AnyAsync(u => u.Id == userId && u.IsActive);

    private static IResult UserNotAssignable() => Problems.BadRequest("İş bu kullanıcıya verilemez.");
    private static IResult WorkOrderNotFound() => Problems.NotFound("İş emri bulunamadı.");
}
