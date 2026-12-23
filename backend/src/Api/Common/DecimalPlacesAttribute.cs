using System.ComponentModel.DataAnnotations;

namespace Api.Common;

/// <summary>
/// Fazla ondalık basamağı reddeder. Yoksa veritabanı sessizce yuvarlar ve
/// iş emrindeki miktarla stoktan düşen miktar birbirinden farklı çıkabilir.
/// </summary>
public class DecimalPlacesAttribute(int places) : ValidationAttribute($"En fazla {places} ondalık basamak girilebilir.")
{
    public override bool IsValid(object? value) => value is not decimal number || decimal.Round(number, places) == number;
}
