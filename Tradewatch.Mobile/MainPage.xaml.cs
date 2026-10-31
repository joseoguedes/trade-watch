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
	}

	// Tick only while the app is on screen, to save battery.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		_vm.Refresh();
		if (_timer == null)
		{
			_timer = Dispatcher.CreateTimer();
			_timer.Interval = TimeSpan.FromSeconds(1);
			_timer.Tick += (_, _) => _vm.Refresh();
		}
		_timer.Start();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_timer?.Stop();
	}
}
