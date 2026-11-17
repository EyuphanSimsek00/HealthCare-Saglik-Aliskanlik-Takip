using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class SettingsPage : TopLevelPage
{
	private readonly SettingsViewModel _viewModel;

	public SettingsPage(SettingsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.AppearAsync();
	}

	// Sürükleme ObservableCollection'ın sırasını zaten değiştirdi; burada yalnızca o sıra veri tabanına yazılır.
	private async void OnReorderCompleted(object? sender, EventArgs e) => await _viewModel.SaveOrderAsync();
}
