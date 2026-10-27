using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class HistoryPage : TopLevelPage
{
	private readonly HistoryViewModel _viewModel;

	public HistoryPage(HistoryViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Gün detayında düzeltme ya da silme sonrası dönüşte liste yenilenir.
		await _viewModel.LoadAsync();
	}
}
