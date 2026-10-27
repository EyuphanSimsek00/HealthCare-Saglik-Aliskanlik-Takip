using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class ItemHistoryPage : TopLevelPage
{
	private readonly ItemHistoryViewModel _viewModel;

	public ItemHistoryPage(ItemHistoryViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Düzeltme ya da silme sonrası dönüşte liste yenilenir; seçili kalem korunur.
		await _viewModel.LoadAsync();
	}
}
