using System.Security.Claims;

namespace Api.Auth;

/// <summary>
/// Oturumdaki kullanıcı. Dükkan bilgisi istekten değil, yalnızca imzalı ve şifreli çerezden okunur.
/// </summary>
public class CurrentUser(IHttpContextAccessor accessor)
{
    public const string ShopIdClaim = "shop_id";

    // Her çağrıda yeniden okunur: bu nesne, kimlik doğrulama bitmeden önce oluşturulmuş olabilir.
    public Guid? Id => ReadGuid(ClaimTypes.NameIdentifier);
    public Guid? ShopId => ReadGuid(ShopIdClaim);

    private Guid? ReadGuid(string claimType) =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(claimType), out var id) ? id : null;
}
