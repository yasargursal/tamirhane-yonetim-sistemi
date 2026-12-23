namespace Api.Data.Entities;

public class Vehicle : ShopEntity
{
    public const string PlatePattern = "^[A-Z0-9]+$";

    public Guid CustomerId { get; set; }

    /// <summary>Boşluksuz ve büyük harfle: 34ABC123.</summary>
    public required string Plate { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }

    /// <summary>"34 abc 123" ve "34-ABC-123" aynı araçtır.</summary>
    public static string NormalizePlate(string plate) =>
        plate.Replace(" ", "").Replace("-", "").Replace('ı', 'I').Replace('İ', 'I').ToUpperInvariant();
}
