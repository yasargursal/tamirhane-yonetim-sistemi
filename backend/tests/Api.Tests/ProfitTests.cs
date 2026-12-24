using System.Net;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class ProfitTests(ApiFixture api)
{
    [Fact]
    public async Task Profit_uses_the_cost_at_the_time_the_part_was_added()
    {
        var owner = await api.LoginAsync("patron");
        var before = await MonthAsync(owner);
        var partId = await CreateAsync(owner, salePrice: 100, purchasePrice: 60);
        var (url, _) = await CreateWorkOrderAsync(owner);
        await SendAsync(owner, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 2.5 });

        // Yeni alım pahalı: eski satır değişmez, yeni satır yeni fiyatı alır.
        await SendAsync(owner, HttpMethod.Post, $"/api/parts/{partId}/purchases", new { quantity = 1, unitCost = 80 });
        await SendAsync(owner, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 1 });
        await SendAsync(owner, HttpMethod.Post, $"{url}/labor", new { description = "İşçilik", unitPrice = 500 });
        var removed = await SendAsync(owner, HttpMethod.Post, $"{url}/labor", new { description = "Vazgeçildi", unitPrice = 999 });
        var removedId = removed.GetProperty("items").EnumerateArray().Last().GetProperty("id").GetGuid();
        await SendAsync(owner, HttpMethod.Delete, $"{url}/items/{removedId}", null);

        // Satış 350, alış 2,5 x 60 + 80 = 230, işçilik 500.
        AssertTotals(await GetAsync(owner, $"{url}/profit"), sales: 350, cost: 230, labor: 500, unknown: 0);
        Assert.Equal(before, await MonthAsync(owner)); // teslim edilmeden aya yazılmaz

        await SendAsync(owner, HttpMethod.Put, $"{url}/status", new { status = "ready" });
        await SendAsync(owner, HttpMethod.Post, $"{url}/delivery", new { });
        Assert.Equal(before + 620, await MonthAsync(owner));
    }

    [Fact]
    public async Task Part_without_cost_is_reported_instead_of_counted_as_profit()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(owner, quantity: 5, salePrice: 100);
        var (url, _) = await CreateWorkOrderAsync(owner);
        await SendAsync(owner, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 1 });

        var profit = await GetAsync(owner, $"{url}/profit");
        AssertTotals(profit, sales: 0, cost: 0, labor: 0, unknown: 100);

        var empty = await CreateWorkOrderAsync(owner);
        AssertTotals(await GetAsync(owner, $"{empty.Url}/profit"), 0, 0, 0, 0);
    }

    [Fact]
    public async Task Cost_changes_with_purchases_and_by_the_owner()
    {
        var owner = await api.LoginAsync("patron");
        var cashier = await api.LoginAsync("kasiyer");
        var partId = await CreateAsync(cashier, salePrice: 100, purchasePrice: 60); // kasiyer yazabilir, okuyamaz
        Assert.Equal(60, await CostAsync(owner, partId));

        // Fiyat yazılmadan yapılan giriş eldeki fiyatı silmez.
        await SendAsync(cashier, HttpMethod.Post, $"/api/parts/{partId}/purchases", new { quantity = 1 });
        Assert.Equal(60, await CostAsync(owner, partId));

        var key = Guid.NewGuid();
        await SendAsync(cashier, HttpMethod.Post, $"/api/parts/{partId}/purchases", new { quantity = 1, unitCost = 70 }, key: key);
        await SendAsync(cashier, HttpMethod.Post, $"/api/parts/{partId}/purchases", new { quantity = 1, unitCost = 75 }, HttpStatusCode.Conflict, key);
        Assert.Equal(70, await CostAsync(owner, partId));

        await SendAsync(owner, HttpMethod.Put, $"/api/parts/{partId}/cost", new { purchasePrice = 65.5 });
        Assert.Equal(65.5m, await CostAsync(owner, partId));
        await SendAsync(owner, HttpMethod.Put, $"/api/parts/{partId}/cost", new { purchasePrice = -1 }, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("usta")]
    [InlineData("kasiyer")]
    public async Task Only_the_owner_can_see_costs_and_profit(string username)
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreateAsync(owner, salePrice: 100, purchasePrice: 61.37m);
        var (url, _) = await CreateWorkOrderAsync(owner);
        await SendAsync(owner, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 1 });
        var client = await api.LoginAsync(username);

        foreach (var path in new[] { "/api/profit", $"{url}/profit", $"/api/parts/{partId}/cost" })
            await SendAsync(client, HttpMethod.Get, path, null, HttpStatusCode.Forbidden);
        await SendAsync(client, HttpMethod.Put, $"/api/parts/{partId}/cost", new { purchasePrice = 1 }, HttpStatusCode.Forbidden);

        // Alış fiyatı, herkese açık yanıtlara da sızmamalı.
        var open = new List<string> { $"/api/parts/{partId}", "/api/parts", url };
        if (username == "kasiyer") open.Add($"/api/parts/{partId}/movements");
        foreach (var path in open)
            Assert.DoesNotContain("61.37", (await GetAsync(client, path)).GetRawText());
    }

    [Fact]
    public async Task Other_shop_cannot_reach_costs()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreateAsync(owner, salePrice: 100, purchasePrice: 60);
        var (url, _) = await CreateWorkOrderAsync(owner);
        var other = await api.LoginAsync("patron2");

        await SendAsync(other, HttpMethod.Get, $"/api/parts/{partId}/cost", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"/api/parts/{partId}/cost", new { purchasePrice = 1 }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Get, $"{url}/profit", null, HttpStatusCode.NotFound);
        Assert.Equal(0, await MonthAsync(other));
    }

    private static async Task<Guid> CreateAsync(HttpClient client, decimal salePrice, decimal purchasePrice) =>
        (await SendAsync(client, HttpMethod.Post, "/api/parts",
            new { name = $"Kâr testi {Guid.NewGuid():N}", unit = "adet", salePrice, purchasePrice, initialQuantity = 10 },
            HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<decimal> CostAsync(HttpClient client, Guid partId) =>
        (await GetAsync(client, $"/api/parts/{partId}/cost")).GetProperty("purchasePrice").GetDecimal();

    private static async Task<decimal> MonthAsync(HttpClient client) =>
        (await GetAsync(client, "/api/profit")).GetProperty("month").GetProperty("total").GetDecimal();

    private static void AssertTotals(JsonElement totals, decimal sales, decimal cost, decimal labor, decimal unknown)
    {
        Assert.Equal(sales, totals.GetProperty("partSales").GetDecimal());
        Assert.Equal(cost, totals.GetProperty("partCost").GetDecimal());
        Assert.Equal(labor, totals.GetProperty("labor").GetDecimal());
        Assert.Equal(unknown, totals.GetProperty("unknownCostSales").GetDecimal());
        Assert.Equal(sales - cost + labor, totals.GetProperty("total").GetDecimal());
    }
}
