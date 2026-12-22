namespace Api.Data.Entities;

public enum UserRole { Owner, Cashier, Mechanic }

public class User : ShopEntity
{
    // Küçük harf zorunlu, yoksa "Usta" ve "usta" iki ayrı kullanıcı olabilirdi.
    public const string UsernamePattern = "^[a-z0-9._-]+$";

    public required string FullName { get; set; }
    public required string Username { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Telefon klavyesi ilk harfi büyütebilir, girişte bu sorun olmasın.</summary>
    public static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();
}
