using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class TodayPage : ContentPage
{
	private readonly TodayViewModel _viewModel;

	public TodayPage(TodayViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Kalem ekleme sayfasından dönüşte kartlar yenilenir.
		await _viewModel.LoadAsync();
	}
}
