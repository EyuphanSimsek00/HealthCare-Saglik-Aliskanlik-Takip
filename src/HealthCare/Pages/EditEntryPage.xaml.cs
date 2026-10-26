using HealthCare.ViewModels;

namespace HealthCare.Pages;

/// <summary>Rota: <c>EditEntryPage?id=&lt;kayıt numarası&gt;</c>.</summary>
public partial class EditEntryPage : ContentPage, IQueryAttributable
{
	private readonly EditEntryViewModel _viewModel;

	public EditEntryPage(EditEntryViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	public async void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue("id", out var value) && int.TryParse(value?.ToString(), out var id))
			await _viewModel.LoadAsync(id);
	}
}
