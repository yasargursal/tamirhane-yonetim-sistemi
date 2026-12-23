namespace Api.Data.Entities;

/// <summary>İş emrinin durumunu kim, ne zaman değiştirdi. Yalnızca eklenir, değiştirilmez ve silinmez.</summary>
public class WorkOrderStatusChange : ShopEntity
{
    public Guid WorkOrderId { get; set; }

    /// <summary>İş emri açılırken yazılan ilk kayıtta boştur.</summary>
    public WorkOrderStatus? OldStatus { get; set; }
    public WorkOrderStatus NewStatus { get; set; }
    public Guid UserId { get; set; }
}
