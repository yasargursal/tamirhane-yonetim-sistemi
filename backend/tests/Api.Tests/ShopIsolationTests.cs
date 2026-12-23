using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Api.Auth;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

/// <summary>Yol haritasının 2. adımı: bir dükkanın kullanıcısı diğerinin verisini göremez.</summary>
[Collection(ApiCollection.Name)]
public class ShopIsolationTests(ApiFixture api)
{
    [Fact]
    public async Task Owner_lists_only_own_users()
    {
        var first = await ListUsernamesAsync("patron");
        var second = await ListUsernamesAsync("patron2");

        Assert.Contains("usta", first);
        Assert.DoesNotContain("patron2", first);
        Assert.Equal(["patron2"], second);
    }

    [Fact]
    public async Task Owner_cannot_update_other_shops_user()
    {
        var other = await api.LoginAsync("patron2");
        var otherId = (await other.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("id").GetGuid();

        var owner = await api.LoginAsync("patron");
        var response = await owner.PatchAsJsonAsync($"/api/users/{otherId}", new { fullName = "Ele geçirildi" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var me = await other.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Diğer Patron", me.GetProperty("fullName").GetString());
    }

    [Fact]
    public async Task Shop_id_in_request_is_ignored()
    {
        var otherShopId = await GetShopIdAsync("Deneme Oto Servis");
        var owner = await api.LoginAsync("patron");
        var username = $"test-{Guid.NewGuid():N}";

        var response = await owner.PostAsJsonAsync("/api/users",
            new { fullName = "Test", username, password = ApiFixture.Password, role = "mechanic", shopId = otherShopId, shop_id = otherShopId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains(username, await ListUsernamesAsync("patron"));
        Assert.DoesNotContain(username, await ListUsernamesAsync("patron2"));
    }

    [Fact]
    public async Task Every_table_shows_only_the_current_shop()
    {
        var shopId = await GetShopIdAsync("Deneme Oto Servis");
        await using var scope = CreateScope(shopId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(shopId, (await db.Shops.SingleAsync()).Id);
        Assert.Equal(shopId, (await db.Vehicles.SingleAsync(v => v.Plate == "34ABC123")).ShopId);
        Assert.Equal("Mehmet Hayali", (await db.Customers.SingleAsync()).FullName);
        // Bu tablolarda yalnızca ilk dükkanın kaydı var.
        Assert.Empty(await db.WorkOrders.ToListAsync());
        Assert.Empty(await db.WorkOrderItems.ToListAsync());
        Assert.Empty(await db.Parts.ToListAsync());
        Assert.Empty(await db.StockMovements.ToListAsync());
        Assert.Empty(await db.AccountTransactions.ToListAsync());
    }

    [Fact]
    public async Task Without_session_nothing_is_visible()
    {
        await using var scope = CreateScope(shopId: null);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Shops.ToListAsync());
        Assert.Empty(await db.Customers.ToListAsync());
    }

    // İleride yeni bir tablo eklenip filtresi unutulursa bu test düşer.
    [Fact]
    public async Task Every_entity_has_a_query_filter()
    {
        await using var scope = CreateScope(shopId: null);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Çerez anahtarları uygulamanın kendisine aittir, hiçbir endpoint okumaz.
        Assert.All(db.Model.GetEntityTypes().Where(e => e.ClrType != typeof(Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey)), type => Assert.NotEmpty(type.GetDeclaredQueryFilters()));
    }

    [Fact]
    public async Task Writing_to_another_shop_throws()
    {
        var ownShopId = await GetShopIdAsync("Örnek Oto Tamir");
        var otherShopId = await GetShopIdAsync("Deneme Oto Servis");
        await using var scope = CreateScope(ownShopId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Add(new Customer { ShopId = otherShopId, FullName = "Yanlış Dükkan" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    /// <summary>HTTP isteği olmadan, verilen dükkanın oturumu varmış gibi davranır.</summary>
    private AsyncServiceScope CreateScope(Guid? shopId)
    {
        var scope = api.Factory.Services.CreateAsyncScope();
        var http = new DefaultHttpContext();
        if (shopId is not null)
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(CurrentUser.ShopIdClaim, shopId.Value.ToString())], "test"));
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = http;
        return scope;
    }

    private async Task<Guid> GetShopIdAsync(string name)
    {
        await using var scope = api.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Shops.IgnoreQueryFilters().SingleAsync(s => s.Name == name)).Id;
    }

    private async Task<string[]> ListUsernamesAsync(string owner)
    {
        var client = await api.LoginAsync(owner);
        var users = await client.GetFromJsonAsync<JsonElement[]>("/api/users");
        return users!.Select(u => u.GetProperty("username").GetString()!).ToArray();
    }
}
