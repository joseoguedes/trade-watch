using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Tradewatch.Mobile.ViewModels;

// Exchanges of one region, shown under a header in the list.
public class RegionGroup : List<Exchange>
{
    public string Name { get; }
    public RegionGroup(string name, IEnumerable<Exchange> exchanges) : base(exchanges) => Name = name;
}

// Ticks once a second and asks Tradewatch.Core's MarketClock for each exchange's state,
// exactly like the desktop app does.
public class MainViewModel : INotifyPropertyChanged
{
    private readonly List<Exchange> _exchanges = ExchangeData.GetExchanges();
    private readonly Dictionary<string, TimeZoneInfo> _tz = new();
    private readonly Dictionary<string, Dictionary<string, string>> _holidays = new();
    private readonly Dictionary<string, Dictionary<string, TimeSpan>> _earlyCloses = new();

    public ObservableCollection<RegionGroup> Groups { get; }

    private string _clock = "";
    public string Clock { get => _clock; private set => Set(ref _clock, value, nameof(Clock)); }

    private string _openCount = "";
    public string OpenCount { get => _openCount; private set => Set(ref _openCount, value, nameof(OpenCount)); }

    private string _nextToOpen = "";
    public string NextToOpen { get => _nextToOpen; private set => Set(ref _nextToOpen, value, nameof(NextToOpen)); }

    public MainViewModel()
    {
        ExchangeData.ReadEmbeddedHolidays(_holidays, _earlyCloses);
        foreach (var e in _exchanges)
        {
            try { _tz[e.TimeZone] = ExchangeData.FindTimeZone(e.TimeZone); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"No time zone for {e.Name}: {ex.Message}"); }
        }

        Groups = new ObservableCollection<RegionGroup>(
            _exchanges.GroupBy(e => e.Region).Select(g => new RegionGroup(g.Key, g)));
        Refresh();
    }

    public void Refresh()
    {
        var nowUtc = DateTime.UtcNow;
        Clock = DateTime.Now.ToString("HH:mm:ss");

        int open = 0;
        Exchange? next = null;
        var nextIn = TimeSpan.MaxValue;

        foreach (var e in _exchanges)
        {
            if (!_tz.TryGetValue(e.TimeZone, out var tz)) continue;
            _holidays.TryGetValue(e.Name, out var h);
            _earlyCloses.TryGetValue(e.Name, out var ec);

            var snap = MarketClock.Evaluate(e, tz, nowUtc, h, ec);
            e.LocalTime = snap.LocalTime.ToString("HH:mm");
            e.OpenCloseHours = $"{e.Open:hh\\:mm} – {snap.Close:hh\\:mm}";
            e.HolidayName = snap.HolidayName;
            e.EarlyCloseNote = snap.EarlyCloseNote;
            e.Status = snap.Status;
            e.Countdown = snap.Countdown;

            if (snap.Status == MarketStatus.Open) open++;
            else if (!snap.InLunch && snap.UntilOpen > TimeSpan.Zero && snap.UntilOpen < nextIn)
            {
                nextIn = snap.UntilOpen;
                next = e;
            }
        }

        OpenCount = $"{open} of {_exchanges.Count} open";
        NextToOpen = next == null ? "" : $"Next to open: {next.Name} in {MarketClock.FormatCountdown(nextIn)}";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
