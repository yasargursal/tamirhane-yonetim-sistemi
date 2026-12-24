namespace Api.Data.Entities;

public class Shop
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public string? Phone { get; set; }
    public int NextWorkOrderNo { get; set; } = 1;
    public int NextPurchaseOrderNo { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
