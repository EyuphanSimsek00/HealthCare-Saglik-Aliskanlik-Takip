using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>Bugünün notları, madde madde ve en yeni üstte. Notlar günün akışında da görünür.</summary>
public partial class NotesViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	public ObservableCollection<FlowRowViewModel> Notes { get; } = [];

	[ObservableProperty]
	public partial bool IsEmpty { get; set; } = true;

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var noteItem = (await items.GetActiveItemsAsync(Area.Daily))
			.First(i => i.IsBuiltIn && i.Name == BuiltInNames.Note);
		var notes = (await entries.GetEntriesForDateAsync(DateTime.Now.Date))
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
