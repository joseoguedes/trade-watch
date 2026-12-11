using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tradewatch.Mobile.Services;

namespace Tradewatch.Mobile.ViewModels;

// Exchanges of one region, shown under a header.
public class RegionGroup : List<Exchange>
{
    public string Name { get; }
    public RegionGroup(string name, IEnumerable<Exchange> exchanges) : base(exchanges) => Name = name;
}

// Display settings the list rows bind to directly (a row's binding context is its exchange).
public class DisplayOptions : INotifyPropertyChanged
{
    public bool ShowTimeline
    {
        get => AppState.Settings.ShowTimeline;
        set
        {
            if (AppState.Settings.ShowTimeline == value) return;
            AppState.Settings.ShowTimeline = value;
            AppState.Save();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowTimeline)));
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

// The desktop MainViewModel on a phone: ticks once a second while the screen is showing and
// asks Tradewatch.Core's MarketClock for each exchange's state.
public class MainViewModel : INotifyPropertyChanged
{
    public static DisplayOptions Options { get; } = new();
    private readonly Dictionary<string, MarketSnapshot> _snapshots = new();
    private DateTime _timelineDay;
    private double _nowFraction = -1;

    public ObservableCollection<RegionGroup> Groups { get; } = new();
    public AppSettings Settings => AppState.Settings;

    private string _localTime = "";
    public string LocalTime { get => _localTime; private set => Set(ref _localTime, value); }

    private string _marketsOpenSummary = "";
    public string MarketsOpenSummary { get => _marketsOpenSummary; private set => Set(ref _marketsOpenSummary, value); }

    private string _nextToOpenName = "";
    public string NextToOpenName { get => _nextToOpenName; private set => Set(ref _nextToOpenName, value); }

    private string _nextToOpenCountdown = "";
    public string NextToOpenCountdown { get => _nextToOpenCountdown; private set => Set(ref _nextToOpenCountdown, value); }

    public Exchange? NextToOpenExchange { get; private set; }

    public bool StarredOnly
    {
        get => Settings.StarredOnly;
        set
        {
            if (Settings.StarredOnly == value) return;
            Settings.StarredOnly = value;
            OnPropertyChanged();
            AppState.Save(listChanged: true);
        }
    }

    public string EmptyText => Settings.StarredOnly
        ? "No starred exchanges yet.\nTurn off the ★ filter and tap ☆ next to an exchange to star it."
        : "No exchanges selected.\nChoose some in Settings → Exchanges.";

    public MainViewModel()
    {
        MarketData.EnsureLoaded();
        AppState.ListChanged += Rebuild;
        Rebuild();
        Refresh();
    }

    // Grouped by region: Groups. Not grouped: Flat (a plain list, so no empty header slot).
    public ObservableCollection<Exchange> Flat { get; } = new();
    public bool Grouped => Settings.GroupByRegion;
    public event Action? Rebuilt;

    // Which exchanges are listed, and how they're grouped.
    public void Rebuild()
    {
        var shown = AppState.Exchanges.Where(e => e.IsEnabled && (!Settings.StarredOnly || e.IsPinned)).ToList();
        Groups.Clear();
        Flat.Clear();
        if (Settings.GroupByRegion)
            foreach (var g in shown.GroupBy(e => e.Region)) Groups.Add(new RegionGroup(g.Key, g));
        else
            foreach (var e in shown) Flat.Add(e);
        OnPropertyChanged(nameof(StarredOnly));
        OnPropertyChanged(nameof(EmptyText));
        Rebuilt?.Invoke();
    }

    public void TogglePin(Exchange e)
    {
        e.IsPinned = !e.IsPinned;
        AppState.Save(listChanged: Settings.StarredOnly);
    }

    // Called when the screen comes back: the phone's time zone may have changed meanwhile.
    public void Resume()
    {
        TimeZoneInfo.ClearCachedData();
        _timelineDay = default;
        Refresh();
    }

    public void Refresh()
    {
        LocalTime = DateTime.Now.ToString("HH:mm:ss");
        var nowUtc = DateTime.UtcNow;

        foreach (var e in AppState.Exchanges)
        {
            if (MarketData.TimeZoneOf(e) is not TimeZoneInfo tz) continue;
            MarketData.Holidays.TryGetValue(e.Name, out var holidays);
            MarketData.EarlyCloses.TryGetValue(e.Name, out var earlyCloses);
            var snap = MarketClock.Evaluate(e, tz, nowUtc, holidays, earlyCloses);

            e.LocalTime = snap.LocalTime.ToString("HH:mm");
            e.OpenCloseHours = $"{e.Open:hh\\:mm}–{snap.Close:hh\\:mm}";
            e.HolidayName = snap.HolidayName;
            e.EarlyCloseNote = snap.EarlyCloseNote;
            e.Status = snap.Status;
            e.Countdown = snap.Countdown;
            _snapshots[e.Name] = snap;
        }

        UpdateNextToOpen();
        UpdateTimelines();

        var enabled = AppState.Exchanges.Where(e => e.IsEnabled).ToList();
        MarketsOpenSummary = $"{enabled.Count(e => e.Status == MarketStatus.Open)} of {enabled.Count} markets open";
    }

    private void UpdateNextToOpen()
    {
        Exchange? best = null;
        var bestSpan = TimeSpan.MaxValue;
        foreach (var e in AppState.Exchanges.Where(x => x.IsEnabled && x.Status != MarketStatus.Open))
        {
            if (!_snapshots.TryGetValue(e.Name, out var snap)) continue;
            if (snap.UntilOpen >= TimeSpan.Zero && snap.UntilOpen < bestSpan)
            {
                bestSpan = snap.UntilOpen;
                best = e;
            }
        }

        NextToOpenExchange = best;
        NextToOpenName = best?.Name ?? "All markets open";
        NextToOpenCountdown = best != null ? MarketClock.FormatCountdown(bestSpan) : "";
    }

    // Timelines are rebuilt when the day changes; the "now" line moves once a minute.
    private void UpdateTimelines()
    {
        var today = DateTime.Today;
        var dayStartUtc = today.ToUniversalTime();
        var dayEndUtc = today.AddDays(1).ToUniversalTime();

        if (today != _timelineDay)
        {
            _timelineDay = today;
            foreach (var e in AppState.Exchanges)
            {
                if (MarketData.TimeZoneOf(e) is not TimeZoneInfo tz) continue;
                MarketData.Holidays.TryGetValue(e.Name, out var holidays);
                MarketData.EarlyCloses.TryGetValue(e.Name, out var earlyCloses);
                var (segments, sessions) = MarketTimeline.Build(e, tz, dayStartUtc, dayEndUtc, holidays, earlyCloses);
                e.Timeline = segments;
                e.TimelineTooltip = MarketTimeline.Tooltip(sessions);
            }
        }

        var now = (DateTime.UtcNow - dayStartUtc).TotalMinutes / (dayEndUtc - dayStartUtc).TotalMinutes;
        if (Math.Abs(now - _nowFraction) >= 1.0 / 1440)
        {
            _nowFraction = now;
            Controls.TimelineView.SetNow(now);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }
}
