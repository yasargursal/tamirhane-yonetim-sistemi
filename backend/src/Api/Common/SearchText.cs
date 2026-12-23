namespace Api.Common;

public static class SearchText
{
    /// <summary>Türkçede I/ı ve İ/i ayrı harflerdir. Aramada hepsi "i" sayılır, "ışıl" yazınca "IŞIL" bulunur.</summary>
    public static string Normalize(string text) =>
        text.Trim().Replace("İ", "i").Replace("I", "i").Replace("ı", "i").ToLowerInvariant();
}
