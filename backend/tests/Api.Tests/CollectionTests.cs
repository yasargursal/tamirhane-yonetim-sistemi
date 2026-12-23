using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class CollectionTests(ApiFixture api)
{
    // Türkiye'de 1 Mayıs 00:30, UTC'de hâlâ 30 Nisan. Diğer testlerin ödemeleri çok daha eski kalır.
    private static readonly DateTimeOffset Now = new(2050, 4, 30, 21, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Day_and_month_start_at_midnight_in_Turkey()
    {
        await AddAsync("patron",
            (Now.AddMinutes(-31), PaymentMethod.Cash, -1000), // 30 Nisan 23:59
            (Now.AddMinutes(-30), PaymentMethod.Cash, -200),  // 1 Mayıs 00:00
            (Now.AddMinutes(-10), PaymentMethod.Card, -50.25m),
            (Now.AddMinutes(-5), null, -300));                // düzeltme, kasaya para girmedi
        await AddAsync("patron2", (Now.AddMinutes(-10), PaymentMethod.Transfer, -9999));

        var firstDay = await ReadAsync(Now);
        AssertTotals(firstDay.GetProperty("today"), cash: 200, card: 50.25m);
        AssertTotals(firstDay.GetProperty("month"), cash: 200, card: 50.25m);

        // Ertesi gün "bugün" sıfırlanır, ay devam eder.
        var secondDay = await ReadAsync(Now.AddDays(1));
        AssertTotals(secondDay.GetProperty("today"), cash: 0, card: 0);
        AssertTotals(secondDay.GetProperty("month"), cash: 200, card: 50.25m);
    }

    [Theory]
    [InlineData("usta")]
    [InlineData("kasiyer")]
    public async Task Only_owner_can_see_collections(string username) =>
        await SendAsync(await api.LoginAsync(username), HttpMethod.Get, "/api/collections", null, HttpStatusCode.Forbidden);

    private static void AssertTotals(JsonElement totals, decimal cash, decimal card)
    {
        Assert.Equal(cash, totals.GetProperty("cash").GetDecimal());
        Assert.Equal(card, totals.GetProperty("card").GetDecimal());
        Assert.Equal(0, totals.GetProperty("transfer").GetDecimal()); // diğer dükkanın havalesi görünmez
        Assert.Equal(cash + card, totals.GetProperty("total").GetDecimal());
    }

    private async Task<JsonElement> ReadAsync(DateTimeOffset now)
    {
        await using var factory = api.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FixedClock(now))));
        // Çerez de bu saate göre verilir, o yüzden giriş aynı uygulamadan yapılır.
        var client = ApiFixture.CreateClient(factory);
        (await client.PostAsJsonAsync("/api/auth/login", new { username = "patron", password = ApiFixture.Password })).EnsureSuccessStatusCode();
        return await GetAsync(client, "/api/collections");
    }

    /// <summary>Geçmiş veya gelecek tarihli kayıt API'den eklenemez, bu yüzden doğrudan veritabanına yazılır.</summary>
    private async Task AddAsync(string username, params (DateTimeOffset At, PaymentMethod? Method, decimal Amount)[] entries)
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Username == username);
        var customer = new Customer { ShopId = user.ShopId, FullName = "Tahsilat Testi" };
        db.Add(customer);
        db.AddRange(entries.Select(e => new AccountTransaction
        {
            ShopId = user.ShopId, CustomerId = customer.Id, UserId = user.Id, CreatedAt = e.At,
            Type = e.Method is null ? AccountTransactionType.Correction : AccountTransactionType.Payment,
            Amount = e.Amount, PaymentMethod = e.Method,
        }));
        await db.SaveChangesAsync();
    }

    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
