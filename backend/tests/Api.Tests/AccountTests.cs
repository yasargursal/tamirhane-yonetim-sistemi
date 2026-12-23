using System.Net;
using System.Net.Http.Json;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class AccountTests(ApiFixture api)
{
    [Fact]
    public async Task Delivery_with_partial_payment_leaves_the_rest_as_debt()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 1000);

        var order = await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = 400, method = "cash" } });
        Assert.Equal("delivered", order.GetProperty("status").GetString());
        await AssertBalanceAsync(client, customerId, 600);

        var debtors = await GetAsync(client, "/api/debtors");
        Assert.Contains(debtors.EnumerateArray(), d =>
            d.GetProperty("customerId").GetGuid() == customerId && d.GetProperty("balance").GetDecimal() == 600);

        await SendAsync(client, HttpMethod.Post, $"/api/customers/{customerId}/payments", new { amount = 600, method = "card" });
        await AssertBalanceAsync(client, customerId, 0);
        debtors = await GetAsync(client, "/api/debtors");
        Assert.DoesNotContain(debtors.EnumerateArray(), d => d.GetProperty("customerId").GetGuid() == customerId);
    }

    [Fact]
    public async Task Delivering_twice_at_the_same_time_charges_once()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 750);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsJsonAsync($"{url}/delivery", new { })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        await AssertBalanceAsync(client, customerId, 750);
    }

    [Fact]
    public async Task Concurrent_payments_cannot_exceed_the_debt()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 1000);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            PayAsync(client, customerId, 600, Guid.NewGuid())));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        await AssertBalanceAsync(client, customerId, 400);
    }

    [Fact]
    public async Task Same_payment_sent_many_times_is_recorded_once()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 1000);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });

        var key = Guid.NewGuid();
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PayAsync(client, customerId, 200, key)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        await AssertBalanceAsync(client, customerId, 800);

        // Aynı tutarda ama yeni formdan gelen ödeme ayrı bir ödemedir.
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, customerId, 200, Guid.NewGuid())).StatusCode);
        await AssertBalanceAsync(client, customerId, 600);
    }

    [Fact]
    public async Task Repeating_the_payment_that_closed_the_debt_succeeds()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 1000);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });

        var key = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, customerId, 1000, key)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, customerId, 1000, key)).StatusCode);
        await AssertBalanceAsync(client, customerId, 0);
    }

    [Fact]
    public async Task Cancelled_payment_restores_the_debt_once_and_leaves_the_summary()
    {
        var owner = await api.LoginAsync("patron");
        var (url, customerId) = await CreateReadyOrderAsync(owner, 1000);
        await SendAsync(owner, HttpMethod.Post, $"{url}/delivery", new { });
        var before = await CollectedTodayAsync(owner);

        await PayAsync(owner, customerId, 100, Guid.NewGuid());
        var account = await SendAsync(owner, HttpMethod.Post, $"/api/customers/{customerId}/payments", new { amount = 600, method = "card" });
        Assert.Equal(before + 700, await CollectedTodayAsync(owner));
        var payment = account.GetProperty("transactions").EnumerateArray().Single(t => t.GetProperty("amount").GetDecimal() == -600);
        var cancelUrl = $"/api/customers/{customerId}/payments/{payment.GetProperty("id").GetGuid()}/cancellation";

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => owner.PostAsJsonAsync(cancelUrl, new { note = "Yanlış müşteri" })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        await AssertBalanceAsync(owner, customerId, 900);
        Assert.Equal(before + 100, await CollectedTodayAsync(owner));

        var transactions = (await GetAsync(owner, $"/api/customers/{customerId}/account")).GetProperty("transactions").EnumerateArray().ToList();
        Assert.Single(transactions, t => t.GetProperty("type").GetString() == "cancellation");
        Assert.Equal(-600, Assert.Single(transactions, t => t.GetProperty("isCancelled").GetBoolean()).GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task Only_own_payments_can_be_cancelled_and_only_by_the_owner()
    {
        var owner = await api.LoginAsync("patron");
        var (url, customerId) = await CreateReadyOrderAsync(owner, 1000);
        await SendAsync(owner, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = 400, method = "cash" } });
        var transactions = (await GetAsync(owner, $"/api/customers/{customerId}/account")).GetProperty("transactions").EnumerateArray().ToList();
        string CancelUrl(string type, Guid customer) =>
            $"/api/customers/{customer}/payments/{transactions.Single(t => t.GetProperty("type").GetString() == type).GetProperty("id").GetGuid()}/cancellation";
        var body = new { note = "Test" };

        await SendAsync(await api.LoginAsync("kasiyer"), HttpMethod.Post, CancelUrl("payment", customerId), body, HttpStatusCode.Forbidden);
        await SendAsync(await api.LoginAsync("patron2"), HttpMethod.Post, CancelUrl("payment", customerId), body, HttpStatusCode.NotFound);
        await SendAsync(owner, HttpMethod.Post, CancelUrl("payment", await CreateCustomerAsync(owner, "Başka Müşteri")), body, HttpStatusCode.NotFound);
        await SendAsync(owner, HttpMethod.Post, CancelUrl("charge", customerId), body, HttpStatusCode.NotFound);
        await SendAsync(owner, HttpMethod.Post, CancelUrl("payment", customerId), new { note = "" }, HttpStatusCode.BadRequest);
        await AssertBalanceAsync(owner, customerId, 600);

        // Teslimde alınan ödeme de iptal edilebilir.
        await SendAsync(owner, HttpMethod.Post, CancelUrl("payment", customerId), body);
        await AssertBalanceAsync(owner, customerId, 1000);
    }

    private static async Task<decimal> CollectedTodayAsync(HttpClient client) =>
        (await GetAsync(client, "/api/collections")).GetProperty("today").GetProperty("total").GetDecimal();

    [Fact]
    public async Task Used_key_with_another_amount_or_without_key_is_rejected()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 1000);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });

        var key = Guid.NewGuid();
        await PayAsync(client, customerId, 200, key);
        Assert.Equal(HttpStatusCode.Conflict, (await PayAsync(client, customerId, 300, key)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PayAsync(client, customerId, 300, null)).StatusCode);
        await AssertBalanceAsync(client, customerId, 800);
    }

    private static async Task<HttpResponseMessage> PayAsync(HttpClient client, Guid customerId, decimal amount, Guid? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/customers/{customerId}/payments")
        {
            Content = JsonContent.Create(new { amount, method = "cash" }),
        };
        if (key is not null) request.Headers.Add("Idempotency-Key", key.ToString());
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Rejected_delivery_changes_nothing()
    {
        var client = await api.LoginAsync("kasiyer");
        var (notReady, _) = await CreateWorkOrderAsync(client);
        await SendAsync(client, HttpMethod.Post, $"{notReady}/delivery", new { }, HttpStatusCode.Conflict);

        var (url, customerId) = await CreateReadyOrderAsync(client, 100);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = 100.01m, method = "cash" } }, HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = 50 } }, HttpStatusCode.BadRequest); // yöntem yok
        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { payment = new { amount = -50, method = "cash" } }, HttpStatusCode.BadRequest);

        Assert.Equal("ready", (await GetAsync(client, url)).GetProperty("status").GetString());
        await AssertBalanceAsync(client, customerId, 0);
    }

    [Fact]
    public async Task Free_order_can_be_delivered_without_debt()
    {
        var client = await api.LoginAsync("kasiyer");
        var (url, customerId) = await CreateReadyOrderAsync(client, 0);

        await SendAsync(client, HttpMethod.Post, $"{url}/delivery", new { });

        Assert.Equal(0, (await GetAsync(client, $"/api/customers/{customerId}/account")).GetProperty("transactions").GetArrayLength());
    }

    [Fact]
    public async Task Only_owner_can_correct_an_account()
    {
        var owner = await api.LoginAsync("patron");
        var customerId = await CreateCustomerAsync(owner, "Eski Borçlu");
        var url = $"/api/customers/{customerId}/corrections";

        await SendAsync(await api.LoginAsync("kasiyer"), HttpMethod.Post, url, new { amount = 500, note = "X" }, HttpStatusCode.Forbidden);
        await SendAsync(owner, HttpMethod.Post, url, new { amount = 500, note = "Defterden aktarılan borç" });
        await SendAsync(owner, HttpMethod.Post, url, new { amount = -100, note = "İndirim" });
        await SendAsync(owner, HttpMethod.Post, url, new { amount = 0, note = "Boş" }, HttpStatusCode.BadRequest);

        await AssertBalanceAsync(owner, customerId, 400);
    }

    [Fact]
    public async Task Account_shows_contact_and_history()
    {
        var client = await api.LoginAsync("kasiyer");
        var debtors = await GetAsync(client, "/api/debtors");
        var ali = debtors.EnumerateArray().Single(d => d.GetProperty("fullName").GetString() == "Ali Örnek");

        var account = await GetAsync(client, $"/api/customers/{ali.GetProperty("customerId").GetGuid()}/account");

        Assert.Equal("0500 000 00 01", account.GetProperty("phone").GetString());
        Assert.Equal(900m, account.GetProperty("balance").GetDecimal());
        Assert.All(account.GetProperty("transactions").EnumerateArray(), t => Assert.Equal(1, t.GetProperty("workOrderNumber").GetInt32()));
    }

    [Fact]
    public async Task Mechanic_cannot_deliver_or_see_money()
    {
        var owner = await api.LoginAsync("patron");
        var (url, customerId) = await CreateReadyOrderAsync(owner, 100);

        var mechanic = await api.LoginAsync("usta");
        await SendAsync(mechanic, HttpMethod.Post, $"{url}/delivery", new { }, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Get, "/api/debtors", null, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Get, $"/api/customers/{customerId}/account", null, HttpStatusCode.Forbidden);
        await SendAsync(mechanic, HttpMethod.Post, $"/api/customers/{customerId}/payments", new { amount = 1, method = "cash" }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Other_shops_accounts_are_unreachable()
    {
        var owner = await api.LoginAsync("patron");
        var (url, customerId) = await CreateReadyOrderAsync(owner, 100);
        var other = await api.LoginAsync("patron2");

        await SendAsync(other, HttpMethod.Post, $"{url}/delivery", new { }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Get, $"/api/customers/{customerId}/account", null, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"/api/customers/{customerId}/payments", new { amount = 1, method = "cash" }, HttpStatusCode.NotFound);
        await SendAsync(other, HttpMethod.Post, $"/api/customers/{customerId}/corrections", new { amount = 1, note = "X" }, HttpStatusCode.NotFound);
        Assert.Equal(0, (await GetAsync(other, "/api/debtors")).GetArrayLength());
    }

    private static async Task AssertBalanceAsync(HttpClient client, Guid customerId, decimal expected) =>
        Assert.Equal(expected, (await GetAsync(client, $"/api/customers/{customerId}/account")).GetProperty("balance").GetDecimal());
}
