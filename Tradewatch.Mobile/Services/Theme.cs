namespace Tradewatch.Mobile.Services;

// The desktop's DarkTheme.xaml / LightTheme.xaml colours. Pages use them as DynamicResource,
// so switching theme recolours everything at once.
public static class Theme
{
    private static readonly Dictionary<string, (string Dark, string Light)> Palette = new()
    {
        ["TwPage"]       = ("#000000", "#FFFFFF"),
        ["TwBar"]        = ("#0B3D3A", "#A8C4DC"),   // top bar (desktop menu/grid header)
        ["TwBarText"]    = ("#FFFFFF", "#000000"),
        ["TwText"]       = ("#FFFFFF", "#1A1A1A"),
        ["TwMuted"]      = ("#778888", "#607070"),
        ["TwStrip"]      = ("#0A1E1C", "#EEF4FB"),   // next-to-open bar and status bar
        ["TwStripLine"]  = ("#1A4A44", "#BDD0E8"),
        ["TwAccent"]     = ("#0aff9d", "#1A5A90"),   // next-to-open name, group headers
        ["TwGroupBg"]    = ("#0A2420", "#D4E8F4"),
        ["TwRowLine"]    = ("#1E3A37", "#DDE6EE"),
        ["TwTrack"]      = ("#1E1E1E", "#E6E6E6"),
        ["TwTick"]       = ("#3A3A3A", "#C4C4C4"),
        ["TwNow"]        = ("#FFFFFF", "#000000"),
        ["TwInput"]      = ("#0A1E1C", "#F2F6FA"),
    };

    public static bool IsDark { get; private set; } = true;

    public static void Apply(bool dark)
    {
        IsDark = dark;
        var app = Application.Current!;
        foreach (var (key, c) in Palette)
            app.Resources[key] = Color.FromArgb(dark ? c.Dark : c.Light);
        app.UserAppTheme = dark ? AppTheme.Dark : AppTheme.Light;   // switches, pickers, status bar
        Controls.TimelineView.ThemeChanged();
    }

    public static Color Get(string key) => (Color)Application.Current!.Resources[key];
}
