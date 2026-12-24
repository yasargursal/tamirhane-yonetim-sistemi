using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class SupplierAccountTests(ApiFixture api)
{
    [Fact]
    public async Task Unpaid_purchase_adds_debt_and_paid_one_does_not()
    {
        var owner = await api.LoginAsync("patron");
        var cashier = await api.LoginAsync("kasiyer");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(cashier, part, new { quantity = 2.5, unitCost = 10.33, supplierId = supplier }); // 25,825 → 25,83
        await BuyAsync(cashier, part, new { quantity = 1, unitCost = 40, supplierId = supplier, paidWith = "cash" });
        await BuyAsync(cashier, part, new { quantity = 1, supplierId = supplier }); // fiyatı bilinmiyor, borç yazılamaz
        await BuyAsync(cashier, part, new { quantity = 1, unitCost = 0, supplierId = supplier }); // bedelsiz

        var account = await AccountAsync(owner, supplier);
        Assert.Equal(25.83m, Balance(account));
        Assert.Equal(["payment", "purchase", "purchase"], account.GetProperty("transactions").EnumerateArray()
            .Select(t => t.GetProperty("type").GetString()).Order());
        await BuyAsync(cashier, part, new { quantity = 1, unitCost = 5, paidWith = "cash" }, HttpStatusCode.BadRequest);
        await BuyAsync(cashier, part, new { quantity = 1, supplierId = supplier, paidWith = "cash" }, HttpStatusCode.BadRequest);
        await BuyAsync(cashier, part, new { quantity = 99_999, unitCost = 9_999_999, supplierId = supplier }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Same_purchase_sent_twice_adds_debt_once()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        var key = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            BuyAsync(owner, part, new { quantity = 1, unitCost = 50, supplierId = supplier }, key: key)));
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 50, supplierId = supplier, paidWith = "card" }, HttpStatusCode.Conflict, key);
        Assert.Equal(50, Balance(await AccountAsync(owner, supplier)));
    }

    [Fact]
    public async Task Concurrent_payments_cannot_exceed_the_debt()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 100, supplierId = supplier });

        var statuses = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/suppliers/{supplier}/payments")
            { Content = JsonContent.Create(new { amount = 60, method = "cash" }) };
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            return (await owner.SendAsync(request)).StatusCode;
        }));

        Assert.Single(statuses, HttpStatusCode.OK);
        Assert.Equal(40, Balance(await AccountAsync(owner, supplier)));
    }

    [Fact]
    public async Task Cancelled_payment_brings_the_debt_back_once()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 100, supplierId = supplier });
        var url = $"/api/suppliers/{supplier}";
        var account = await SendAsync(owner, HttpMethod.Post, $"{url}/payments", new { amount = 30, method = "transfer" });
        Assert.Equal(70, Balance(account));
        var payment = account.GetProperty("transactions")[0].GetProperty("id").GetGuid();

        for (var i = 0; i < 2; i++)
            account = await SendAsync(owner, HttpMethod.Post, $"{url}/payments/{payment}/cancellation", new { note = "Yanlış" });
        Assert.Equal(100, Balance(account));
        Assert.Equal(3, account.GetProperty("transactions").GetArrayLength());

        Assert.Equal(85, Balance(await SendAsync(owner, HttpMethod.Post, $"{url}/corrections", new { amount = -15, note = "İskonto" })));
        await SendAsync(owner, HttpMethod.Post, $"{url}/corrections", new { amount = 0, note = "Boş" }, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("cash")]
    public async Task Cancelled_purchase_reverses_stock_and_account(string? paidWith)
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 3, unitCost = 20, supplierId = supplier, paidWith });
        var movement = (await GetAsync(owner, $"/api/suppliers/{supplier}/purchases"))[0].GetProperty("id").GetGuid();
        var url = $"/api/parts/{part}/purchases/{movement}/cancellation";

        await SendAsync(await api.LoginAsync("kasiyer"), HttpMethod.Post, url, new { note = "Yanlış" }, HttpStatusCode.Forbidden);
        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => SendAsync(owner, HttpMethod.Post, url, new { note = "Yanlış firma" })));

        Assert.Equal(1, (await GetAsync(owner, $"/api/parts/{part}")).GetProperty("quantityOnHand").GetDecimal());
        Assert.Equal(0, Balance(await AccountAsync(owner, supplier)));
        Assert.True((await GetAsync(owner, $"/api/suppliers/{supplier}/purchases"))[0].GetProperty("isCancelled").GetBoolean());
    }

    [Fact]
    public async Task Purchase_cannot_be_cancelled_after_its_parts_are_used()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 3, unitCost = 20, supplierId = supplier });
        var movement = (await GetAsync(owner, $"/api/suppliers/{supplier}/purchases"))[0].GetProperty("id").GetGuid();
        var (order, _) = await CreateWorkOrderAsync(owner);
        await SendAsync(owner, HttpMethod.Post, $"{order}/parts", new { partId = part, quantity = 2 });

        await SendAsync(owner, HttpMethod.Post, $"/api/parts/{part}/purchases/{movement}/cancellation", new { note = "Yanlış" }, HttpStatusCode.Conflict);
        Assert.Equal(60, Balance(await AccountAsync(owner, supplier))); // hiçbir şey yarım kalmadı
    }

    [Fact]
    public async Task Supplier_with_open_account_cannot_be_removed()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 10, supplierId = supplier });
        await SendAsync(owner, HttpMethod.Put, $"/api/suppliers/{supplier}/active", new { isActive = false }, HttpStatusCode.Conflict);
        Assert.Contains((await GetAsync(owner, "/api/suppliers/balances")).EnumerateArray(), b => b.GetProperty("supplierId").GetGuid() == supplier);
        await SendAsync(owner, HttpMethod.Post, $"/api/suppliers/{supplier}/payments", new { amount = 10, method = "cash" });
        await SendAsync(owner, HttpMethod.Put, $"/api/suppliers/{supplier}/active", new { isActive = false });
        Assert.DoesNotContain((await GetAsync(owner, "/api/suppliers/balances")).EnumerateArray(), b => b.GetProperty("supplierId").GetGuid() == supplier);
    }

    [Fact]
    public async Task Account_is_only_for_the_owner_of_the_same_shop()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 10, supplierId = supplier });
        foreach (var (username, expected) in new[] { ("kasiyer", HttpStatusCode.Forbidden), ("usta", HttpStatusCode.Forbidden), ("patron2", HttpStatusCode.NotFound) })
        {
            var client = await api.LoginAsync(username);
            await SendAsync(client, HttpMethod.Get, $"/api/suppliers/{supplier}/account", null, expected);
            await SendAsync(client, HttpMethod.Post, $"/api/suppliers/{supplier}/payments", new { amount = 1, method = "cash" }, expected);
            await SendAsync(client, HttpMethod.Post, $"/api/suppliers/{supplier}/corrections", new { amount = 1, note = "x" }, expected);
        }
        Assert.Equal(0, (await GetAsync(await api.LoginAsync("patron2"), "/api/suppliers/balances")).GetArrayLength());
    }

    [Fact]
    public async Task Audit_log_shows_each_action_once()
    {
        var owner = await api.LoginAsync("patron");
        var (supplier, part) = await CreateAsync(owner);
        await BuyAsync(owner, part, new { quantity = 1, unitCost = 10, supplierId = supplier });
        var movement = (await GetAsync(owner, $"/api/suppliers/{supplier}/purchases"))[0].GetProperty("id").GetGuid();
        await SendAsync(owner, HttpMethod.Post, $"/api/suppliers/{supplier}/payments", new { amount = 4, method = "cash" });
        await SendAsync(owner, HttpMethod.Post, $"/api/parts/{part}/purchases/{movement}/cancellation", new { note = "Yanlış" });

        var entries = (await GetAsync(owner, "/api/audit-entries")).EnumerateArray().ToList();
        string[] For(Guid id) => entries.Where(e => e.GetProperty("subjectId").GetGuid() == id).Select(e => e.GetProperty("entity").GetString()!).ToArray();
        Assert.Equal(["supplier_transaction", "supplier"], For(supplier)); // yalnızca ödeme ve ilk kayıt
        Assert.Equal(3, For(part).Count(e => e == "stock_movement")); // ilk stok, alım, iptal
        Assert.Equal(-4, Balance(await AccountAsync(owner, supplier))); // verilen para tedarikçiden alacaktır
    }

    private static async Task<(Guid Supplier, Guid Part)> CreateAsync(HttpClient owner)
    {
        var supplier = await SendAsync(owner, HttpMethod.Post, "/api/suppliers", new { name = $"Hesap testi {Guid.NewGuid():N}" }, HttpStatusCode.Created);
        return (supplier.GetProperty("id").GetGuid(), await CreatePartAsync(owner, 1));
    }

    private static Task BuyAsync(HttpClient client, Guid part, object body, HttpStatusCode expected = HttpStatusCode.OK, Guid? key = null) =>
        SendAsync(client, HttpMethod.Post, $"/api/parts/{part}/purchases", body, expected, key);

    private static Task<JsonElement> AccountAsync(HttpClient client, Guid supplier) => GetAsync(client, $"/api/suppliers/{supplier}/account");
    private static decimal Balance(JsonElement account) => account.GetProperty("balance").GetDecimal();
}
