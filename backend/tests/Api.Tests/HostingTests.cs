using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

[Collection(ApiCollection.Name)]
public class HostingTests(ApiFixture api)
{
    [Fact]
    public async Task Session_survives_a_restart()
    {
        var login = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username = "usta", password = ApiFixture.Password });
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).Split(';')[0];

        await using var restarted = api.CreateFactory(loginAttemptsPerMinute: 10);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await ApiFixture.CreateClient(restarted).SendAsync(request)).StatusCode);

        // Anahtar sunucunun diskinde değil veritabanında olmalı, çünkü yeni sürümde disk sıfırlanır.
        await using var scope = api.Factory.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<AppDbContext>().DataProtectionKeys.AnyAsync());
    }

    [Fact]
    public async Task Api_document_lists_the_endpoints()
    {
        var document = await api.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        Assert.True(document.GetProperty("paths").TryGetProperty("/api/work-orders", out _));
    }
}
