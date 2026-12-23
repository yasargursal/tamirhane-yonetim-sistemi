namespace Api.Data.Entities;

public enum WorkOrderStatus { Waiting, InProgress, Ready, Delivered, Cancelled }

public class WorkOrder : ShopEntity
{
    public int Number { get; set; }

    /// <summary>O günkü müşteri. Araç sonradan satılsa da değişmez.</summary>
    public Guid CustomerId { get; set; }
    public Guid VehicleId { get; set; }
    public Guid? AssignedUserId { get; set; }
    public WorkOrderStatus Status { get; set; }
    public required string Complaint { get; set; }

    /// <summary>Ustanın bulduğu arıza. Şikayet müşterinin sözüdür, bu ustanınki.</summary>
    public string? Diagnosis { get; set; }
    public int? OdometerKm { get; set; }

    /// <summary>Müşteriye söylenen gün. Söz değil tahmindir, geçince iş emri engellenmez.</summary>
    public DateOnly? EstimatedDeliveryOn { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
}
