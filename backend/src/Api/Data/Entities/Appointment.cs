namespace Api.Data.Entities;

public enum AppointmentStatus { Expected, Arrived, Cancelled }

/// <summary>Beklenen araç. Müşteri ayrıca saklanmaz, aracın sahibidir.</summary>
public class Appointment : ShopEntity
{
    public Guid VehicleId { get; set; }

    // Gün ve saat, dükkanın duvar saatidir. Bir anı değil "salı saat 10"u anlatır, bu yüzden UTC'ye çevrilmez.
    public DateOnly ScheduledOn { get; set; }
    public TimeOnly ScheduledTime { get; set; }
    public AppointmentStatus Status { get; set; }

    /// <summary>Müşterinin telefonda söylediği. Araç gelince iş emrinin şikayeti olur.</summary>
    public required string Complaint { get; set; }
    public string? CancelReason { get; set; }

    /// <summary>Araç gelince açılan iş emri.</summary>
    public Guid? WorkOrderId { get; set; }
}
