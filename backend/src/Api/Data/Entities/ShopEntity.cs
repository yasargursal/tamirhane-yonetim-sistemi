namespace Api.Data.Entities;

/// <summary>Bir dükkana ait olan her kaydın ortak alanları.</summary>
public abstract class ShopEntity
{
    // v7 uuid'ler zamana göre sıralıdır, bu yüzden indekste rastgele uuid'den daha verimlidir.
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ShopId { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
