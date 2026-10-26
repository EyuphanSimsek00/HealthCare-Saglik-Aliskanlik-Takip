using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class DayFlowPage : ContentPage
{
	private readonly DayFlowViewModel _viewModel;

	public DayFlowPage(DayFlowViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Düzeltme sayfasından dönüşte akış yenilenir.
		await _viewModel.LoadAsync();
	}
}
