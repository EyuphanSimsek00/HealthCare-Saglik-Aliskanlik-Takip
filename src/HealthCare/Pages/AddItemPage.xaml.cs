using HealthCare.Core.Models;
using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class AddItemPage : ContentPage, IQueryAttributable
{
	private readonly AddItemViewModel _viewModel;

	public AddItemPage(AddItemViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	/// <summary>Ana ekran hangi alandaysa sayfa o alan seçili açılır (?area=Health).</summary>
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue("area", out var value) && Enum.TryParse<Area>(value?.ToString(), out var area))
			_viewModel.SelectArea(area);
	}
}
