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

	// Seçilebilen hazır kalem çipine dokununca kısa animasyon; "(eklendi)" çipi seçilemediği için zıplamaz.
	private void OnChipTapped(object? sender, TappedEventArgs e)
	{
		if (sender is VisualElement { BindingContext: ReadyChoice { IsAvailable: true } } chip)
			_ = HealthCare.Views.Pop.RunAsync(chip);
	}

	/// <summary>Ana ekran hangi alandaysa sayfa o alan seçili açılır (?area=Health).</summary>
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue("area", out var value) && Enum.TryParse<Area>(value?.ToString(), out var area))
			_viewModel.SelectArea(area);
	}
}
