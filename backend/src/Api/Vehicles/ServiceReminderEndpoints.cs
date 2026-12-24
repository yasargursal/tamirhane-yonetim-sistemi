using System.ComponentModel.DataAnnotations;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Vehicles;

/// <summary>Gün boşsa bakım planı kaldırılır.</summary>
public record NextServiceRequest(DateOnly? Date, [Range(1, 9_999_999)] int? Km);

public record RemindedRequest([Required] bool? Reminded);

/// <param name="LastOdometerKm">Aracın son gelişinde yazılan kilometre.</param>
/// <param name="AppointmentOn">Bugün veya sonrası için beklenen randevusu. Varsa müşteriyi aramaya gerek yoktur.</param>
public record ServiceReminderResponse(
    Guid VehicleId, string Plate, string? Brand, string? Model, string CustomerName, string? CustomerPhone,
    DateOnly NextServiceOn, int? NextServiceKm, int? LastOdometerKm, DateOnly? RemindedOn, DateOnly? AppointmentOn);

public static class ServiceReminderEndpoints
{
    /// <summary>Bakıma bu kadar gün kala araç listeye girer.</summary>
    private const int DaysAhead = 30;
    private const int MaxYearsAhead = 5;
    private const int MaxResults = 200;

    public static void MapServiceReminderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/service-reminders", ListAsync).WithTags("Bakım hatırlatma");
        var group = app.MapGroup("/api/vehicles/{id:guid}").WithTags("Bakım hatırlatma");
        group.MapPut("/next-service", UpdateAsync);
        group.MapPut("/service-reminder", MarkAsync);
    }

    /// <summary>
    /// Bakımı yaklaşan, geçen veya son gelişinde kilometresi dolmuş araçlar. Bakım günü en eski olan başta.
    /// Liste her okumada hesaplanır; arka planda çalışan bir göreve gerek yoktur.
    /// </summary>
    private static async Task<List<ServiceReminderResponse>> ListAsync(AppDbContext db, TimeProvider clock)
    {
        var today = TurkeyTime.Today(clock);
        var lastDay = today.AddDays(DaysAhead);
        return await db.Vehicles
            .Where(v => v.NextServiceOn != null)
            // Araç şu an dükkandaysa haber verilecek bir şey yok, bakım teslimde konuşulur.
            .Where(v => !db.WorkOrders.Any(w => w.VehicleId == v.Id
                && w.Status != WorkOrderStatus.Delivered && w.Status != WorkOrderStatus.Cancelled))
            .Select(v => new
            {
                Vehicle = v,
                LastOdometerKm = db.WorkOrders
                    .Where(w => w.VehicleId == v.Id && w.OdometerKm != null)
                    .OrderByDescending(w => w.Number)
                    .Select(w => w.OdometerKm)
                    .FirstOrDefault(),
            })
            .Where(x => x.Vehicle.NextServiceOn <= lastDay || x.LastOdometerKm >= x.Vehicle.NextServiceKm)
            .OrderBy(x => x.Vehicle.NextServiceOn).ThenBy(x => x.Vehicle.Plate)
            .Take(MaxResults)
            .Select(x => new ServiceReminderResponse(
                x.Vehicle.Id, x.Vehicle.Plate, x.Vehicle.Brand, x.Vehicle.Model,
                db.Customers.Single(c => c.Id == x.Vehicle.CustomerId).FullName,
                db.Customers.Single(c => c.Id == x.Vehicle.CustomerId).Phone,
                x.Vehicle.NextServiceOn!.Value, x.Vehicle.NextServiceKm, x.LastOdometerKm, x.Vehicle.ServiceRemindedOn,
                db.Appointments
                    .Where(a => a.VehicleId == x.Vehicle.Id && a.Status == AppointmentStatus.Expected && a.ScheduledOn >= today)
                    .Min(a => (DateOnly?)a.ScheduledOn)))
            .ToListAsync();
    }

    private static async Task<IResult> UpdateAsync(Guid id, NextServiceRequest request, AppDbContext db, TimeProvider clock)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(v => v.Id == id);
        if (vehicle is null) return Problems.NotFound("Araç bulunamadı.");
        if (SetNextService(vehicle, request, clock) is { } error) return error;
        await db.SaveChangesAsync();
        return Results.Ok(VehicleEndpoints.ToResponse(vehicle));
    }

    /// <summary>
    /// WhatsApp mesajının gönderilip gönderilmediği bilinemez, bu yüzden kullanıcı kendisi işaretler.
    /// Yanlış basılırsa geri alınabilir.
    /// </summary>
    private static async Task<IResult> MarkAsync(Guid id, RemindedRequest request, AppDbContext db, TimeProvider clock)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(v => v.Id == id);
        if (vehicle is null) return Problems.NotFound("Araç bulunamadı.");
        if (vehicle.NextServiceOn is null) return Problems.Conflict("Bu aracın bakım planı kaldırılmış.");
        vehicle.ServiceRemindedOn = request.Reminded!.Value ? TurkeyTime.Today(clock) : null;
        await db.SaveChangesAsync();
        return Results.Ok(VehicleEndpoints.ToResponse(vehicle));
    }

    /// <summary>Sorun varsa hata yanıtını, yoksa null döner. Teslimde de kullanılır, kaydetmek çağıranın işidir.</summary>
    internal static IResult? SetNextService(Vehicle vehicle, NextServiceRequest request, TimeProvider clock)
    {
        if (request.Date is null && request.Km is not null)
            return Problems.BadRequest("Kilometrenin yanında bir tarih de yaz. Hatırlatma tarihe göre yapılır.");
        if (request.Date == vehicle.NextServiceOn && request.Km == vehicle.NextServiceKm) return null;

        // Günü geçmiş planın yalnızca kilometresi düzeltilebilir, ama yeni gün geçmişte olamaz.
        var today = TurkeyTime.Today(clock);
        if (request.Date is { } date && date != vehicle.NextServiceOn && (date < today || date > today.AddYears(MaxYearsAhead)))
            return Problems.BadRequest($"Bakım tarihi bugün ile {MaxYearsAhead} yıl sonrası arasında olmalı.");

        vehicle.NextServiceOn = request.Date;
        vehicle.NextServiceKm = request.Km;
        vehicle.ServiceRemindedOn = null; // yeni plan için henüz haber verilmedi
        return null;
    }
}
