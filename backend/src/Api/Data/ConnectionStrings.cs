using Npgsql;

namespace Api.Data;

public static class ConnectionStrings
{
    /// <summary>
    /// Barındırma siteleri adresi postgresql://kullanici:sifre@sunucu/veritabani biçiminde verir,
    /// Npgsql ise "Host=...;Password=..." bekler. İkincisi verilirse olduğu gibi kullanılır.
    /// </summary>
    public static string? Normalize(string? value)
    {
        value = value?.Trim();
        if (value is null || !(value.StartsWith("postgresql://") || value.StartsWith("postgres://"))) return value;

        var uri = new Uri(value);
        var user = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null,
        };
        // "require" yalnızca şifreler. VerifyFull, karşıdakinin gerçekten o sunucu olduğunu da denetler.
        if (uri.Query.Contains("sslmode=require") || uri.Query.Contains("sslmode=verify-full")) builder.SslMode = SslMode.VerifyFull;
        return builder.ConnectionString;
    }
}
