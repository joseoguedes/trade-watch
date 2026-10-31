namespace Tradewatch.Mobile;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		UserAppTheme = AppTheme.Dark;   // matches the desktop app's default; a light theme can come later
	}

	protected override Window CreateWindow(IActivationState? activationState)
		=> new Window(new AppShell());
}
