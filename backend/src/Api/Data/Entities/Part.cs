namespace Api.Data.Entities;

public class Part : ShopEntity
{
    public required string Name { get; set; }
    public string? Code { get; set; }
    public required string Unit { get; set; }

    /// <summary>Yalnızca bir StockMovement ile aynı transaction içinde değişir.</summary>
    public decimal QuantityOnHand { get; set; }
    public decimal MinQuantity { get; set; }
    public decimal SalePrice { get; set; }

    /// <summary>Son alış fiyatı. Boşsa bilinmiyor. Yalnızca patron görür, ortak yanıtlara eklenmez.</summary>
    public decimal? PurchasePrice { get; set; }
    public bool IsActive { get; set; } = true;
}
