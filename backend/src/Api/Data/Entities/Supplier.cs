namespace Api.Data.Entities;

/// <summary>Parça alınan firma. Alımlar ona bağlı kaldığı için silinmez, kullanımdan kaldırılır.</summary>
public class Supplier : ShopEntity
{
    public required string Name { get; set; }

    /// <summary>Firmada aranan kişi.</summary>
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;
}
