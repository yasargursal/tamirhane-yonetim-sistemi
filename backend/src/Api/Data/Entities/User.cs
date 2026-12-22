namespace Api.Data.Entities;

public enum UserRole { Owner, Cashier, Mechanic }

public class User : ShopEntity
{
    public required string FullName { get; set; }
    public required string Username { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
}
