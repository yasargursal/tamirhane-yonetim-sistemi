using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class StockTests(ApiFixture api)
{
    /// <summary>Yol haritasının 4. adımı: son parçayı aynı anda isteyenlerden yalnızca biri alır.</summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(5, 20)]
    public async Task Concurrent_requests_cannot_oversell(int stock, int requests)
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, stock);
        var orders = new List<string>();
        for (var i = 0; i < requests; i++) orders.Add((await CreateWorkOrderAsync(client)).Url);

        var statuses = await Task.WhenAll(orders.Select(async url =>
            (await client.PostAsJsonAsync($"{url}/parts", new { partId, quantity = 1 })).StatusCode));

        Assert.Equal(stock, statuses.Count(s => s == HttpStatusCode.OK));
        Assert.Equal(requests - stock, statuses.Count(s => s == HttpStatusCode.Conflict));
        await AssertStockAsync(client, partId, 0);
    }

    [Fact]
    public async Task Adding_and_removing_a_part_moves_stock_and_keeps_history()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(owner, 10, salePrice: 400);
        var mechanic = await api.LoginAsync("usta");
        var (url, _) = await CreateWorkOrderAsync(mechanic);

        var order = await SendAsync(mechanic, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 4.5m });
        Assert.Equal(1800m, order.GetProperty("total").GetDecimal());
        await AssertStockAsync(owner, partId, 5.5m);

        var itemUrl = $"{url}/items/{order.GetProperty("items")[0].GetProperty("id").GetGuid()}";
        order = await SendAsync(mechanic, HttpMethod.Delete, itemUrl, null);
        Assert.Equal(0m, order.GetProperty("total").GetDecimal());
        await SendAsync(mechanic, HttpMethod.Delete, itemUrl, null, HttpStatusCode.NotFound); // ikinci kez iade edilmez
        await AssertStockAsync(owner, partId, 10);

        var reasons = (await GetAsync(owner, $"/api/parts/{partId}/movements")).EnumerateArray()
            .Select(m => m.GetProperty("reason").GetString());
        Assert.Equal(["return", "work_order", "purchase"], reasons);
    }

    [Fact]
    public async Task Rejected_part_leaves_no_trace()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 1);
        var (url, _) = await CreateWorkOrderAsync(client);

        await SendAsync(client, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 2 }, HttpStatusCode.Conflict);

        Assert.Equal(0, (await GetAsync(client, url)).GetProperty("items").GetArrayLength());
        await AssertStockAsync(client, partId, 1);
    }

    [Fact]
    public async Task Cancelling_returns_only_parts_still_on_the_order()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 10);
        var (url, _) = await CreateWorkOrderAsync(client);
        var order = await SendAsync(client, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 3 });
        await SendAsync(client, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 2 });
        await SendAsync(client, HttpMethod.Delete, $"{url}/items/{order.GetProperty("items")[0].GetProperty("id").GetGuid()}", null);

        await SendAsync(client, HttpMethod.Put, $"{url}/status", new { status = "cancelled" });

        await AssertStockAsync(client, partId, 10);
    }

    [Fact]
    public async Task Cancelling_while_adding_parts_never_loses_stock()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 50);
        var (url, _) = await CreateWorkOrderAsync(client);

        var adding = Enumerable.Range(0, 10).Select(_ => client.PostAsJsonAsync($"{url}/parts", new { partId, quantity = 1 })).ToList();
        var cancel = client.PutAsJsonAsync($"{url}/status", new { status = "cancelled" });
        var responses = await Task.WhenAll(adding.Append(cancel));

        Assert.All(responses, r => Assert.True(r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict));
        Assert.Equal(HttpStatusCode.OK, (await cancel).StatusCode);
        await AssertStockAsync(client, partId, 50);
    }

    [Fact]
    public async Task Price_change_does_not_affect_existing_order()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 5, salePrice: 100);
        var (url, _) = await CreateWorkOrderAsync(client);
        await SendAsync(client, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 1 });

        await SendAsync(client, HttpMethod.Put, $"/api/parts/{partId}",
            new { name = "Yeni ad", unit = "adet", salePrice = 999, minQuantity = 0, isActive = false });

        Assert.Equal(100m, (await GetAsync(client, url)).GetProperty("total").GetDecimal());
        // Kapatılan parça yeni işe eklenemez.
        await SendAsync(client, HttpMethod.Post, $"{url}/parts", new { partId, quantity = 1 }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Purchase_and_correction_change_stock_but_never_below_zero()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 2);
        var url = $"/api/parts/{partId}";

        await SendAsync(client, HttpMethod.Post, $"{url}/purchases", new { quantity = 3 });
        await SendAsync(client, HttpMethod.Post, $"{url}/corrections", new { quantityChange = -1, note = "Sayım farkı" });
        await AssertStockAsync(client, partId, 4);

        await SendAsync(client, HttpMethod.Post, $"{url}/corrections", new { quantityChange = -5, note = "Fazla" }, HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Post, $"{url}/corrections", new { quantityChange = -1 }, HttpStatusCode.BadRequest); // açıklama zorunlu
        await SendAsync(client, HttpMethod.Post, $"{url}/purchases", new { quantity = -1 }, HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Post, $"{url}/purchases", new { quantity = 0.0015m }, HttpStatusCode.BadRequest);
        await AssertStockAsync(client, partId, 4);
    }

    [Fact]
    public async Task Same_stock_entry_sent_many_times_is_recorded_once()
    {
        var client = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(client, 2);
        var purchases = $"/api/parts/{partId}/purchases";
        var corrections = $"/api/parts/{partId}/corrections";

        var key = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            SendAsync(client, HttpMethod.Post, purchases, new { quantity = 10 }, key: key)));
        await AssertStockAsync(client, partId, 12);

        // Stoğu sıfırlayan düzeltme tekrarlanınca "sıfırın altına düşemez" hatası değil, başarılı yanıt alır.
        var correctionKey = Guid.NewGuid();
        var correction = new { quantityChange = -12, note = "Kayıp" };
        await SendAsync(client, HttpMethod.Post, corrections, correction, key: correctionKey);
        await SendAsync(client, HttpMethod.Post, corrections, correction, key: correctionKey);
        await AssertStockAsync(client, partId, 0);

        await SendAsync(client, HttpMethod.Post, purchases, new { quantity = 11 }, HttpStatusCode.Conflict, key);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(purchases, new { quantity = 1 })).StatusCode);
        await SendAsync(client, HttpMethod.Post, purchases, new { quantity = 10 }); // yeni form, yeni giriş
        await AssertStockAsync(client, partId, 10);
    }

    [Fact]
    public async Task Low_stock_list_shows_only_parts_below_minimum()
    {
        var parts = (await GetAsync(await api.LoginAsync("usta"), "/api/parts?low=true")).EnumerateArray().ToList();

        Assert.Contains(parts, p => p.GetProperty("code").GetString() == "BLT-001");
        Assert.DoesNotContain(parts, p => p.GetProperty("code").GetString() == "YAG-530");
    }

    [Fact]
    public async Task Stock_permissions_follow_roles()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(owner, 5);
        var url = $"/api/parts/{partId}";
        var update = new { name = "X", unit = "adet", salePrice = 1, minQuantity = 0, isActive = true };
        var correction = new { quantityChange = 1, note = "X" };

        var mechanic = await api.LoginAsync("usta");
        Assert.Equal(5, (await GetAsync(mechanic, url)).GetProperty("quantityOnHand").GetDecimal());
        await SendAsync(mechanic, HttpMethod.Get, $"{url}/movements", null, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Post, "/api/parts", new { name = "X", unit = "adet", salePrice = 1 }, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Post, $"{url}/purchases", new { quantity = 1 }, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Put, url, update, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Post, $"{url}/corrections", correction, HttpStatusCode.Forbidden);

        var cashier = await api.LoginAsync("kasiyer");
        await SendAsync(cashier, HttpMethod.Post, $"{url}/purchases", new { quantity = 1 });
        await SendAsync(cashier, HttpMethod.Put, url, update, HttpStatusCode.Forbidden);
        await SendAsync(cashier, HttpMethod.Post, $"{url}/corrections", correction, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Other_shops_parts_are_unreachable()
    {
        var owner = await api.LoginAsync("patron");
        var partId = await CreatePartAsync(owner, 5);
        var (orderUrl, _) = await CreateWorkOrderAsync(owner);
        var other = await api.LoginAsync("patron2");

        Assert.Equal(0, (await GetAsync(other, "/api/parts?includeInactive=true")).GetArrayLength());
        await SendAsync(other, HttpMethod.Get, $"/api/parts/{partId}", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Get, $"/api/parts/{partId}/movements", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"/api/parts/{partId}/purchases", new { quantity = 1 }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"/api/parts/{partId}/corrections", new { quantityChange = -1, note = "X" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Put, $"/api/parts/{partId}",
            new { name = "X", unit = "adet", salePrice = 1, minQuantity = 0, isActive = true }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{orderUrl}/parts", new { partId, quantity = 1 }, HttpStatusCode.NotFound);
        await AssertStockAsync(owner, partId, 5);
    }

    /// <summary>Eldeki miktar hem beklenen değere hem de hareketlerin toplamına eşit olmalı.</summary>
    private static async Task AssertStockAsync(HttpClient client, Guid partId, decimal expected)
    {
        var parts = await client.GetFromJsonAsync<JsonElement[]>("/api/parts?includeInactive=true");
        var onHand = parts!.Single(p => p.GetProperty("id").GetGuid() == partId).GetProperty("quantityOnHand").GetDecimal();
        var movements = await GetAsync(client, $"/api/parts/{partId}/movements");

        Assert.Equal(expected, onHand);
        Assert.Equal(expected, movements.EnumerateArray().Sum(m => m.GetProperty("quantityChange").GetDecimal()));
    }
}
