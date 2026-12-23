using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Customers;

public record CustomerRequest(
    [Required, MaxLength(100)] string FullName,
    [MaxLength(30)] string? Phone,
    [MaxLength(1000)] string? Note);

public record CustomerResponse(Guid Id, string FullName, string? Phone, string? Note);
public record CustomerVehicle(Guid Id, string Plate, string? Brand, string? Model, int? Year);
public record CustomerDetailResponse(Guid Id, string FullName, string? Phone, string? Note, List<CustomerVehicle> Vehicles);

public static class CustomerEndpoints
{
    private const int MaxResults = 50;

    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers");
        group.MapGet("/", SearchAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
    }

    private static Task<List<CustomerResponse>> SearchAsync(string? search, AppDbContext db)
    {
        var customers = db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            // Türkçede I/ı ve İ/i ayrı harflerdir. Aramada hepsi "i" sayılır, "ışıl" yazınca "IŞIL" bulunur.
            var name = search.Trim().Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLowerInvariant();
            var phone = search.Replace(" ", "");
            customers = customers.Where(c =>
                c.FullName.Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLower().Contains(name)
                || c.Phone!.Replace(" ", "").Contains(phone));
        }

        return customers
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Take(MaxResults)
            .Select(c => new CustomerResponse(c.Id, c.FullName, c.Phone, c.Note))
            .ToListAsync();
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db)
    {
        var customer = await db.Customers
            .Where(c => c.Id == id)
            .Select(c => new CustomerDetailResponse(c.Id, c.FullName, c.Phone, c.Note,
                db.Vehicles
                    .Where(v => v.CustomerId == c.Id)
                    .OrderBy(v => v.Plate)
                    .Select(v => new CustomerVehicle(v.Id, v.Plate, v.Brand, v.Model, v.Year))
                    .ToList()))
            .SingleOrDefaultAsync();
        return customer is null ? CustomerNotFound() : Results.Ok(customer);
    }

    private static async Task<IResult> CreateAsync(CustomerRequest request, AppDbContext db, CurrentUser currentUser)
    {
        var customer = new Customer { ShopId = currentUser.ShopId!.Value, FullName = "" };
        Apply(request, customer);
        db.Add(customer);
        await db.SaveChangesAsync();
        return Results.Created($"/api/customers/{customer.Id}", ToResponse(customer));
    }

    private static async Task<IResult> UpdateAsync(Guid id, CustomerRequest request, AppDbContext db)
    {
        var customer = await db.Customers.SingleOrDefaultAsync(c => c.Id == id);
        if (customer is null) return CustomerNotFound();

        Apply(request, customer);
        await db.SaveChangesAsync();
        return Results.Ok(ToResponse(customer));
    }

    private static void Apply(CustomerRequest request, Customer customer)
    {
        customer.FullName = request.FullName.Trim();
        customer.Phone = request.Phone?.Trim();
        customer.Note = request.Note?.Trim();
    }

    private static CustomerResponse ToResponse(Customer c) => new(c.Id, c.FullName, c.Phone, c.Note);
    private static IResult CustomerNotFound() => Problems.NotFound("Müşteri bulunamadı.");
}
