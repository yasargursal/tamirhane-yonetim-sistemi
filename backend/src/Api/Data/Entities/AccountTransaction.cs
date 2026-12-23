namespace Api.Data.Entities;

public enum AccountTransactionType { Charge, Payment, Correction, Cancellation }
public enum PaymentMethod { Cash, Card, Transfer }

/// <summary>Veresiye hareketi. Müşterinin borcu, hareketlerinin toplamıdır.</summary>
public class AccountTransaction : ShopEntity
{
    public Guid CustomerId { get; set; }
    public Guid? WorkOrderId { get; set; }
    public AccountTransactionType Type { get; set; }

    /// <summary>Borç artı, ödeme eksi, ödeme iptali artı.</summary>
    public decimal Amount { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public Guid UserId { get; set; }
    public string? Note { get; set; }

    /// <summary>Yalnızca iptal kaydında dolu: hangi ödemenin iptal edildiği.</summary>
    public Guid? CancelsTransactionId { get; set; }

    /// <summary>Formun ürettiği tek seferlik anahtar. Aynı istek iki kez gelirse ikinci kayıt yazılmaz.</summary>
    public Guid? IdempotencyKey { get; set; }
}
