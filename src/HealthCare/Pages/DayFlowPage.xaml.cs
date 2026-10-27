using HealthCare.ViewModels;

namespace HealthCare.Pages;

/// <summary>Rota: <c>DayFlowPage</c> (bugün) ya da <c>DayFlowPage?date=2026-10-26</c> (gün detayı).</summary>
public partial class DayFlowPage : ContentPage, IQueryAttributable
{
	private readonly DayFlowViewModel _viewModel;

	public DayFlowPage(DayFlowViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.Day = DayRoute.Parse(query);

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Düzeltme sayfasından dönüşte akış yenilenir.
		await _viewModel.LoadAsync();
	}
}
