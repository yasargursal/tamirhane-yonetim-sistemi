using Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Default"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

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

app.MapHealthChecks("/health");

app.Run();
