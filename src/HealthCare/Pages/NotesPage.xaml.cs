using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class NotesPage : ContentPage
{
	private readonly NotesViewModel _viewModel;

	public NotesPage(NotesViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Düzeltme ya da silme sonrası dönüşte liste yenilenir.
		await _viewModel.LoadAsync();
	}
}
