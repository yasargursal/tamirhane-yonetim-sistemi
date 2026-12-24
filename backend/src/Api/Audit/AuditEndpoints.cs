using System.Text.Json;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Audit;

public record AuditChangeResponse(string Field, JsonElement? Old, JsonElement? New);

/// <param name="Subject">Ekranda gösterilecek ad: müşteri adı, plaka, iş emri numarası veya parça adı.</param>
public record AuditEntryResponse(
    Guid Id, AuditAction Action, string Entity, Guid SubjectId, string Subject, List<AuditChangeResponse> Changes,
    string UserName, DateTimeOffset CreatedAt);

public static class AuditEndpoints
{
    private const int MaxResults = 100;

    // Alış fiyatı, borç ve telefon da göründüğü için yalnızca patrona açıktır.
    public static void MapAuditEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/audit-entries", ListAsync).WithTags("İşlem kaydı").RequireAuthorization(AuthSetup.OwnerOnly);

    /// <summary>
    /// En yeni başta. Sonraki sayfa için son satırın id'si before olarak gönderilir:
    /// id'ler uuid v7 olduğundan zamana göre sıralıdır.
    /// </summary>
    private static async Task<List<AuditEntryResponse>> ListAsync(
        string[]? entity, Guid? userId, DateOnly? from, DateOnly? to, Guid? before, int? limit, AppDbContext db)
    {
        var query = db.AuditEntries.AsNoTracking();
        if (entity is { Length: > 0 }) query = query.Where(a => entity.Contains(a.Entity));
        if (userId is not null) query = query.Where(a => a.UserId == userId);
        if (from is { } firstDay)
        {
            var start = TurkeyTime.StartOfDay(firstDay);
            query = query.Where(a => a.CreatedAt >= start);
        }
        if (to is { } lastDay && lastDay < DateOnly.MaxValue)
        {
            var end = TurkeyTime.StartOfDay(lastDay.AddDays(1)); // son gün de dahil
            query = query.Where(a => a.CreatedAt < end);
        }
        if (before is { } lastId) query = query.Where(a => a.Id < lastId);

        var entries = await query
            .OrderByDescending(a => a.Id)
            .Take(Math.Clamp(limit ?? MaxResults, 1, MaxResults))
            .ToListAsync();
        var changes = entries.ToDictionary(a => a.Id, a => a.Changes.Deserialize<List<AuditChangeResponse>>(JsonSerializerOptions.Web)!);

        // Adlar tek tek değil, sayfadaki bütün id'ler için tablo başına bir sorguyla okunur (N+1 sorgu olmasın).
        var ids = entries.SelectMany(a => new[] { a.SubjectId, a.UserId })
            .Concat(changes.Values.SelectMany(c => c).Where(IsReference).SelectMany(c => new[] { c.Old, c.New }).OfType<JsonElement>().Select(v => v.GetGuid()))
            .Distinct().ToList();
        var names = new Dictionary<Guid, string>();
        foreach (var x in await db.Customers.Where(c => ids.Contains(c.Id)).Select(c => new { c.Id, c.FullName }).ToListAsync()) names[x.Id] = x.FullName;
        foreach (var x in await db.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName }).ToListAsync()) names[x.Id] = x.FullName;
        foreach (var x in await db.Vehicles.Where(v => ids.Contains(v.Id)).Select(v => new { v.Id, v.Plate }).ToListAsync()) names[x.Id] = x.Plate;
        foreach (var x in await db.Parts.Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name }).ToListAsync()) names[x.Id] = x.Name;
        foreach (var x in await db.Suppliers.Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.Name }).ToListAsync()) names[x.Id] = x.Name;
        foreach (var x in await db.PurchaseOrders.Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, o.Number }).ToListAsync()) names[x.Id] = x.Number.ToString();
        foreach (var x in await db.WorkOrders.Where(w => ids.Contains(w.Id)).Select(w => new { w.Id, w.Number }).ToListAsync()) names[x.Id] = x.Number.ToString();

        return entries.Select(a => new AuditEntryResponse(
            a.Id, a.Action, a.Entity, a.SubjectId, names.GetValueOrDefault(a.SubjectId, ""),
            changes[a.Id].Select(c => IsReference(c) ? c with { Old = Name(c.Old), New = Name(c.New) } : c).ToList(),
            names.GetValueOrDefault(a.UserId, ""), a.CreatedAt)).ToList();

        JsonElement? Name(JsonElement? id) =>
            id is { } value ? JsonSerializer.SerializeToElement(names.GetValueOrDefault(value.GetGuid(), "")) : null;
    }

    /// <summary>Değeri başka bir kaydın id'si olan alanlar. Ekrana id değil ad gider.</summary>
    private static bool IsReference(AuditChangeResponse change) => change.Field is "customerId" or "assignedUserId" or "supplierId";
}
