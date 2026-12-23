namespace Api.Common;

/// <summary>
/// Zamanlar UTC saklanır ama gün Türkiye saatine göre başlar. UTC'ye göre bölünseydi
/// gece 00:00 ile 03:00 arasındaki kayıtlar bir önceki güne yazılırdı.
/// </summary>
public static class TurkeyTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);

    public static DateTimeOffset StartOfDay(DateOnly day)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, Zone.GetUtcOffset(midnight)).ToUniversalTime();
    }
}
