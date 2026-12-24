using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class PurchaseOrderTests(ApiFixture api)
{
    [Fact]
    public async Task Low_part_becomes_a_need_until_it_is_ordered()
    {
        var client = await api.LoginAsync("kasiyer");
        var supplier = await CreateSupplierAsync(client);
        var part = await CreateLowPartAsync(client, onHand: 1.5m, minimum: 10);
        var need = await NeedAsync(client, part);
        Assert.Equal(9, need!.Value.GetProperty("suggestedQuantity").GetDecimal()); // 8,5 yukarı yuvarlanır
        Assert.Equal(JsonValueKind.Null, need.Value.GetProperty("supplierId").ValueKind);

        // Son alınan tedarikçi önerilir.
        await SendAsync(client, HttpMethod.Post, $"/api/parts/{part}/purchases", new { quantity = 1, supplierId = supplier });
        Assert.Equal(supplier, (await NeedAsync(client, part))!.Value.GetProperty("supplierId").GetGuid());

        var small = await CreateOrderAsync(client, supplier, (part, 3));
        need = await NeedAsync(client, part); // 2,5 var, 3 yolda, 10 olmalı
        Assert.Equal(3, need!.Value.GetProperty("onOrder").GetDecimal());
        Assert.Equal(5, need.Value.GetProperty("suggestedQuantity").GetDecimal());
        await CreateOrderAsync(client, supplier, (part, 5));
        Assert.Null(await NeedAsync(client, part));

        await SendAsync(client, HttpMethod.Post, $"{Url(small)}/cancellation", null);
        Assert.NotNull(await NeedAsync(client, part));
    }

    [Fact]
    public async Task Receiving_adds_stock_and_debt_once_even_with_concurrent_requests()
    {
        var owner = await api.LoginAsync("patron");
        var cashier = await api.LoginAsync("kasiyer");
        var supplier = await CreateSupplierAsync(owner);
        var (first, second) = (await CreatePartAsync(owner, 1), await CreatePartAsync(owner, 1));
        var order = await CreateOrderAsync(cashier, supplier, (first, 4), (second, 2));
        Assert.Equal(1, await StockAsync(owner, first)); // sipariş stoğu değiştirmez
        Assert.Equal(0, await BalanceAsync(owner, supplier));

        var body = Receipt(order, (first, 3, 10.5m), (second, 0, null)); // biri eksik, biri hiç gelmedi
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => cashier.PostAsJsonAsync($"{Url(order)}/receipt", body)));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        Assert.Equal(4, await StockAsync(owner, first));
        Assert.Equal(1, await StockAsync(owner, second));
        Assert.Equal(31.5m, await BalanceAsync(owner, supplier));
        Assert.Equal(10.5m, (await GetAsync(owner, $"/api/parts/{first}/cost")).GetProperty("purchasePrice").GetDecimal());

        var saved = await GetAsync(cashier, Url(order));
        Assert.Equal("received", saved.GetProperty("status").GetString());
        Assert.Equal(3, Item(saved, first).GetProperty("receivedQuantity").GetDecimal());
        Assert.Equal(JsonValueKind.Null, Item(saved, second).GetProperty("receivedQuantity").ValueKind);
        Assert.DoesNotContain("cost", saved.GetRawText(), StringComparison.OrdinalIgnoreCase); // kasiyer alış fiyatı görmez
        await SendAsync(cashier, HttpMethod.Post, $"{Url(order)}/cancellation", null, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Paid_receipt_leaves_no_debt_and_its_purchase_can_be_cancelled()
    {
        var owner = await api.LoginAsync("patron");
        var supplier = await CreateSupplierAsync(owner);
        var part = await CreatePartAsync(owner, 1);
        var order = await CreateOrderAsync(owner, supplier, (part, 2));
        await SendAsync(owner, HttpMethod.Post, $"{Url(order)}/receipt", Receipt(order, "cash", (part, 2, null)), HttpStatusCode.BadRequest); // fiyat yok
        await SendAsync(owner, HttpMethod.Post, $"{Url(order)}/receipt", Receipt(order, "cash", (part, 2, 50)));
        Assert.Equal(0, await BalanceAsync(owner, supplier));

        var purchase = (await GetAsync(owner, $"/api/suppliers/{supplier}/purchases"))[0].GetProperty("id").GetGuid();
        await SendAsync(owner, HttpMethod.Post, $"/api/parts/{part}/purchases/{purchase}/cancellation", new { note = "Yanlış" });
        Assert.True(Item(await GetAsync(owner, Url(order)), part).GetProperty("isCancelled").GetBoolean());
    }

    [Fact]
    public async Task Invalid_receipt_changes_nothing()
    {
        var owner = await api.LoginAsync("patron");
        var supplier = await CreateSupplierAsync(owner);
        var (first, second) = (await CreatePartAsync(owner, 1), await CreatePartAsync(owner, 1));
        var order = await CreateOrderAsync(owner, supplier, (first, 1), (second, 1));
        var other = await CreateOrderAsync(owner, supplier, (first, 1), (second, 1));
        foreach (var body in new[]
        {
            Receipt(order, (first, 1, 5)), // eksik satır
            Receipt(order, (first, 0, null), (second, 0, null)),
            Receipt(other, (first, 1, 5), (second, 1, 5)), // başka siparişin satırları
            Receipt(order, (first, 1, 5), (second, 99_999, 9_999_999)),
        })
            await SendAsync(owner, HttpMethod.Post, $"{Url(order)}/receipt", body, HttpStatusCode.BadRequest);

        Assert.Equal(1, await StockAsync(owner, first));
        Assert.Equal("open", (await GetAsync(owner, Url(order))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Same_form_creates_one_order_and_numbers_have_no_gaps()
    {
        var client = await api.LoginAsync("kasiyer");
        var supplier = await CreateSupplierAsync(client);
        var part = await CreatePartAsync(client, 1);
        var key = Guid.NewGuid();
        var body = Body(supplier, (part, 2));
        var first = await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", body, HttpStatusCode.Created, key);
        Assert.Equal(Url(first), Url(await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", body, HttpStatusCode.OK, key)));
        await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", Body(supplier, (part, 3)), HttpStatusCode.Conflict, key);
        await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", Body(supplier, (part, 1), (part, 2)), HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", Body(supplier), HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Post, "/api/purchase-orders", Body(supplier, (Guid.NewGuid(), 1)), HttpStatusCode.BadRequest);

        var orders = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CreateOrderAsync(client, supplier, (part, 1))));
        var start = first.GetProperty("number").GetInt32();
        Assert.Equal(Enumerable.Range(start + 1, 5), orders.Select(o => o.GetProperty("number").GetInt32()).Order());
    }

    [Fact]
    public async Task Ordering_and_buying_the_same_part_at_once_never_deadlocks()
    {
        var client = await api.LoginAsync("patron");
        var supplier = await CreateSupplierAsync(client);
        var part = await CreatePartAsync(client, 1);
        await Task.WhenAll(Enumerable.Range(0, 60).Select(i => i % 2 == 0
            ? CreateOrderAsync(client, supplier, (part, 1))
            : SendAsync(client, HttpMethod.Post, $"/api/parts/{part}/purchases", new { quantity = 1, unitCost = 1, supplierId = supplier })));
        Assert.Equal(31, await StockAsync(client, part));
        Assert.Equal(30, await BalanceAsync(client, supplier));
    }

    [Fact]
    public async Task List_can_show_only_open_orders_and_pages_by_number()
    {
        var client = await api.LoginAsync("kasiyer");
        var supplier = await CreateSupplierAsync(client);
        var part = await CreatePartAsync(client, 1);
        var older = await CreateOrderAsync(client, supplier, (part, 1));
        var newer = await CreateOrderAsync(client, supplier, (part, 1));
        await SendAsync(client, HttpMethod.Post, $"{Url(newer)}/cancellation", null);

        var (olderNo, newerNo) = (older.GetProperty("number").GetInt32(), newer.GetProperty("number").GetInt32());
        async Task<List<int>> NumbersAsync(string query) =>
            (await GetAsync(client, $"/api/purchase-orders?{query}")).EnumerateArray().Select(o => o.GetProperty("number").GetInt32()).ToList();
        Assert.Equal(olderNo, (await NumbersAsync($"open=true&before={newerNo + 1}"))[0]);
        Assert.Equal([newerNo], await NumbersAsync($"limit=1&before={newerNo + 1}"));
        Assert.Equal([olderNo], await NumbersAsync($"limit=1&before={newerNo}"));
    }

    [Fact]
    public async Task Supplier_with_open_order_cannot_be_removed()
    {
        var owner = await api.LoginAsync("patron");
        var supplier = await CreateSupplierAsync(owner);
        var order = await CreateOrderAsync(owner, supplier, (await CreatePartAsync(owner, 1), 1));
        await SendAsync(owner, HttpMethod.Put, $"/api/suppliers/{supplier}/active", new { isActive = false }, HttpStatusCode.Conflict);
        await SendAsync(owner, HttpMethod.Post, $"{Url(order)}/cancellation", null);
        await SendAsync(owner, HttpMethod.Put, $"/api/suppliers/{supplier}/active", new { isActive = false });
    }

    [Fact]
    public async Task Mechanic_and_other_shop_cannot_reach_orders()
    {
        var owner = await api.LoginAsync("patron");
        var part = await CreatePartAsync(owner, 1);
        var supplier = await CreateSupplierAsync(owner);
        var order = await CreateOrderAsync(owner, supplier, (part, 1));
        var mechanic = await api.LoginAsync("usta");
        foreach (var url in new[] { "/api/purchase-needs", "/api/purchase-orders", Url(order) })
            await SendAsync(mechanic, HttpMethod.Get, url, null, HttpStatusCode.Forbidden);

        var other = await api.LoginAsync("patron2");
        Assert.Equal(0, (await GetAsync(other, "/api/purchase-orders")).GetArrayLength());
        Assert.Equal(0, (await GetAsync(other, "/api/purchase-needs")).GetArrayLength());
        await SendAsync(other, HttpMethod.Get, Url(order), null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{Url(order)}/cancellation", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"{Url(order)}/receipt", Receipt(order, (part, 1, 1)), HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, "/api/purchase-orders", Body(supplier, (part, 1)), HttpStatusCode.BadRequest);
    }

    private static async Task<Guid> CreateSupplierAsync(HttpClient client) =>
        (await SendAsync(client, HttpMethod.Post, "/api/suppliers", new { name = $"Sipariş testi {Guid.NewGuid():N}" }, HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<Guid> CreateLowPartAsync(HttpClient client, decimal onHand, decimal minimum) =>
        (await SendAsync(client, HttpMethod.Post, "/api/parts",
            new { name = $"Azalan {Guid.NewGuid():N}", unit = "litre", salePrice = 1, minQuantity = minimum, initialQuantity = onHand },
            HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<JsonElement?> NeedAsync(HttpClient client, Guid part) =>
        (await GetAsync(client, "/api/purchase-needs")).EnumerateArray()
            .Where(n => n.GetProperty("partId").GetGuid() == part).Select(n => (JsonElement?)n).SingleOrDefault();

    private static object Body(Guid supplierId, params (Guid Part, decimal Quantity)[] items) =>
        new { supplierId, items = items.Select(i => new { partId = i.Part, quantity = i.Quantity }) };

    private static Task<JsonElement> CreateOrderAsync(HttpClient client, Guid supplier, params (Guid Part, decimal Quantity)[] items) =>
        SendAsync(client, HttpMethod.Post, "/api/purchase-orders", Body(supplier, items), HttpStatusCode.Created);

    private static object Receipt(JsonElement order, params (Guid Part, decimal Quantity, decimal? Cost)[] items) => Receipt(order, null, items);
    private static object Receipt(JsonElement order, string? paidWith, params (Guid Part, decimal Quantity, decimal? Cost)[] items) =>
        new { paidWith, items = items.Select(i => new { itemId = Item(order, i.Part).GetProperty("id").GetGuid(), quantity = i.Quantity, unitCost = i.Cost }) };

    private static JsonElement Item(JsonElement order, Guid part) =>
        order.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("partId").GetGuid() == part);
    private static string Url(JsonElement order) => $"/api/purchase-orders/{order.GetProperty("id").GetGuid()}";
    private static async Task<decimal> StockAsync(HttpClient client, Guid part) =>
        (await GetAsync(client, $"/api/parts/{part}")).GetProperty("quantityOnHand").GetDecimal();
    private static async Task<decimal> BalanceAsync(HttpClient client, Guid supplier) =>
        (await GetAsync(client, $"/api/suppliers/{supplier}/account")).GetProperty("balance").GetDecimal();
}
