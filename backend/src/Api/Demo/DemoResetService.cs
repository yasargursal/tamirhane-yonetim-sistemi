using Api.Common;
using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Demo;

/// <summary>
/// Demo verisini her gün Türkiye saatiyle gece yarısından sonra başa döndürür. Ücretsiz sunucu kullanılmayınca
/// uyuduğu için yalnızca saate güvenilmez: uygulama her açıldığında da verinin bugüne ait olup olmadığına bakılır.
/// </summary>
public class DemoResetService(
    IServiceScopeFactory scopes, IConfiguration config, TimeProvider clock, ILogger<DemoResetService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            var today = TurkeyTime.Today(clock);
            TimeSpan wait;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (await ResetIfOlderThanAsync(db, TurkeyTime.StartOfDay(today), DemoMode.Password(config)!))
                    logger.LogInformation("Demo verisi başa döndürüldü.");
                wait = TurkeyTime.StartOfDay(today.AddDays(1)) - clock.GetUtcNow() + TimeSpan.FromSeconds(5);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Demo verisi başa döndürülemedi, birazdan yeniden denenecek.");
                wait = TimeSpan.FromMinutes(5);
            }
            // Gece yarısı işlem sırasında geçtiyse süre eksi çıkabilir.
            await Task.Delay(wait > TimeSpan.Zero ? wait : TimeSpan.FromSeconds(5), clock, stopping);
        }
    }

    public static async Task<bool> ResetIfOlderThanAsync(AppDbContext db, DateTimeOffset dayStart, string password)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Yeni sürüm kurulurken iki kopya aynı anda çalışabilir. İkincisi burada bekler, sonra verinin yeni olduğunu görür.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(20261223)");

        var shops = await db.Shops.IgnoreQueryFilters().AsNoTracking().ToListAsync();
        // Ayar yanlışlıkla gerçek bir dükkanın veritabanında açılırsa hiçbir şey silinmemeli.
        if (shops.Any(s => !DevSeeder.ShopNames.Contains(s.Name)))
            throw new InvalidOperationException("Veritabanında demo olmayan bir dükkan var, hiçbir şey silinmedi.");
        if (shops.Count > 0 && shops.All(s => s.CreatedAt >= dayStart)) return false;

        // CASCADE, dükkana bağlı bütün tabloları da boşaltır. Oturum anahtarları dükkana bağlı değildir, kalır.
        await db.Database.ExecuteSqlAsync($"TRUNCATE shops CASCADE");
        await DevSeeder.SeedAsync(db, password);
        await transaction.CommitAsync();
        return true;
    }
}
