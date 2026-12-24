namespace Api.Data.Entities;

public class Vehicle : ShopEntity
{
    public const string PlatePattern = "^[A-Z0-9]+$";

    /// <summary>
    /// Türk plakası: il kodu 01-81, 1-3 harf, 2-5 rakam. Yeni kayıtta API denetler. Veritabanı kısıtı geniş
    /// bırakıldı: yabancı plaka kabul edilmek istenirse yalnızca bu kural değişir.
    /// </summary>
    public const string TurkishPlatePattern = @"^(0[1-9]|[1-7][0-9]|8[01])[A-Z]{1,3}[0-9]{2,5}\z";

    public Guid CustomerId { get; set; }

    /// <summary>Boşluksuz ve büyük harfle: 34ABC123.</summary>
    public required string Plate { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }

    /// <summary>
    /// Sonraki bakımın günü. Hatırlatmayı bu gün tetikler, çünkü aracın kilometresi ancak dükkana gelince öğrenilir.
    /// </summary>
    public DateOnly? NextServiceOn { get; set; }

    /// <summary>İsteğe bağlı: "24 Haziran veya 130.000 km, hangisi önce gelirse".</summary>
    public int? NextServiceKm { get; set; }

    /// <summary>Müşteriye bu bakım için haber verilen gün. Kullanıcı işaretler, plan değişince boşalır.</summary>
    public DateOnly? ServiceRemindedOn { get; set; }

    /// <summary>"34 abc 123" ve "34-ABC-123" aynı araçtır.</summary>
    public static string NormalizePlate(string plate) =>
        plate.Replace(" ", "").Replace("-", "").Replace('ı', 'I').Replace('İ', 'I').ToUpperInvariant();
}
