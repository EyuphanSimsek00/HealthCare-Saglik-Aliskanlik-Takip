using HealthCare.ViewModels;

namespace HealthCare.Pages;

/// <summary>Rota: <c>NotesPage</c> (bugün) ya da <c>NotesPage?date=2026-10-26</c>.</summary>
public partial class NotesPage : ContentPage, IQueryAttributable
{
	private readonly NotesViewModel _viewModel;

	public NotesPage(NotesViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.Day = DayRoute.Parse(query);

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Düzeltme ya da silme sonrası dönüşte liste yenilenir.
		await _viewModel.LoadAsync();
	}
}
