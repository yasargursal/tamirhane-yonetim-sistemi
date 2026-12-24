using System.Net;
using System.Text.Json;
using Api.Data;
using Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class AuditTests(ApiFixture api)
{
    [Fact]
    public async Task Edit_records_who_changed_what()
    {
        var owner = await api.LoginAsync("patron");
        var mechanic = await api.LoginAsync("usta");
        var id = await CreateCustomerAsync(mechanic, "Kayıt Deneme");
        var update = new { fullName = "Kayıt Deneme", phone = "0500 000 00 09" };
        await SendAsync(mechanic, HttpMethod.Put, $"/api/customers/{id}", update);
        await SendAsync(mechanic, HttpMethod.Put, $"/api/customers/{id}", update); // değişen bir şey yok

        var entries = await ForSubjectAsync(owner, id);
        Assert.Equal(["updated", "created"], entries.Select(Action));
        Assert.All(entries, e => Assert.Equal("Demo Usta", e.GetProperty("userName").GetString()));
        Assert.Equal("Kayıt Deneme", entries[0].GetProperty("subject").GetString());
        var change = Assert.Single(entries[0].GetProperty("changes").EnumerateArray());
        Assert.Equal("phone", change.GetProperty("field").GetString());
        Assert.Equal(JsonValueKind.Null, change.GetProperty("old").ValueKind);
        Assert.Equal("0500 000 00 09", change.GetProperty("new").GetString());
    }

    [Fact]
    public async Task Rejected_change_leaves_no_entry()
    {
        var owner = await api.LoginAsync("patron");
        var (vehicleId, _, customerId) = await CreateVehicleAsync(owner);
        await SendAsync(owner, HttpMethod.Put, $"/api/vehicles/{vehicleId}", new { customerId, plate = "34ABC123" }, HttpStatusCode.Conflict);

        Assert.Equal("created", Action(Assert.Single(await ForSubjectAsync(owner, vehicleId))));
    }

    [Fact]
    public async Task New_vehicle_owner_is_shown_by_name()
    {
        var owner = await api.LoginAsync("patron");
        var (vehicleId, plate, _) = await CreateVehicleAsync(owner);
        var buyer = await CreateCustomerAsync(owner, "Yeni Sahip");
        await SendAsync(owner, HttpMethod.Put, $"/api/vehicles/{vehicleId}", new { customerId = buyer, plate, brand = "Test" });

        var change = Assert.Single((await ForSubjectAsync(owner, vehicleId))[0].GetProperty("changes").EnumerateArray());
        Assert.Equal("Test Müşterisi", change.GetProperty("old").GetString());
        Assert.Equal("Yeni Sahip", change.GetProperty("new").GetString());
    }

    [Fact]
    public async Task Work_order_is_followed_from_opening_to_payment()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(owner, quantity: 5);
        var (url, customerId) = await CreateWorkOrderAsync(owner);
        var orderId = Guid.Parse(url.Split('/').Last());
        var order = await SendAsync(owner, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 2 });
        await SendAsync(owner, HttpMethod.Delete, $"{url}/items/{order.GetProperty("items")[0].GetProperty("id").GetGuid()}", null);
        await SendAsync(owner, HttpMethod.Post, $"{url}/labor", new { description = "İşçilik", unitPrice = 100 });
        await SendAsync(owner, HttpMethod.Put, $"{url}/status", new { status = "ready" });
        await SendAsync(owner, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = 40, method = "cash" } });

        Assert.Equal(
            ["work_order updated", "work_order updated", "work_order_item created", "work_order_item removed", "work_order_item created", "work_order created"],
            (await ForSubjectAsync(owner, orderId)).Select(e => $"{Entity(e)} {Action(e)}"));
        // Teslimin borcu ayrıca yazılmaz, ödeme yazılır.
        Assert.Equal(["account_transaction created", "customer created"],
            (await ForSubjectAsync(owner, customerId)).Select(e => $"{Entity(e)} {Action(e)}"));
        // Parçanın iş emrinde kullanılması ve iadesi yukarıda var, stokta yalnızca ilk giriş görünür.
        Assert.Equal(["part created", "stock_movement created"],
            (await ForSubjectAsync(owner, partId)).Select(e => $"{Entity(e)} {Action(e)}").Order());
    }

    [Fact]
    public async Task Password_change_is_recorded_without_the_password()
    {
        var owner = await api.LoginAsync("patron");
        var user = await SendAsync(owner, HttpMethod.Post, "/api/users",
            new { fullName = "Şifre Deneme", username = $"kayit-{Guid.NewGuid():N}", password = "ilk-sifre-1", role = "mechanic" }, HttpStatusCode.Created);
        var id = user.GetProperty("id").GetGuid();
        await SendAsync(owner, HttpMethod.Patch, $"/api/users/{id}", new { password = "yeni-sifre-2" });

        var entries = await ForSubjectAsync(owner, id);
        Assert.Equal("password", Assert.Single(entries[0].GetProperty("changes").EnumerateArray()).GetProperty("field").GetString());

        await using var scope = api.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = await db.Users.IgnoreQueryFilters().Where(u => u.Id == id).Select(u => u.PasswordHash).SingleAsync();
        var stored = await db.AuditEntries.IgnoreQueryFilters().Where(a => a.EntityId == id).ToListAsync();
        Assert.Equal(2, stored.Count);
        foreach (var text in stored.Select(a => a.Changes.GetRawText()))
        {
            Assert.DoesNotContain("ilk-sifre-1", text);
            Assert.DoesNotContain("yeni-sifre-2", text);
            Assert.DoesNotContain(hash[..20], text);
            Assert.DoesNotContain("hash", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Only_the_owner_of_the_same_shop_can_read()
    {
        foreach (var username in new[] { "usta", "kasiyer" })
            await SendAsync(await api.LoginAsync(username), HttpMethod.Get, "/api/audit-entries", null, HttpStatusCode.Forbidden);

        var owner = await api.LoginAsync("patron");
        var id = await CreateCustomerAsync(owner, "Gizli Kayıt");
        Assert.Single(await ForSubjectAsync(owner, id));
        Assert.Empty(await ForSubjectAsync(await api.LoginAsync("patron2"), id));
    }

    [Fact]
    public async Task List_is_filtered_and_paged_without_gaps()
    {
        var owner = await api.LoginAsync("patron");
        var mechanic = await api.LoginAsync("usta");
        var mechanicId = (await GetAsync(mechanic, "/api/auth/me")).GetProperty("id").GetGuid();
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++) ids.Add(await CreateCustomerAsync(mechanic, $"Sayfa {i}"));
        await CreatePartAsync(owner, quantity: 1);
        var filter = $"/api/audit-entries?entity=customer&userId={mechanicId}&limit=2";

        var seen = new List<Guid>();
        string? before = null;
        for (var page = 0; page < 3; page++)
        {
            var rows = (await GetAsync(owner, filter + (before is null ? "" : $"&before={before}"))).EnumerateArray().ToList();
            seen.AddRange(rows.Select(r => r.GetProperty("subjectId").GetGuid()));
            before = rows[^1].GetProperty("id").GetString();
        }
        Assert.Equal(Enumerable.Reverse(ids), seen.Take(5));

        Assert.Empty((await GetAsync(owner, filter + "&to=2020-01-01")).EnumerateArray());
        Assert.NotEmpty((await GetAsync(owner, filter + "&from=2020-01-01")).EnumerateArray());
    }

    // Yeni bir tablo veya alan eklenip işlem kaydında unutulursa bu test düşer.
    [Fact]
    public async Task Every_field_is_logged_or_deliberately_skipped()
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        var model = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;
        string[] common = [nameof(ShopEntity.Id), nameof(ShopEntity.ShopId), nameof(ShopEntity.CreatedAt)];

        foreach (var type in model.GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(ShopEntity))))
        {
            if (AuditLog.RuleFor(type.ClrType) is not { } rule) continue;
            Assert.Equal(
                type.GetProperties().Select(p => p.Name).Except(common).Order(),
                rule.Fields.Concat(rule.Skipped).Order());
        }
    }

    private static async Task<List<JsonElement>> ForSubjectAsync(HttpClient client, Guid subjectId) =>
        (await GetAsync(client, "/api/audit-entries")).EnumerateArray()
            .Where(e => e.GetProperty("subjectId").GetGuid() == subjectId).ToList();

    private static string Action(JsonElement e) => e.GetProperty("action").GetString()!;
    private static string Entity(JsonElement e) => e.GetProperty("entity").GetString()!;
}
