using System.Net;
using System.Text.Json;
using Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class SupplierTests(ApiFixture api)
{
    [Fact]
    public async Task Purchase_appears_in_the_suppliers_history()
    {
        var owner = await api.LoginAsync("patron");
        var cashier = await api.LoginAsync("kasiyer");
        var supplier = await CreateAsync(cashier);
        var partId = await CreatePartAsync(owner, 1);
        await PurchaseAsync(cashier, partId, new { quantity = 2.5, unitCost = 10.33, supplierId = supplier });
        await PurchaseAsync(cashier, partId, new { quantity = 4, supplierId = supplier });
        await PurchaseAsync(cashier, partId, new { quantity = 9 }); // tedarikçisi yazılmamış

        var rows = await PurchasesAsync(owner, supplier);
        Assert.Equal([4m, 2.5m], rows.Select(r => r.GetProperty("quantity").GetDecimal()));
        Assert.Equal(JsonValueKind.Null, rows[0].GetProperty("total").ValueKind); // bilinmeyen fiyat sıfır sayılmaz
        Assert.Equal(25.83m, rows[1].GetProperty("total").GetDecimal());

        var next = await PurchasesAsync(owner, supplier, $"?limit=1&before={rows[0].GetProperty("id").GetGuid()}");
        Assert.Equal(2.5m, Assert.Single(next).GetProperty("quantity").GetDecimal());

        // Kasiyer hareketlerde firmayı görür, fiyatı görmez.
        var movement = (await GetAsync(cashier, $"/api/parts/{partId}/movements"))[1];
        Assert.StartsWith("Test firması", movement.GetProperty("supplierName").GetString());
        Assert.False(movement.TryGetProperty("unitCost", out _));
    }

    [Fact]
    public async Task Repeated_request_with_another_supplier_is_rejected()
    {
        var client = await api.LoginAsync("patron");
        var (first, second) = (await CreateAsync(client), await CreateAsync(client));
        var partId = await CreatePartAsync(client, 1);
        var key = Guid.NewGuid();
        await PurchaseAsync(client, partId, new { quantity = 3, supplierId = first }, key: key);
        await PurchaseAsync(client, partId, new { quantity = 3, supplierId = first }, key: key);
        await PurchaseAsync(client, partId, new { quantity = 3, supplierId = second }, HttpStatusCode.Conflict, key);
        Assert.Single(await PurchasesAsync(client, first));
    }

    [Fact]
    public async Task Removed_supplier_keeps_history_but_gets_no_new_purchase()
    {
        var owner = await api.LoginAsync("patron");
        var id = await CreateAsync(owner);
        var partId = await CreatePartAsync(owner, 1);
        await PurchaseAsync(owner, partId, new { quantity = 1, supplierId = id });
        await SendAsync(await api.LoginAsync("kasiyer"), HttpMethod.Put, $"/api/suppliers/{id}/active", new { isActive = false }, HttpStatusCode.Forbidden);
        await SendAsync(owner, HttpMethod.Put, $"/api/suppliers/{id}/active", new { isActive = false });

        await PurchaseAsync(owner, partId, new { quantity = 1, supplierId = id }, HttpStatusCode.BadRequest);
        Assert.Single(await PurchasesAsync(owner, id));
        Assert.DoesNotContain(id, await ListAsync(owner, ""));
        Assert.Contains(id, await ListAsync(owner, "?includeInactive=true"));
    }

    [Fact]
    public async Task Same_name_is_rejected_in_a_shop_but_allowed_in_another()
    {
        var client = await api.LoginAsync("patron");
        var name = $"Aynı ad {Guid.NewGuid():N}";
        await SendAsync(client, HttpMethod.Post, "/api/suppliers", new { name }, HttpStatusCode.Created);
        await SendAsync(client, HttpMethod.Post, "/api/suppliers", new { name = $" {name} " }, HttpStatusCode.Conflict);
        await SendAsync(await api.LoginAsync("patron2"), HttpMethod.Post, "/api/suppliers", new { name }, HttpStatusCode.Created);
    }

    [Fact]
    public async Task Roles_are_checked_by_the_api()
    {
        var id = await CreateAsync(await api.LoginAsync("patron"));
        var mechanic = await api.LoginAsync("usta");
        await SendAsync(mechanic, HttpMethod.Get, "/api/suppliers", null, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Post, "/api/suppliers", new { name = "Test" }, HttpStatusCode.Forbidden);
        await SendAsync(await api.LoginAsync("kasiyer"), HttpMethod.Get, $"/api/suppliers/{id}/purchases", null, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Other_shop_cannot_see_or_use_the_supplier()
    {
        var id = await CreateAsync(await api.LoginAsync("patron"));
        var other = await api.LoginAsync("patron2");
        Assert.DoesNotContain(id, await ListAsync(other, "?includeInactive=true"));
        foreach (var url in new[] { "", "/purchases" })
            await SendAsync(other, HttpMethod.Get, $"/api/suppliers/{id}{url}", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"/api/suppliers/{id}", new { name = "Ele geçirildi" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"/api/suppliers/{id}/active", new { isActive = false }, HttpStatusCode.NotFound);

        var otherPart = (await SendAsync(other, HttpMethod.Post, "/api/parts",
            new { name = $"Parça {Guid.NewGuid():N}", unit = "adet", salePrice = 1 }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
        await PurchaseAsync(other, otherPart, new { quantity = 1, supplierId = id }, HttpStatusCode.BadRequest);
        // Paylaşılan test veritabanında ikinci dükkanın parçası kalmasın (ShopIsolationTests boş bekler).
        await using var scope = api.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Parts.IgnoreQueryFilters().Where(p => p.Id == otherPart).ExecuteDeleteAsync();
    }

    private static async Task<Guid> CreateAsync(HttpClient client) =>
        (await SendAsync(client, HttpMethod.Post, "/api/suppliers",
            new { name = $"Test firması {Guid.NewGuid():N}", phone = "0500 000 00 08" }, HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static Task PurchaseAsync(HttpClient client, Guid partId, object body, HttpStatusCode expected = HttpStatusCode.OK, Guid? key = null) =>
        SendAsync(client, HttpMethod.Post, $"/api/parts/{partId}/purchases", body, expected, key);

    private static async Task<List<JsonElement>> PurchasesAsync(HttpClient client, Guid id, string query = "") =>
        (await GetAsync(client, $"/api/suppliers/{id}/purchases{query}")).EnumerateArray().ToList();

    private static async Task<List<Guid>> ListAsync(HttpClient client, string query) =>
        (await GetAsync(client, $"/api/suppliers{query}")).EnumerateArray().Select(s => s.GetProperty("id").GetGuid()).ToList();
}
