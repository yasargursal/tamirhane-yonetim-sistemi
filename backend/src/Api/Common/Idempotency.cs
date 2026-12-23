namespace Api.Common;

/// <summary>
/// Yanıtı yolda kaybolan istek yeniden gönderilince ikinci kayıt oluşmasın diye formlar tek seferlik anahtar gönderir.
/// Kontrol, ilgili satır (müşteri veya parça) FOR UPDATE ile kilitlendikten sonra yapılmalıdır.
/// </summary>
public static class Idempotency
{
    public const string Header = "Idempotency-Key";

    public static IResult KeyMissing() => Problems.BadRequest($"{Header} başlığı zorunlu.");

    /// <summary>Anahtar kullanılmış ama istek öncekinden farklı.</summary>
    public static IResult KeyReused() =>
        Problems.Conflict("Bu formdaki işlem daha önce kaydedildi. Hareketlere bak, gerekirse formu yeniden aç.");
}
