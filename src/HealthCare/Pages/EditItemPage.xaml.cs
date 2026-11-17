using HealthCare.ViewModels;

namespace HealthCare.Pages;

/// <summary>Rota: <c>EditItemPage?id=&lt;kalem numarası&gt;</c>.</summary>
public partial class EditItemPage : ContentPage, IQueryAttributable
{
	private readonly EditItemViewModel _viewModel;

	public EditItemPage(EditItemViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	public async void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		// Alan adresle gelir ki sayfa yükleme bitmeden doğru renkle açılsın (önce yeşil görünüp mercana dönmesin).
		if (query.TryGetValue("area", out var area) && Enum.TryParse<HealthCare.Core.Models.Area>(area?.ToString(), out var itemArea))
			_viewModel.ItemArea = itemArea;
		if (query.TryGetValue("id", out var value) && int.TryParse(value?.ToString(), out var id))
			await _viewModel.LoadAsync(id);
	}
}
