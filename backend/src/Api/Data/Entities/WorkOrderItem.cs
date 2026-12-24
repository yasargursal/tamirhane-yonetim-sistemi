namespace Api.Data.Entities;

public enum WorkOrderItemType { Part, Labor }

public class WorkOrderItem : ShopEntity
{
    public Guid WorkOrderId { get; set; }
    public WorkOrderItemType Type { get; set; }
    public Guid? PartId { get; set; }

    // Ad ve fiyat parçadan kopyalanır; parça sonradan değişse de eski iş emri aynı kalır.
    public required string Description { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Eklendiği andaki alış fiyatı. İşçilikte ve fiyatı bilinmeyen parçada boştur. Yalnızca patron görür.</summary>
    public decimal? UnitCost { get; set; }

    /// <summary>Satır tutarı kuruşa yuvarlanır, toplam bu yuvarlanmış tutarlardan hesaplanır.</summary>
    public static decimal CalculateTotal(decimal quantity, decimal unitPrice) =>
        Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);

    /// <summary>Doluysa satır kaldırılmıştır. Stok hareketleri satıra bağlı olduğu için silinmez.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}
