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

    /// <summary>Doluysa satır kaldırılmıştır. Stok hareketleri satıra bağlı olduğu için silinmez.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}
