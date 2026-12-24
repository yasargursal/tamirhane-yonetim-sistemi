namespace Api.Data.Entities;

public enum SupplierTransactionType { Purchase, Payment, Correction, Cancellation }

/// <summary>Tedarikçi hesabındaki hareket. Dükkanın tedarikçiye borcu, hareketlerin toplamıdır.</summary>
public class SupplierTransaction : ShopEntity
{
    public Guid SupplierId { get; set; }
    public SupplierTransactionType Type { get; set; }

    /// <summary>Alım artı, ödeme eksi. İptal, iptal ettiği kaydın tersidir.</summary>
    public decimal Amount { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }

    /// <summary>Alımla birlikte yazılan borç ve peşin ödemede, bunların iptalinde dolu: hangi stok girişi.</summary>
    public Guid? StockMovementId { get; set; }
    public Guid? CancelsTransactionId { get; set; }
    public Guid UserId { get; set; }
    public string? Note { get; set; }
    public Guid? IdempotencyKey { get; set; }
}
