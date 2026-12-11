using Tradewatch.Mobile.Services;
using Tradewatch.Mobile.ViewModels;

namespace Tradewatch.Mobile;

public partial class ExchangesPage : ContentPage
{
	private readonly ExchangesViewModel _vm = new();

	public ExchangesPage()
	{
		InitializeComponent();
		BindingContext = _vm;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		if (!_vm.Apply()) return;
		AppState.Save(listChanged: true);
	}

	private void OnSelectAll(object? sender, EventArgs e) => _vm.SetAll(true);
	private void OnClearAll(object? sender, EventArgs e) => _vm.SetAll(false);

	private void OnRowTapped(object? sender, TappedEventArgs e)
	{
		if ((sender as BindableObject)?.BindingContext is ExchangeItem item) item.IsChecked = !item.IsChecked;
	}
}
