using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>Günün akışı: bugünün günlük alanı kayıtları, en yeni üstte. Pasife çekilmiş kalemlerin kayıtları da görünür.</summary>
public partial class DayFlowViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	public ObservableCollection<FlowRowViewModel> Flow { get; } = [];

	[ObservableProperty]
	public partial bool IsFlowEmpty { get; set; } = true;

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var todayList = await entries.GetEntriesForDateAsync(DateTime.Now.Date);

		var itemsById = new Dictionary<int, TrackItem>();
		var optionsById = new Dictionary<int, List<ListOption>>();
		foreach (var id in todayList.Select(e => e.TrackItemId).Distinct())
		{
			var item = await items.GetItemAsync(id);
			itemsById[id] = item;
			if (item.MeasureType == MeasureType.List)
				optionsById[id] = await items.GetOptionsAsync(id, includeInactive: true);
		}

		Flow.Clear();
		foreach (var entry in todayList.OrderByDescending(e => e.Timestamp))
		{
			var item = itemsById[entry.TrackItemId];
			if (item.Area != Area.Daily)
				continue;
			var options = optionsById.GetValueOrDefault(item.Id) ?? [];
			Flow.Add(new FlowRowViewModel(entry, $"{entry.Timestamp:HH:mm}", EntryText.Title(item, entry), EntryText.Value(item, entry, options)));
		}
		IsFlowEmpty = Flow.Count == 0;
	}

	[RelayCommand]
	private Task EditEntryAsync(FlowRowViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditEntryPage)}?id={row.Entry.Id}");
}
