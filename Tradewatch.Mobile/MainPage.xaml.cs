using Tradewatch.Mobile.Services;
using Tradewatch.Mobile.ViewModels;

namespace Tradewatch.Mobile;

public partial class MainPage : ContentPage
{
	private readonly MainViewModel _vm = new();
	private IDispatcherTimer? _timer;

	public MainPage()
	{
		InitializeComponent();
		BindingContext = _vm;
		_vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.StarredOnly)) UpdateStarFilter(); };
		_vm.Rebuilt += ShowList;
		UpdateStarFilter();
		ShowList();
	}

	// Switching between grouped and plain needs the list detached first.
	private void ShowList()
	{
		if (List.IsGrouped != _vm.Grouped)
		{
			List.ItemsSource = null;
			List.IsGrouped = _vm.Grouped;
		}
		List.ItemsSource = _vm.Grouped ? _vm.Groups : _vm.Flat;
	}

	// Tick only while the app is on screen, to save battery. Notifications don't need it:
	// they come from an alarm (MarketAlarms).
	protected override async void OnAppearing()
	{
		base.OnAppearing();
		_vm.Resume();
		if (_timer == null)
		{
			_timer = Dispatcher.CreateTimer();
			_timer.Interval = TimeSpan.FromSeconds(1);
			_timer.Tick += (_, _) => _vm.Refresh();
		}
		_timer.Start();
		await AskForNotificationsOnce();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_timer?.Stop();
	}

	// Notifications are on by default (like the desktop), but Android 13+ needs the user's OK.
	private static async Task AskForNotificationsOnce()
	{
		var s = AppState.Settings;
		if (s.AskedForNotifications || s.NotifyMode == "Off") return;
		s.AskedForNotifications = true;
		AppState.Save();
		await Permissions.RequestAsync<Permissions.PostNotifications>();
	}

	private void UpdateStarFilter()
	{
		StarFilter.Text = _vm.StarredOnly ? "★" : "☆";
		StarFilter.TextColor = _vm.StarredOnly ? Colors.Gold : Theme.Get("TwBarText");
	}

	private void OnStarTapped(object? sender, TappedEventArgs e)
	{
		if ((sender as BindableObject)?.BindingContext is Exchange ex) _vm.TogglePin(ex);
	}

	private void OnStarFilterTapped(object? sender, TappedEventArgs e) => _vm.StarredOnly = !_vm.StarredOnly;

	private async void OnSettingsTapped(object? sender, TappedEventArgs e)
		=> await Navigation.PushAsync(new SettingsPage());

	// Like double-clicking the name on the desktop: scroll to that exchange.
	private void OnNextToOpenTapped(object? sender, TappedEventArgs e)
	{
		if (_vm.NextToOpenExchange is not Exchange ex) return;
		if (!_vm.Grouped)
		{
			if (_vm.Flat.Contains(ex)) List.ScrollTo(ex, position: ScrollToPosition.Center, animate: true);
			return;
		}
		var group = _vm.Groups.FirstOrDefault(g => g.Contains(ex));
		if (group != null) List.ScrollTo(ex, group, ScrollToPosition.Center, animate: true);
	}
}
