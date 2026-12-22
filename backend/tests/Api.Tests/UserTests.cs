using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class UserTests(ApiFixture api)
{
    [Theory]
    [InlineData("usta")]
    [InlineData("kasiyer")]
    public async Task Only_owner_can_manage_users(string username)
    {
        var client = await api.LoginAsync(username);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/users", NewUser("izinsiz"))).StatusCode);
    }

    [Theory]
    [InlineData("""{"isActive":false}""")]
    [InlineData("""{"role":"cashier"}""")]
    [InlineData("""{"password":"yepyeni-sifre"}""")]
    public async Task Changing_a_user_ends_their_open_session(string change)
    {
        var owner = await api.LoginAsync("patron");
        var (id, username) = await CreateUserAsync(owner);
        var client = await api.LoginAsync(username);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        var update = await owner.PatchAsync($"/api/users/{id}", new StringContent(change, null, "application/json"));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Inactive_user_cannot_login()
    {
        var owner = await api.LoginAsync("patron");
        var (id, username) = await CreateUserAsync(owner);
        (await owner.PatchAsJsonAsync($"/api/users/{id}", new { isActive = false })).EnsureSuccessStatusCode();

        var login = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username, password = ApiFixture.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Owner_cannot_lock_themselves_out()
    {
        var owner = await api.LoginAsync("patron");
        var id = (await owner.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PatchAsJsonAsync($"/api/users/{id}", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PatchAsJsonAsync($"/api/users/{id}", new { role = "mechanic" })).StatusCode);
    }

    [Fact]
    public async Task Taken_username_gets_409()
    {
        var owner = await api.LoginAsync("patron");
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync("/api/users", NewUser("usta"))).StatusCode);
    }

    [Theory]
    [InlineData("Büyük Harf", "uzun-bir-sifre", "mechanic")]
    [InlineData("gecerli", "kisa", "mechanic")]
    [InlineData("gecerli", "uzun-bir-sifre", "admin")]
    [InlineData("gecerli", "uzun-bir-sifre", null)]
    public async Task Invalid_user_gets_400(string username, string password, string? role)
    {
        var owner = await api.LoginAsync("patron");
        var response = await owner.PostAsJsonAsync("/api/users", new { fullName = "Test", username, password, role });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static object NewUser(string username) =>
        new { fullName = "Test Kullanıcısı", username, password = ApiFixture.Password, role = "mechanic" };

    private static async Task<(Guid Id, string Username)> CreateUserAsync(HttpClient owner)
    {
        var username = $"test-{Guid.NewGuid():N}";
        var response = await owner.PostAsJsonAsync("/api/users", NewUser(username));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(), username);
    }
}
