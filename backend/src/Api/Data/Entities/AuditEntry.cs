using System.Text.Json;

namespace Api.Data.Entities;

public enum AuditAction { Created, Updated, Removed }

/// <summary>Kim, neyi, ne zaman değiştirdi. AuditLog yazar; değiştirilmez ve silinmez.</summary>
public class AuditEntry : ShopEntity
{
    public Guid UserId { get; set; }
    public AuditAction Action { get; set; }

    /// <summary>Değişen kaydın türü: work_order_item gibi.</summary>
    public required string Entity { get; set; }
    public Guid EntityId { get; set; }

    /// <summary>
    /// Ekranda gösterilecek asıl kayıt: iş emri satırında iş emri, ödemede müşteri. Farklı tabloları
    /// gösterebildiği için foreign key değildir. Bu kayıtların hiçbiri silinmediğinden boşa düşmez.
    /// </summary>
    public Guid SubjectId { get; set; }

    /// <summary>jsonb: [{ field, old, new }]. Her tablonun alanları farklı olduğu için sütunlara bölünmez.</summary>
    public JsonElement Changes { get; set; }
}
