using System.Text.Json;
using System.Text.Json.Serialization;
using Android.Content;

namespace Tradewatch.Mobile.Services;

// The phone's version of the desktop's settings.json (window size, always-on-top and
// Start with Windows have no meaning on a phone; "compact mode" becomes Starred only).
public class AppSettings
{
    public List<string>? EnabledExchanges { get; set; }   // null = all of them (first run)
    public List<string> PinnedExchanges { get; set; } = new();
    public string SelectedTheme { get; set; } = "Dark";
    public bool GroupByRegion { get; set; } = true;
    public bool StarredOnly { get; set; }
    public bool ShowTimeline { get; set; }
    public string NotifyMode { get; set; } = "All";       // "All", "Starred" or "Off"
    public int HeadsUpMinutes { get; set; }               // 0 = no heads-up before an open
    public bool AskedForNotifications { get; set; }

    public bool IsEnabled(string exchange) => EnabledExchanges == null || EnabledExchanges.Contains(exchange);

    // Same rule as the desktop's ShouldNotify.
    public bool ShouldNotify(string exchange)
        => NotifyMode != "Off" && IsEnabled(exchange) && (NotifyMode == "All" || PinnedExchanges.Contains(exchange));
}

[JsonSerializable(typeof(AppSettings))]
internal partial class SettingsJson : JsonSerializerContext { }

// Stored in Android's SharedPreferences, so the notification receiver can read it too
// even when the app itself isn't open.
public static class SettingsStore
{
    private const string File = "tradewatch", Key = "settings";

    private static ISharedPreferences Prefs(Context? c = null)
        => (c ?? Android.App.Application.Context).GetSharedPreferences(File, FileCreationMode.Private)!;

    public static AppSettings Load(Context? c = null)
    {
        try
        {
            var json = Prefs(c).GetString(Key, null);
            if (json != null && JsonSerializer.Deserialize(json, SettingsJson.Default.AppSettings) is AppSettings s)
                return s;
        }
        catch (Exception ex) { Android.Util.Log.Error("Tradewatch", $"Settings unreadable, using defaults: {ex}"); }
        return new AppSettings();
    }

    public static void Save(AppSettings s, Context? c = null)
        => Prefs(c).Edit()!.PutString(Key, JsonSerializer.Serialize(s, SettingsJson.Default.AppSettings))!.Apply();

    // When the last batch of notifications was posted, so a repeated alarm never posts twice.
    public static DateTime LastNotified(Context c)
        => new(Prefs(c).GetLong("lastNotified", 0), DateTimeKind.Utc);

    public static void SetLastNotified(Context c, DateTime utc)
        => Prefs(c).Edit()!.PutLong("lastNotified", utc.Ticks)!.Apply();
}
