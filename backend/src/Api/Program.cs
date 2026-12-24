using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Accounts;
using Api.Appointments;
using Api.Audit;
using Api.Auth;
using Api.Common;
using Api.Customers;
using Api.Data;
using Api.Demo;
using Api.Parts;
using Api.PurchaseOrders;
using Api.Suppliers;
using Api.Users;
using Api.Vehicles;
using Api.WorkOrders;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(ConnectionStrings.Normalize(builder.Configuration.GetConnectionString("Default")))
    .UseSnakeCaseNamingConvention());

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

builder.Services.AddShopAuth(builder.Environment);
builder.Services.AddScoped<StockService>();
builder.Services.AddSingleton(TimeProvider.System); // testte sabit bir saatle değiştirilir
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddValidation(); // istek kayıtlarındaki [Required] gibi kuralları uygular
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(
    new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)));

builder.AddDemoMode();

// Uygulamanın önünde birden çok vekil varsa X-Forwarded-For'un son değeri ziyaretçi değil, aradaki vekildir.
// O zaman ziyaretçinin IP'sini tek başına taşıyan başlığın adı verilir (Cloudflare'de CF-Connecting-IP).
if (builder.Configuration["ReverseProxy:ClientIpHeader"] is { Length: > 0 } clientIpHeader)
    builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedForHeaderName = clientIpHeader);

var app = builder.Build();

// Tabloları güncelle ve şifre verildiyse uydurma veriyi yükle. Geliştirmede her açılışta çalışır.
// Canlıda "dotnet Api.dll migrate" ile ayrı bir adımdır: hata olursa yeni sürüm hiç açılmaz.
// Ayrı adım sunmayan ücretsiz sunucuda Migrate:OnStart açılır. Orada tek kopya çalıştığı için sorun olmaz.
var migrateOnly = args.Contains("migrate");
if (app.Environment.IsDevelopment() || migrateOnly || app.Configuration.GetValue<bool>("Migrate:OnStart"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration["Seed:DemoPassword"] is { Length: > 0 } demoPassword)
        await DevSeeder.SeedAsync(db, demoPassword);
    else if (app.Environment.IsDevelopment())
        throw new InvalidOperationException("Seed:DemoPassword tanımlı değil. README'deki kurulum adımlarına bak.");
    if (migrateOnly) return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts(); // tarayıcı bu siteye bundan sonra yalnızca https ile gelir
app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY"; // başka site bu sayfayı kendi içine gömemez
    return next();
});
app.UseFrontend();
app.UseRateLimiter();
app.UseAuthentication(); // kimsin?
app.UseAuthorization(); // buna yetkin var mı?

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAuthEndpoints();
app.MapDemoEndpoints();
app.MapUserEndpoints();
app.MapCustomerEndpoints();
app.MapVehicleEndpoints();
app.MapServiceReminderEndpoints();
app.MapAppointmentEndpoints();
app.MapWorkOrderEndpoints();
app.MapPartEndpoints();
app.MapSupplierEndpoints();
app.MapSupplierAccountEndpoints();
app.MapPurchaseOrderEndpoints();
app.MapAccountEndpoints();
app.MapCollectionEndpoints();
app.MapProfitEndpoints();
app.MapAuditEndpoints();

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference("/docs", options => options.WithTitle("Tamirhane API").DisableDefaultFonts()).AllowAnonymous();
app.MapFrontend();

app.Run();
