namespace Api.Data.Entities;

public enum StockMovementReason { Purchase, WorkOrder, Return, Correction, PurchaseCancellation }

public class StockMovement : ShopEntity
{
    public Guid PartId { get; set; }

    /// <summary>Giriş artı, çıkış eksi.</summary>
    public decimal QuantityChange { get; set; }
    public StockMovementReason Reason { get; set; }
    /// <summary>Stok girişinde yazılan birim alış fiyatı.</summary>
    public decimal? UnitCost { get; set; }

    /// <summary>Stok girişinde parçanın alındığı firma. Yazılmamış olabilir.</summary>
    public Guid? SupplierId { get; set; }

    /// <summary>Yalnızca alım iptalinde dolu: hangi stok girişinin geri alındığı.</summary>
    public Guid? CancelsMovementId { get; set; }
    public Guid? WorkOrderItemId { get; set; }
    public Guid UserId { get; set; }
    public string? Note { get; set; }

    /// <summary>Formun ürettiği tek seferlik anahtar. İş emrinden gelen hareketlerde boştur.</summary>
    public Guid? IdempotencyKey { get; set; }
}
