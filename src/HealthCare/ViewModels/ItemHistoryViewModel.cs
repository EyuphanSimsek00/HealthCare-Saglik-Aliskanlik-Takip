using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Kalem geçmişi: seçilen kalemin bütün kayıtları gün gün, en yeni üstte. Pasif kalemler de seçilebilir
/// (eski kayıtlarına ulaşmak için). Kayda dokununca Kaydı düzelt açılır. Grafik Faz 8'de.
/// </summary>
public partial class ItemHistoryViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	public ObservableCollection<Choice<TrackItem>> Items { get; } = [];

	public ObservableCollection<ItemHistoryRowViewModel> Rows { get; } = [];

	[ObservableProperty]
	public partial Choice<TrackItem>? SelectedItem { get; set; }

	[ObservableProperty]
	public partial bool IsEmpty { get; set; }

	partial void OnSelectedItemChanged(Choice<TrackItem>? value) => _ = LoadRowsAsync();

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var selectedId = SelectedItem?.Value.Id;

		Items.Clear();
		// Önce Günlük, sonra Sağlık kalemleri. İki alanda aynı ad olabileceği için sağlık kalemlerine alan adı eklenir.
		foreach (var area in Enum.GetValues<Area>())
			foreach (var item in await items.GetAllItemsAsync(area))
			{
				var label = area == Area.Health ? $"{item.Name} · {DisplayNames.Of(area)}" : item.Name;
				Items.Add(new Choice<TrackItem>(item, item.IsActive ? label : $"{label} (pasif)"));
			}

		// Düzeltme sonrası dönüşte seçim korunur ve liste yenilenir.
		var keep = Items.FirstOrDefault(c => c.Value.Id == selectedId) ?? Items.FirstOrDefault();
		if (keep == SelectedItem)
			await LoadRowsAsync();
		else
			SelectedItem = keep;
	}

	private async Task LoadRowsAsync()
	{
		Rows.Clear();
		if (SelectedItem?.Value is not { } item)
		{
			IsEmpty = true;
			return;
		}

		var options = item.MeasureType == MeasureType.List
			? await items.GetOptionsAsync(item.Id, includeInactive: true)
			: [];
		DateTime? previousDay = null;
		foreach (var entry in await entries.GetEntriesForItemAsync(item.Id))
		{
			var value = EntryText.Value(item, entry, options);
			if (entry.Period is { } period)
				value += $" · {DisplayNames.Of(period)}";
			// Gün başlığı yalnızca o günün ilk satırında görünür.
			var dayHeader = entry.Date == previousDay ? "" : DayRoute.Title(entry.Date);
			Rows.Add(new ItemHistoryRowViewModel(entry, dayHeader, $"{entry.Timestamp:HH:mm}", value));
			previousDay = entry.Date;
		}
		IsEmpty = Rows.Count == 0;
	}

	[RelayCommand]
	private Task EditEntryAsync(ItemHistoryRowViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditEntryPage)}?id={row.Entry.Id}");
}

/// <summary>Kalem geçmişinde bir kayıt; <see cref="DayHeader"/> yalnızca günün ilk satırında dolu.</summary>
public record ItemHistoryRowViewModel(Entry Entry, string DayHeader, string Time, string Value)
{
	public bool HasDayHeader => DayHeader.Length > 0;
}
