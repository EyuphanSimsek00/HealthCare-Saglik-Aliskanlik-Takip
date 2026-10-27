using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>Bir günün (varsayılan bugün) notları, madde madde ve en yeni üstte. Notlar günün akışında da görünür.</summary>
public partial class NotesViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	/// <summary>Gösterilen gün; sayfa açılırken rotadaki <c>date</c> ile verilir.</summary>
	public DateTime Day { get; set; } = DateTime.Now.Date;

	public ObservableCollection<FlowRowViewModel> Notes { get; } = [];

	[ObservableProperty]
	public partial bool IsEmpty { get; set; } = true;

	[ObservableProperty]
	public partial string Title { get; set; } = "Bugünün notları";

	[ObservableProperty]
	public partial string EmptyText { get; set; } = "";

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var today = DayRoute.IsToday(Day);
		Title = today ? "Bugünün notları" : $"{DayRoute.Title(Day)} notları";
		EmptyText = today ? "Bugün henüz not yok." : "Bu günde not yok.";
		var noteItem = (await items.GetActiveItemsAsync(Area.Daily))
			.First(i => i.IsBuiltIn && i.Name == BuiltInNames.Note);
		var notes = (await entries.GetEntriesForDateAsync(Day))
			.Where(e => e.TrackItemId == noteItem.Id)
			.OrderByDescending(e => e.Timestamp);

		Notes.Clear();
		foreach (var note in notes)
			Notes.Add(new FlowRowViewModel(note, $"{note.Timestamp:HH:mm}", noteItem.Name, note.TextValue ?? ""));
		IsEmpty = Notes.Count == 0;
	}

	[RelayCommand]
	private Task EditNoteAsync(FlowRowViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditEntryPage)}?id={row.Entry.Id}");
}
