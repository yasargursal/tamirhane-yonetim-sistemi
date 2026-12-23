using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Auth;

public static class AuthSetup
{
    public const string OwnerOnly = "owner-only";
    public const string CashierOrOwner = "cashier-or-owner";
    public const string LoginRateLimit = "login";
    private const string StampClaim = "stamp";

    public static void AddShopAuth(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddSingleton<PasswordHasher<User>>();

        // Çerez bu anahtarlarla şifrelenir. Diskte dursaydı her yeni sürümde silinir, herkesin oturumu düşerdi.
        services.AddDataProtection()
            .SetApplicationName("tamirhane")
            .PersistKeysToDbContext<AppDbContext>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "tamirhane";
            options.Cookie.HttpOnly = true; // JavaScript okuyamaz, XSS ile çalınması zorlaşır
            options.Cookie.SameSite = SameSiteMode.Strict; // başka sitelerden gelen istekle gönderilmez (CSRF)
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest // yerelde http kullanıyoruz
                : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromHours(12); // bir iş günü
            options.SlidingExpiration = true;

            // API giriş sayfasına yönlendirmez, durum kodu döner.
            options.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
            options.Events.OnValidatePrincipal = RejectIfUserChangedAsync;
        });

        services.AddAuthorizationBuilder()
            // Yetkisi belirtilmeyen her endpoint giriş ister. Herkese açık olanlar AllowAnonymous ile işaretlenir.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(OwnerOnly, policy => policy.RequireRole(nameof(UserRole.Owner)))
            .AddPolicy(CashierOrOwner, policy => policy.RequireRole(nameof(UserRole.Cashier), nameof(UserRole.Owner)));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginRateLimit, context =>
            {
                var limit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue("Auth:LoginAttemptsPerMinute", 10);
                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
            });
        });
    }

    public static ClaimsPrincipal CreatePrincipal(User user) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Role, user.Role.ToString()),
        new Claim(CurrentUser.ShopIdClaim, user.ShopId.ToString()),
        new Claim(StampClaim, CreateStamp(user)),
    ], CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>
    /// Çerez 12 saat geçerli. Bu sürede kullanıcı kapatılır, rolü veya şifresi değişirse
    /// eski oturumun hemen düşmesi için her istekte veritabanıyla karşılaştırılır.
    /// </summary>
    private static async Task RejectIfUserChangedAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        _ = Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);

        // Kimlik henüz kesinleşmediği için dükkan filtresi burada kullanılamaz.
        var user = await db.Users.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);

        if (user is { IsActive: true } && context.Principal?.FindFirstValue(StampClaim) == CreateStamp(user)) return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync();
    }

    // Rol veya şifre değişince farklı çıkan kısa özet.
    private static string CreateStamp(User user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{user.Role}|{user.PasswordHash}")));

    private static Task SetStatus(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
