namespace Tradewatch.Mobile.Services;

// The built-in holiday data and time zones, loaded once per process and shared by the
// screens and the notification receiver.
public static class MarketData
{
    public static readonly Dictionary<string, Dictionary<string, string>> Holidays = new();
    public static readonly Dictionary<string, Dictionary<string, TimeSpan>> EarlyCloses = new();
    private static readonly Dictionary<string, TimeZoneInfo?> _tz = new();
    private static readonly object _lock = new();
    private static bool _loaded;

    public static void EnsureLoaded()
    {
        lock (_lock)
        {
            if (_loaded) return;
            if (!ExchangeData.ReadEmbeddedHolidays(Holidays, EarlyCloses))
                Android.Util.Log.Error("Tradewatch", "holidays.json is missing from the build");
            _loaded = true;
        }
    }

    public static TimeZoneInfo? TimeZoneOf(Exchange e)
    {
        lock (_lock)
        {
            if (_tz.TryGetValue(e.TimeZone, out var tz)) return tz;
            try { tz = ExchangeData.FindTimeZone(e.TimeZone); }
            catch (Exception ex) { Android.Util.Log.Error("Tradewatch", $"No time zone for {e.Name}: {ex.Message}"); }
            return _tz[e.TimeZone] = tz;
        }
    }
}
