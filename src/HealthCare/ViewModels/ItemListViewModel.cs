using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>
/// Geçici kalem listesi: Faz 4'te ana ekran gelene kadar eklenen kalemleri görmek için.
/// </summary>
public partial class ItemListViewModel(HealthCareDatabase database, TrackItemService items) : ObservableObject
{
	public ObservableCollection<ItemRow> DailyItems { get; } = [];

	public ObservableCollection<ItemRow> HealthItems { get; } = [];

	[ObservableProperty]
	public partial string DailyHeader { get; set; } = "";

	[ObservableProperty]
	public partial string HealthHeader { get; set; } = "";

	public async Task LoadAsync()
	{
		await database.InitAsync();
		DailyHeader = await FillAsync(DailyItems, Area.Daily);
		HealthHeader = await FillAsync(HealthItems, Area.Health);
	}

	private async Task<string> FillAsync(ObservableCollection<ItemRow> target, Area area)
	{
		var active = await items.GetActiveItemsAsync(area);
		target.Clear();
		foreach (var item in active)
			target.Add(ItemRow.From(item));
		return $"{DisplayNames.Of(area)} ({active.Count}/{TrackItemService.MaxActiveItemsPerArea})";
	}

	[RelayCommand]
	private Task AddItemAsync() => Shell.Current.GoToAsync(nameof(AddItemPage));
}

public record ItemRow(string Name, string Details)
{
	public static ItemRow From(TrackItem item)
	{
		var details = $"{DisplayNames.Of(item.MeasureType)} · {DisplayNames.Of(item.Frequency)}";
		if (!string.IsNullOrEmpty(item.Unit))
			details += $" · {item.Unit}";
		return new ItemRow(item.Name, details);
	}
}
