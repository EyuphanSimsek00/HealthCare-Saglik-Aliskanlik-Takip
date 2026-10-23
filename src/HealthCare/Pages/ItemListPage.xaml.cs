using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class ItemListPage : ContentPage
{
	private readonly ItemListViewModel _viewModel;

	public ItemListPage(ItemListViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Ekleme sayfasından dönüşte de liste yenilenir.
		await _viewModel.LoadAsync();
	}
}
