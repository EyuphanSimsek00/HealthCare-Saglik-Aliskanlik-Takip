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

		var todayList = await entries.GetEntriesForDateAsync(today);
		var todayEntries = todayList.ToLookup(e => e.TrackItemId);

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
		await LoadFlowAsync(todayList);
	}

	// --- Günün akışı ---

	/// <summary>Bugünün günlük alanı kayıtları, en yeni üstte. Pasife çekilmiş kalemlerin kayıtları da görünür.</summary>
	public ObservableCollection<FlowRowViewModel> Flow { get; } = [];

	[ObservableProperty]
	public partial bool IsFlowEmpty { get; set; } = true;

	private async Task LoadFlowAsync(List<Entry> todayList)
	{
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
		// Kartlardaki kaydedilmemiş değerler silinmesin diye yalnızca not özeti ve akış yenilenir.
		var todayList = await entries.GetEntriesForDateAsync(DateTime.Now.Date);
		NoteSummary = NoteSummaryText(todayList.Where(e => e.TrackItemId == _noteItem.Id).ToList());
		await LoadFlowAsync(todayList);
	}
}
