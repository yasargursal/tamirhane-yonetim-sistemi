using System.Net;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Demo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Api.Tests.TestHelpers;

namespace Api.Tests;

/// <summary>Demo verisi silindiği için her test kendi veritabanında çalışır, diğer testlerin verisine dokunmaz.</summary>
[Collection(ApiCollection.Name)]
public class DemoTests(ApiFixture api)
{
    private static readonly DateTimeOffset Today = TurkeyTime.StartOfDay(TurkeyTime.Today(TimeProvider.System));

    [Fact]
    public async Task Data_returns_to_the_start_once_a_day()
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        await using var db = await CreateDatabaseAsync(scope);
        await DevSeeder.SeedAsync(db, ApiFixture.Password);
        var shopId = (await db.Shops.IgnoreQueryFilters().FirstAsync()).Id;
        db.Add(new Customer { ShopId = shopId, FullName = "Ziyaretçinin Yazdığı" });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"INSERT INTO data_protection_keys (friendly_name, xml) VALUES ('test', '<key/>')");

        Assert.False(await DemoResetService.ResetIfOlderThanAsync(db, Today, ApiFixture.Password));
        Assert.True(await HasVisitorAsync(db));

        Assert.True(await DemoResetService.ResetIfOlderThanAsync(db, DateTimeOffset.UtcNow, ApiFixture.Password));
        Assert.False(await HasVisitorAsync(db));
        Assert.Equal(DevSeeder.ShopNames.Order(), await db.Shops.IgnoreQueryFilters().Select(s => s.Name).Order().ToListAsync());
        Assert.True(await db.DataProtectionKeys.AnyAsync());
    }

    [Fact]
    public async Task A_real_shop_is_never_deleted()
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        await using var db = await CreateDatabaseAsync(scope);
        await DevSeeder.SeedAsync(db, ApiFixture.Password);
        db.Add(new Shop { Name = "Gerçek Dükkan" });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DemoResetService.ResetIfOlderThanAsync(db, DateTimeOffset.UtcNow.AddDays(1), ApiFixture.Password));
        Assert.Equal(3, await db.Shops.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Visitors_cannot_change_users_in_the_demo()
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        await using var db = await CreateDatabaseAsync(scope);
        // Tablolar boş: ilk veriyi de demo servisi yükler.
        await using var demo = api.CreateFactory(loginAttemptsPerMinute: 10).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", db.Database.GetConnectionString());
            builder.UseSetting("Demo:Enabled", "true");
            builder.UseSetting("Seed:DemoPassword", ApiFixture.Password);
        });
        var client = ApiFixture.CreateClient(demo);
        for (var i = 0; i < 50 && !await db.Users.IgnoreQueryFilters().AnyAsync(); i++) await Task.Delay(100);

        Assert.Equal(ApiFixture.Password, (await GetAsync(client, "/api/demo")).GetProperty("password").GetString());
        (await client.PostAsync("/api/auth/login", System.Net.Http.Json.JsonContent.Create(
            new { username = "patron", password = ApiFixture.Password }))).EnsureSuccessStatusCode();
        var id = (await GetAsync(client, "/api/auth/me")).GetProperty("id").GetGuid();
        await SendAsync(client, HttpMethod.Patch, $"/api/users/{id}", new { password = "yeni-sifre-1" }, HttpStatusCode.Conflict);
        await SendAsync(client, HttpMethod.Post, "/api/users",
            new { fullName = "X", username = "yeni", password = "yeni-sifre-1", role = "owner" }, HttpStatusCode.Conflict);
        await CreateCustomerAsync(client, "Diğer işler serbest");
    }

    [Fact]
    public async Task Password_is_hidden_outside_the_demo() =>
        Assert.Null((await GetAsync(api.CreateClient(), "/api/demo")).GetProperty("password").GetString());

    private static Task<bool> HasVisitorAsync(AppDbContext db) =>
        db.Customers.IgnoreQueryFilters().AnyAsync(c => c.FullName == "Ziyaretçinin Yazdığı");

    private async Task<AppDbContext> CreateDatabaseAsync(AsyncServiceScope scope)
    {
        var connectionString = $"{api.ConnectionString};Database=demo_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options;
        var db = new AppDbContext(options, scope.ServiceProvider.GetRequiredService<CurrentUser>());
        await db.Database.MigrateAsync(); // veritabanı yoksa onu da oluşturur
        return db;
    }
}
