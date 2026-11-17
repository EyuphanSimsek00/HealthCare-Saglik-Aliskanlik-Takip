using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>
/// Günün akışı: bir günün (varsayılan bugün) Günlük ve Sağlık kayıtları, en yeni üstte. Pasife çekilmiş kalemlerin
/// kayıtları da görünür. Geçmişteki bir gün için gün detayı olarak açılır; oradan yeni kayıt eklenmez.
/// </summary>
public partial class DayFlowViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	/// <summary>Gösterilen gün; sayfa açılırken rotadaki <c>date</c> ile verilir.</summary>
	public DateTime Day { get; set; } = DateTime.Now.Date;

	public ObservableCollection<FlowRowViewModel> Flow { get; } = [];

	[ObservableProperty]
	public partial bool IsFlowEmpty { get; set; } = true;

	[ObservableProperty]
	public partial string Title { get; set; } = "Günün akışı";

	[ObservableProperty]
	public partial string EmptyText { get; set; } = "";

	/// <summary>O gün not varsa "Notları görüntüle" bağlantısı görünür.</summary>
	[ObservableProperty]
	public partial bool HasNotes { get; set; }

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var today = DayRoute.IsToday(Day);
		Title = today ? "Günün akışı" : DayRoute.Title(Day);
		EmptyText = today ? "Bugün henüz kayıt yok." : "Bu günde kayıt yok.";
		var todayList = await entries.GetEntriesForDateAsync(Day);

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
		// Günlük ve Sağlık kayıtları tek listede, saate göre: hayat ve sağlık yan yana görünsün.
		foreach (var entry in todayList.OrderByDescending(e => e.Timestamp))
		{
			var item = itemsById[entry.TrackItemId];
			var options = optionsById.GetValueOrDefault(item.Id) ?? [];
			Flow.Add(new FlowRowViewModel(entry, $"{entry.Timestamp:HH:mm}", EntryText.Title(item, entry), EntryText.Value(item, entry, options), ItemIcons.Display(item)));
		}
		IsFlowEmpty = Flow.Count == 0;
		HasNotes = itemsById.Values.Any(i => i.IsBuiltIn && i.Name == BuiltInNames.Note);
	}

	[RelayCommand]
	private Task OpenNotesAsync() => Shell.Current.GoToAsync($"{nameof(NotesPage)}?{DayRoute.Query(Day)}");

	[RelayCommand]
	private Task EditEntryAsync(FlowRowViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditEntryPage)}?id={row.Entry.Id}");
}
