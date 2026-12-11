namespace Tradewatch.Mobile.Services;

// The exchanges and settings, shared by every screen. Save() stores the settings and
// re-arms the notification alarm, since stars, the exchange list and notification
// settings all change what gets announced.
public static class AppState
{
    public static AppSettings Settings { get; } = SettingsStore.Load();
    public static List<Exchange> Exchanges { get; } = Load();

    // Something that changes which exchanges are listed (stars, the exchange list, filters).
    public static event Action? ListChanged;

    private static List<Exchange> Load()
    {
        var list = ExchangeData.GetExchanges();
        foreach (var e in list)
        {
            e.IsEnabled = Settings.IsEnabled(e.Name);
            e.IsPinned = Settings.PinnedExchanges.Contains(e.Name);
        }
        return list;
    }

    public static void Save(bool listChanged = false)
    {
        Settings.PinnedExchanges = Exchanges.Where(e => e.IsPinned).Select(e => e.Name).ToList();
        var enabled = Exchanges.Where(e => e.IsEnabled).Select(e => e.Name).ToList();
        Settings.EnabledExchanges = enabled.Count == Exchanges.Count ? null : enabled;
        SettingsStore.Save(Settings);
        MarketAlarms.Reschedule(Android.App.Application.Context);
        if (listChanged) ListChanged?.Invoke();
    }
}
