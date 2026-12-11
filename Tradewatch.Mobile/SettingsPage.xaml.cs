using Tradewatch.Mobile.Services;
using Tradewatch.Mobile.ViewModels;

namespace Tradewatch.Mobile;

public partial class SettingsPage : ContentPage
{
	private static AppSettings S => AppState.Settings;
	private bool _loading = true;

	public SettingsPage()
	{
		InitializeComponent();
		DarkSwitch.IsToggled = S.SelectedTheme != "Light";
		GroupSwitch.IsToggled = S.GroupByRegion;
		TimelineSwitch.IsToggled = S.ShowTimeline;
		StarredSwitch.IsToggled = S.StarredOnly;
		foreach (var rb in NotifyGroup.Children.OfType<RadioButton>()) rb.IsChecked = (string)rb.Value == S.NotifyMode;
		foreach (var rb in HeadsUpGroup.Children.OfType<RadioButton>()) rb.IsChecked = (string)rb.Value == S.HeadsUpMinutes.ToString();
		VersionLabel.Text = $"Tradewatch {AppInfo.VersionString}";
		_loading = false;
	}

	// Back from the exchange list or Android's settings: refresh what may have changed there.
	protected override async void OnAppearing()
	{
		base.OnAppearing();
		int on = AppState.Exchanges.Count(e => e.IsEnabled);
		ExchangesLabel.Text = $"Choose exchanges ({on} of {AppState.Exchanges.Count})";
		await UpdateWarnings();
	}

	private async Task UpdateWarnings()
	{
		bool notifying = S.NotifyMode != "Off";
		var granted = await Permissions.CheckStatusAsync<Permissions.PostNotifications>() == PermissionStatus.Granted;
		BlockedBox.IsVisible = notifying && !granted;
		ExactBox.IsVisible = notifying && granted && !MarketAlarms.CanBeExact(Android.App.Application.Context);
	}

	private void OnDarkToggled(object? sender, ToggledEventArgs e)
	{
		if (_loading) return;
		S.SelectedTheme = e.Value ? "Dark" : "Light";
		Theme.Apply(e.Value);
		AppState.Save(listChanged: true);   // stars are coloured per theme
	}

	private void OnGroupToggled(object? sender, ToggledEventArgs e)
	{
		if (_loading) return;
		S.GroupByRegion = e.Value;
		AppState.Save(listChanged: true);
	}

	private void OnTimelineToggled(object? sender, ToggledEventArgs e)
	{
		if (!_loading) MainViewModel.Options.ShowTimeline = e.Value;
	}

	private void OnStarredToggled(object? sender, ToggledEventArgs e)
	{
		if (_loading) return;
		S.StarredOnly = e.Value;
		AppState.Save(listChanged: true);
	}

	private async void OnNotifyChanged(object? sender, CheckedChangedEventArgs e)
	{
		if (_loading || !e.Value || sender is not RadioButton rb) return;
		S.NotifyMode = (string)rb.Value;
		AppState.Save();
		if (S.NotifyMode != "Off")
			await Permissions.RequestAsync<Permissions.PostNotifications>();
		await UpdateWarnings();
	}

	private void OnHeadsUpChanged(object? sender, CheckedChangedEventArgs e)
	{
		if (_loading || !e.Value || sender is not RadioButton rb) return;
		S.HeadsUpMinutes = int.Parse((string)rb.Value);
		AppState.Save();
	}

	private async void OnExchangesTapped(object? sender, TappedEventArgs e)
		=> await Navigation.PushAsync(new ExchangesPage());

	private void OnOpenAppSettings(object? sender, EventArgs e) => AppInfo.ShowSettingsUI();

	private void OnAllowExact(object? sender, EventArgs e)
	{
		if (!OperatingSystem.IsAndroidVersionAtLeast(31)) return;   // older Android: always exact
		var c = Android.App.Application.Context;
		var intent = new Android.Content.Intent(Android.Provider.Settings.ActionRequestScheduleExactAlarm,
			Android.Net.Uri.Parse("package:" + c.PackageName));
		intent.AddFlags(Android.Content.ActivityFlags.NewTask);
		c.StartActivity(intent);
	}
}
