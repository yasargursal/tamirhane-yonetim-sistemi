using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFixture api)
{
    [Fact]
    public async Task Login_sets_protected_cookie_and_me_returns_user()
    {
        var client = api.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = " Usta ", password = ApiFixture.Password });

        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);

        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("usta", me.GetProperty("username").GetString());
        Assert.Equal("mechanic", me.GetProperty("role").GetString());
        Assert.Equal("Örnek Oto Tamir", me.GetProperty("shopName").GetString());
    }

    [Theory]
    [InlineData("patron", "yanlis-sifre")]
    [InlineData("olmayan", ApiFixture.Password)]
    public async Task Wrong_credentials_get_same_401(string username, string password)
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Kullanıcı adı veya şifre hatalı.",
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/api/users")]
    public async Task Anonymous_requests_get_401(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync(url)).StatusCode);

    [Fact]
    public async Task Logout_ends_session()
    {
        var client = await api.LoginAsync("kasiyer");
        (await client.PostAsync("/api/auth/logout", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Too_many_login_attempts_get_429()
    {
        await using var factory = api.CreateFactory(loginAttemptsPerMinute: 3);
        var client = ApiFixture.CreateClient(factory);
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            statuses.Add((await client.PostAsJsonAsync("/api/auth/login", new { username = "patron", password = "yanlis" })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }
}
