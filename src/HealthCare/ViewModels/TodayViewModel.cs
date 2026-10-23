using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>Ana ekran (günlük): bugünün tarihi ve günlük alanındaki aktif kalemler.</summary>
public partial class TodayViewModel(HealthCareDatabase database, TrackItemService items) : ObservableObject
{
	private static readonly CultureInfo Turkish = new("tr-TR");

	public ObservableCollection<ItemCardViewModel> Cards { get; } = [];

	[ObservableProperty]
	public partial string DateText { get; set; } = "";

	public async Task LoadAsync()
	{
		await database.InitAsync();
		DateText = DateTime.Now.ToString("d MMMM dddd", Turkish);

		Cards.Clear();
		foreach (var item in await items.GetActiveItemsAsync(Area.Daily))
		{
			// Not kalemi Faz 5'te ana ekranın altındaki not alanına bağlanacak; kart olarak gösterilmez.
			if (item.IsBuiltIn && item.Name == BuiltInNames.Note)
				continue;
			Cards.Add(new ItemCardViewModel(item));
		}
	}

	[RelayCommand]
	private Task AddItemAsync() => Shell.Current.GoToAsync(nameof(AddItemPage));
}
