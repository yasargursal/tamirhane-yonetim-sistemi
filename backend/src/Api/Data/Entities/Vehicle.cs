namespace Api.Data.Entities;

public class Vehicle : ShopEntity
{
    public Guid CustomerId { get; set; }

    /// <summary>Boşluksuz ve büyük harfle: 34ABC123.</summary>
    public required string Plate { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
}
