using Api.Common;

namespace Api.Demo;

/// <summary>Şifre yalnızca demo sürümünde doludur, giriş ekranı onunla tek dokunuşla giriş sunar.</summary>
public record DemoResponse(string? Password);

/// <summary>
/// Herkese açık demo sürümü (Demo:Enabled). Şifreyi herkes bildiği için kullanıcılar değiştirilemez,
/// veriler de her gün başa döner.
/// </summary>
public static class DemoMode
{
    public static void AddDemoMode(this WebApplicationBuilder builder)
    {
        if (!IsEnabled(builder.Configuration)) return;
        if (string.IsNullOrEmpty(Password(builder.Configuration)))
            throw new InvalidOperationException("Demo:Enabled açıkken Seed:DemoPassword da tanımlanmalı.");
        builder.Services.AddHostedService<DemoResetService>();
    }

    public static void MapDemoEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/demo", (IConfiguration config) => new DemoResponse(IsEnabled(config) ? Password(config) : null))
            .WithTags("Giriş").AllowAnonymous();

    /// <summary>Ziyaretçi demo şifresini değiştirip sonrakileri dışarıda bırakamasın.</summary>
    public static async ValueTask<object?> BlockChanges(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        return !HttpMethods.IsGet(http.Request.Method) && IsEnabled(http.RequestServices.GetRequiredService<IConfiguration>())
            ? Problems.Conflict("Demo sürümünde kullanıcılar değiştirilemez.")
            : await next(context);
    }

    public static string? Password(IConfiguration config) => config["Seed:DemoPassword"];
    private static bool IsEnabled(IConfiguration config) => config.GetValue<bool>("Demo:Enabled");
}
