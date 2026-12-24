using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace Api.Appointments;

public record CreateAppointmentRequest(
    [Required] Guid? VehicleId,
    [Required] DateOnly? ScheduledOn,
    [Required] TimeOnly? ScheduledTime,
    [Required, MaxLength(1000)] string Complaint);

public record UpdateAppointmentRequest(
    [Required] DateOnly? ScheduledOn,
    [Required] TimeOnly? ScheduledTime,
    [Required, MaxLength(1000)] string Complaint);

public record CancelAppointmentRequest([MaxLength(500)] string? Reason);

public record AppointmentResponse(
    Guid Id, DateOnly ScheduledOn, TimeOnly ScheduledTime, AppointmentStatus Status, string Complaint, string? CancelReason,
    Guid? WorkOrderId, Guid VehicleId, string Plate, string? Brand, string? Model,
    Guid CustomerId, string CustomerName, string? CustomerPhone);

public static class AppointmentEndpoints
{
    private const int MaxDays = 31;

    public static void MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointments").WithTags("Randevu");
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPost("/{id:guid}/cancellation", CancelAsync);
        group.MapPost("/{id:guid}/work-order", OpenWorkOrderAsync);
    }

    /// <summary>
    /// Tarih verilmezse bugünün randevuları. İptal edilenler de gelir. Aynı saatte birden çok randevu olabilir,
    /// çünkü dükkanda birden çok usta çalışabilir; bunu engellemek yerine ekran uyarır.
    /// </summary>
    private static async Task<IResult> ListAsync(DateOnly? from, DateOnly? to, AppDbContext db, TimeProvider clock)
    {
        var first = from ?? TurkeyTime.Today(clock);
        var last = to ?? first;
        if (last < first || last.DayNumber - first.DayNumber >= MaxDays)
            return Problems.BadRequest($"Tarih aralığı 1 ile {MaxDays} gün arasında olmalı.");

        return Results.Ok(await Select(db.Appointments.Where(a => a.ScheduledOn >= first && a.ScheduledOn <= last), db).ToListAsync());
    }

    private static async Task<IResult> CreateAsync(
        CreateAppointmentRequest request, AppDbContext db, CurrentUser currentUser, TimeProvider clock)
    {
        if (!await db.Vehicles.AnyAsync(v => v.Id == request.VehicleId)) return Problems.BadRequest("Araç bulunamadı.");
        if (request.ScheduledOn < TurkeyTime.Today(clock)) return DayHasPassed();

        var appointment = new Appointment
        {
            ShopId = currentUser.ShopId!.Value,
            VehicleId = request.VehicleId!.Value,
            ScheduledOn = request.ScheduledOn!.Value,
            ScheduledTime = request.ScheduledTime!.Value,
            Status = AppointmentStatus.Expected,
            Complaint = request.Complaint.Trim(),
        };
        db.Add(appointment);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return SameDay();
        }
        return Results.Created($"/api/appointments/{appointment.Id}", await ReadAsync(appointment.Id, db));
    }

    private static Task<IResult> UpdateAsync(
        Guid id, UpdateAppointmentRequest request, AppDbContext db, CurrentUser currentUser, TimeProvider clock) =>
        ChangeExpectedAsync(id, db, currentUser, appointment =>
        {
            // Günü geçmiş randevunun notu düzeltilebilir, ama randevu geçmiş bir güne taşınamaz.
            if (request.ScheduledOn != appointment.ScheduledOn && request.ScheduledOn < TurkeyTime.Today(clock)) return DayHasPassed();

            appointment.ScheduledOn = request.ScheduledOn!.Value;
            appointment.ScheduledTime = request.ScheduledTime!.Value;
            appointment.Complaint = request.Complaint.Trim();
            return null;
        });

    /// <summary>Müşteri vazgeçti veya gelmedi. Kayıt silinmez.</summary>
    private static Task<IResult> CancelAsync(Guid id, CancelAppointmentRequest request, AppDbContext db, CurrentUser currentUser) =>
        ChangeExpectedAsync(id, db, currentUser, appointment =>
        {
            appointment.Status = AppointmentStatus.Cancelled;
            appointment.CancelReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            return null;
        });

    /// <summary>
    /// Araç geldi: iş emri açılır ve randevu ona bağlanır. İkisi tek transaction'dadır, biri olmadan diğeri kalmaz.
    /// Düğmeye iki kez basılırsa ikinci iş emri açılmaz, ilk açılan döner.
    /// </summary>
    private static async Task<IResult> OpenWorkOrderAsync(Guid id, AppDbContext db, CurrentUser currentUser)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var appointment = await LockAsync(id, db, currentUser);
        if (appointment is null) return AppointmentNotFound();
        if (appointment.WorkOrderId is { } existingId) return Results.Ok(await WorkOrderEndpoints.ReadAsync(existingId, db));
        if (appointment.Status != AppointmentStatus.Expected) return AlreadyClosed();

        var vehicle = await db.Vehicles.AsNoTracking().SingleAsync(v => v.Id == appointment.VehicleId);
        var workOrder = await WorkOrderEndpoints.AddNewAsync(vehicle, appointment.Complaint, db, currentUser);
        appointment.Status = AppointmentStatus.Arrived;
        appointment.WorkOrderId = workOrder.Id;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Created($"/api/work-orders/{workOrder.Id}", await WorkOrderEndpoints.ReadAsync(workOrder.Id, db));
    }

    /// <summary>Yalnızca beklenen randevu değişir. Araç geldiyse veya iptal edildiyse kayıt kilitlenir.</summary>
    private static async Task<IResult> ChangeExpectedAsync(
        Guid id, AppDbContext db, CurrentUser currentUser, Func<Appointment, IResult?> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var appointment = await LockAsync(id, db, currentUser);
        if (appointment is null) return AppointmentNotFound();
        if (appointment.Status != AppointmentStatus.Expected) return AlreadyClosed();
        if (change(appointment) is { } error) return error;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return SameDay();
        }
        await transaction.CommitAsync();
        return Results.Ok(await ReadAsync(id, db));
    }

    /// <summary>Satır kilitlenir: biri iptal ederken diğeri aynı randevudan iş emri açamaz.</summary>
    private static Task<Appointment?> LockAsync(Guid id, AppDbContext db, CurrentUser currentUser)
    {
        var shopId = currentUser.ShopId!.Value;
        return db.Appointments
            .FromSql($"SELECT * FROM appointments WHERE id = {id} AND shop_id = {shopId} FOR UPDATE")
            .SingleOrDefaultAsync();
    }

    private static Task<AppointmentResponse> ReadAsync(Guid id, AppDbContext db) =>
        Select(db.Appointments.Where(a => a.Id == id), db).SingleAsync();

    private static IQueryable<AppointmentResponse> Select(IQueryable<Appointment> appointments, AppDbContext db) =>
        from a in appointments
        join v in db.Vehicles on a.VehicleId equals v.Id
        join c in db.Customers on v.CustomerId equals c.Id
        orderby a.ScheduledOn, a.ScheduledTime, a.Id
        select new AppointmentResponse(
            a.Id, a.ScheduledOn, a.ScheduledTime, a.Status, a.Complaint, a.CancelReason,
            a.WorkOrderId, v.Id, v.Plate, v.Brand, v.Model, c.Id, c.FullName, c.Phone);

    private static IResult AppointmentNotFound() => Problems.NotFound("Randevu bulunamadı.");
    private static IResult AlreadyClosed() => Problems.Conflict("Araç geldiği veya randevu iptal edildiği için değiştirilemez.");
    private static IResult SameDay() => Problems.Conflict("Bu aracın o gün için zaten bir randevusu var.");
    private static IResult DayHasPassed() => Problems.BadRequest("Geçmiş bir güne randevu verilemez.");
}
