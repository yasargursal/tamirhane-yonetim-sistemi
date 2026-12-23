namespace Api.Common;

/// <summary>
/// Canlıda arayüzü de API sunar: tek adres, tek paket, CORS gerekmez.
/// Geliştirmede wwwroot yoktur, arayüzü Vite sunar ve bu metotlar bir şey yapmaz.
/// </summary>
public static class Frontend
{
    public static void UseFrontend(this WebApplication app)
    {
        if (!Exists(app)) return;
        app.UseStaticFiles(new StaticFileOptions
        {
            // /assets altındaki dosyaların adı içeriğine göre değişir, bu yüzden hep saklanabilir.
            // Diğerleri her açılışta sorulur, yoksa yeni sürüm kullanıcıya ulaşmaz.
            OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
                file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
        });
    }

    public static void MapFrontend(this WebApplication app)
    {
        if (!Exists(app)) return;
        app.MapFallback("/api/{**path}", () => Problems.NotFound("Böyle bir adres yok."));
        // /vehicles/34ABC123 gibi adresleri tarayıcıdaki uygulama çözer, sunucu hep aynı sayfayı verir.
        app.MapFallbackToFile("index.html", new StaticFileOptions
        {
            OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache",
        }).AllowAnonymous();
    }

    private static bool Exists(WebApplication app) => app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists;
}
