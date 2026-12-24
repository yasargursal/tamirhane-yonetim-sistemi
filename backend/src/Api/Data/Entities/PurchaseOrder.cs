namespace Api.Data.Entities;

public enum PurchaseOrderStatus { Open, Received, Cancelled }

/// <summary>Tedarikçiye verilen sipariş. Stok ve borç sipariş verilince değil, mal gelince oluşur.</summary>
public class PurchaseOrder : ShopEntity
{
    public int Number { get; set; }
    public Guid SupplierId { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public string? Note { get; set; }
    public Guid UserId { get; set; }
    public Guid? IdempotencyKey { get; set; }
}

public class PurchaseOrderItem : ShopEntity
{
    public Guid PurchaseOrderId { get; set; }
    public Guid PartId { get; set; }

    /// <summary>İstenen miktar. Gelen miktar bağlı stok hareketinden okunur.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Mal gelince yazılan stok girişi. Sipariş kapandığı halde boşsa bu parça gelmemiştir.</summary>
    public Guid? StockMovementId { get; set; }
}
