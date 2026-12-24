using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Api.Auth;
using Api.Common;
using Api.Customers;
using Api.Data;
using Api.Data.Entities;
using Api.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace Api.Vehicles;

public record VehicleRequest(
    [Required] Guid? CustomerId,
    [Required, MaxLength(20)] string Plate,
    [MaxLength(50)] string? Brand,
    [MaxLength(50)] string? Model,
    [Range(1900, 2100)] int? Year);

public record VehicleResponse(Guid Id, Guid CustomerId, string Plate, string? Brand, string? Model, int? Year,
    DateOnly? NextServiceOn, int? NextServiceKm, DateOnly? ServiceRemindedOn);

public record VehicleHistoryResponse(VehicleResponse Vehicle, CustomerResponse Customer, List<WorkOrderResponse> WorkOrders);

public static class VehicleEndpoints
{
    public static void MapVehicleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/vehicles").WithTags("Araç");
        group.MapGet("/by-plate/{plate}", GetHistoryAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
    }

    /// <summary>"Bu araca geçen sefer ne yaptık?" sorusunun cevabı. En yeni iş emri başta.</summary>
    private static async Task<IResult> GetHistoryAsync(string plate, AppDbContext db)
    {
        var normalized = Vehicle.NormalizePlate(plate);
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(v => v.Plate == normalized);
        if (vehicle is null) return Problems.NotFound("Bu plaka kayıtlı değil.");

        var customer = await db.Customers
            .Where(c => c.Id == vehicle.CustomerId)
            .Select(c => new CustomerResponse(c.Id, c.FullName, c.Phone, c.Note))
            .SingleAsync();
        var workOrders = await db.WorkOrders
            .Where(w => w.VehicleId == vehicle.Id)
            .OrderByDescending(w => w.Number)
            .SelectResponse(db)
            .ToListAsync();

        return Results.Ok(new VehicleHistoryResponse(ToResponse(vehicle), customer, workOrders));
    }

    private static async Task<IResult> CreateAsync(VehicleRequest request, AppDbContext db, CurrentUser currentUser)
    {
        var vehicle = new Vehicle { ShopId = currentUser.ShopId!.Value, Plate = "" };
        db.Add(vehicle);
        return await SaveAsync(vehicle, request, db)
            ?? Results.Created($"/api/vehicles/by-plate/{vehicle.Plate}", ToResponse(vehicle));
    }

    /// <summary>Araç satıldıysa müşteri de buradan değişir. Eski iş emirleri eski müşteride kalır.</summary>
    private static async Task<IResult> UpdateAsync(Guid id, VehicleRequest request, AppDbContext db)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(v => v.Id == id);
        if (vehicle is null) return Problems.NotFound("Araç bulunamadı.");
        return await SaveAsync(vehicle, request, db) ?? Results.Ok(ToResponse(vehicle));
    }

    /// <summary>Sorun varsa hata yanıtını, yoksa null döner.</summary>
    private static async Task<IResult?> SaveAsync(Vehicle vehicle, VehicleRequest request, AppDbContext db)
    {
        var plate = Vehicle.NormalizePlate(request.Plate);
        if (!Regex.IsMatch(plate, Vehicle.TurkishPlatePattern))
            return Problems.BadRequest("Plaka geçerli değil. Örnek: 34 ABC 123");
        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId))
            return Problems.BadRequest("Müşteri bulunamadı.");

        vehicle.CustomerId = request.CustomerId!.Value;
        vehicle.Plate = plate;
        vehicle.Brand = request.Brand?.Trim();
        vehicle.Model = request.Model?.Trim();
        vehicle.Year = request.Year;

        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return Problems.Conflict("Bu plaka zaten kayıtlı.");
        }
    }

    internal static VehicleResponse ToResponse(Vehicle v) => new(
        v.Id, v.CustomerId, v.Plate, v.Brand, v.Model, v.Year, v.NextServiceOn, v.NextServiceKm, v.ServiceRemindedOn);
}
