namespace Api.Data.Entities;

public class Customer : ShopEntity
{
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public string? Note { get; set; }
}
