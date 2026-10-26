using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>Ana ekran (günlük): bugünün tarihi, günlük alanındaki aktif kalemler ve değer girişi.</summary>
public partial class TodayViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	private static readonly CultureInfo Turkish = new("tr-TR");

	public ObservableCollection<ItemCardViewModel> Cards { get; } = [];

	[ObservableProperty]
	public partial string DateText { get; set; } = "";

	/// <summary>Kaydet butonu yalnızca kaydedilmemiş bir değer varken görünür.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial bool HasChanges { get; set; }

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var today = DateTime.Now.Date;
		DateText = today.ToString("d MMMM dddd", Turkish);

		var todayEntries = (await entries.GetEntriesForDateAsync(today)).ToLookup(e => e.TrackItemId);

		Cards.Clear();
		foreach (var item in await items.GetActiveItemsAsync(Area.Daily))
		{
			// Not kalemi kart olarak değil, kartların altındaki not alanında gösterilir.
			if (item.IsBuiltIn && item.Name == BuiltInNames.Note)
			{
				_noteItem = item;
				NoteSummary = NoteSummaryText(todayEntries[item.Id].ToList());
				continue;
			}
			var options = item.MeasureType == MeasureType.List
				? await items.GetOptionsAsync(item.Id, includeInactive: true)
				: [];
			Cards.Add(new ItemCardViewModel(item, todayEntries[item.Id].ToList(), options, RefreshHasChanges));
		}
		RefreshHasChanges();
	}

	private void RefreshHasChanges() => HasChanges = Cards.Any(c => c.HasChange);

	[RelayCommand]
	private Task AddItemAsync() => Shell.Current.GoToAsync(nameof(AddItemPage));

	[RelayCommand(CanExecute = nameof(HasChanges))]
	private async Task SaveAsync()
	{
		foreach (var card in Cards.Where(c => c.HasChange).ToList())
		{
			try
			{
				var entry = card.BuildEntry();
				if (entry.Id == 0)
					entry = await entries.AddEntryAsync(entry);
				else
					await entries.UpdateEntryAsync(entry);
				card.MarkSaved(entry);
			}
			catch (RuleViolationException ex)
			{
				// Önceki kartlar kaydedildi; hatalı kartın değeri düzeltilsin diye ekranda kalır.
				await Shell.Current.DisplayAlertAsync($"{card.Name} kaydedilemedi", ex.Message, "Tamam");
				RefreshHasChanges();
				return;
			}
		}

		await LoadAsync();
	}

	// --- Not alanı ---

	/// <summary>Not kutusunun en fazla karakter sayısı.</summary>
	public int NoteMaxLength => 1000;

	private TrackItem? _noteItem;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNote))]
	[NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
	public partial string NoteText { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNoteSummary))]
	public partial string NoteSummary { get; set; } = "";

	public bool HasNoteSummary => NoteSummary.Length > 0;

	/// <summary>Notun Kaydet butonu yalnızca kutuda yazı varken görünür; kalemlerin Kaydet'inden bağımsızdır.</summary>
	public bool HasNote => !string.IsNullOrWhiteSpace(NoteText);

	private static string NoteSummaryText(List<Entry> notes) =>
		notes.Count == 0 ? "" : $"bugün {notes.Count} not, son {notes.Max(e => e.Timestamp):HH:mm}";

	[RelayCommand(CanExecute = nameof(HasNote))]
	private async Task SaveNoteAsync()
	{
		if (_noteItem is null)
			return;

		try
		{
			await entries.AddEntryAsync(new Entry { TrackItemId = _noteItem.Id, TextValue = NoteText });
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Not kaydedilemedi", ex.Message, "Tamam");
			return;
		}

		NoteText = "";
		var notes = (await entries.GetEntriesForDateAsync(DateTime.Now.Date)).Where(e => e.TrackItemId == _noteItem.Id).ToList();
		NoteSummary = NoteSummaryText(notes);
	}
}
