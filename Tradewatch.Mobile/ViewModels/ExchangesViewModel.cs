using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tradewatch.Mobile.Services;

namespace Tradewatch.Mobile.ViewModels;

public class ExchangeItem : INotifyPropertyChanged
{
    public Exchange Exchange { get; }
    public string Name => Exchange.Name;
    private readonly Action _changed;

    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            _changed();
        }
    }

    public ExchangeItem(Exchange e, Action changed)
    {
        Exchange = e;
        _isChecked = e.IsEnabled;
        _changed = changed;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public class ExchangeItemGroup : List<ExchangeItem>
{
    public string Name { get; }
    public ExchangeItemGroup(string name, IEnumerable<ExchangeItem> items) : base(items) => Name = name;
}

// The desktop's ExchangeSelectorViewModel: ticks are kept here and only applied on Apply().
public class ExchangesViewModel : INotifyPropertyChanged
{
    private readonly List<ExchangeItem> _items;
    public ObservableCollection<ExchangeItemGroup> Groups { get; } = new();

    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value ?? "";
            OnPropertyChanged();
            Filter();
        }
    }

    public string CountText => $"{_items.Count(i => i.IsChecked)} of {_items.Count} shown";

    public ExchangesViewModel()
    {
        _items = AppState.Exchanges.Select(e => new ExchangeItem(e, () => OnPropertyChanged(nameof(CountText)))).ToList();
        Filter();
    }

    private void Filter()
    {
        var match = _items.Where(i => i.Name.Contains(_searchText.Trim(), StringComparison.OrdinalIgnoreCase));
        Groups.Clear();
        foreach (var g in match.GroupBy(i => i.Exchange.Region)) Groups.Add(new ExchangeItemGroup(g.Key, g));
    }

    // Select all / clear all act on what the search shows, like the desktop.
    public void SetAll(bool on)
    {
        foreach (var g in Groups)
            foreach (var i in g) i.IsChecked = on;
    }

    // Copies the ticks onto the exchanges; true if anything changed.
    public bool Apply()
    {
        bool changed = false;
        foreach (var i in _items)
            if (i.Exchange.IsEnabled != i.IsChecked) { i.Exchange.IsEnabled = i.IsChecked; changed = true; }
        return changed;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
