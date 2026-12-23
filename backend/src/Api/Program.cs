using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Accounts;
using Api.Auth;
using Api.Customers;
using Api.Data;
using Api.Parts;
using Api.Users;
using Api.Vehicles;
using Api.WorkOrders;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Default"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

builder.Services.AddShopAuth(builder.Environment);
builder.Services.AddScoped<StockService>();
builder.Services.AddSingleton(TimeProvider.System); // testte sabit bir saatle değiştirilir
builder.Services.AddProblemDetails();
builder.Services.AddValidation(); // istek kayıtlarındaki [Required] gibi kuralları uygular
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(
    new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)));

var app = builder.Build();

// Yalnızca geliştirmede: tabloları güncelle ve uydurma veriyi yükle.
// Canlıda migration, uygulama başlarken değil ayrı bir adımda çalıştırılmalı.
if (app.Environment.IsDevelopment())
{
    var demoPassword = app.Configuration["Seed:DemoPassword"]
        ?? throw new InvalidOperationException("Seed:DemoPassword tanımlı değil. README'deki kurulum adımlarına bak.");

    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DevSeeder.SeedAsync(db, demoPassword);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication(); // kimsin?
app.UseAuthorization(); // buna yetkin var mı?

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapCustomerEndpoints();
app.MapVehicleEndpoints();
app.MapWorkOrderEndpoints();
app.MapPartEndpoints();
app.MapAccountEndpoints();
app.MapCollectionEndpoints();

app.Run();
