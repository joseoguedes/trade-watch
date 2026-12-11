using Tradewatch.Mobile.Services;

namespace Tradewatch.Mobile;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		Theme.Apply(AppState.Settings.SelectedTheme != "Light");
		// Re-arm the notification alarm on every launch (cheap, and covers a force-stop).
		var c = Android.App.Application.Context;
		MarketAlarms.EnsureChannel(c);
		MarketAlarms.Reschedule(c);
	}

	protected override Window CreateWindow(IActivationState? activationState)
		=> new Window(new AppShell());
}
