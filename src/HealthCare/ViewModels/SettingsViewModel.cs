using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>
/// Ayarlar, kalemler: alan başına aktif ve pasif kalemler; pasife çekme (Not hariç) ve yeniden aktif etme.
/// Kalemler silinmez; pasif kalemin eski kayıtları geçmişte kalır.
/// </summary>
public partial class SettingsViewModel(HealthCareDatabase database, TrackItemService items) : ObservableObject
{
	public ObservableCollection<SettingsAreaViewModel> Areas { get; } = [];

	public async Task LoadAsync()
	{
		await database.InitAsync();
		Areas.Clear();
		foreach (var area in Enum.GetValues<Area>())
		{
			var all = await items.GetAllItemsAsync(area);
			var activeCount = all.Count(i => i.IsActive);
			var header = $"{DisplayNames.Of(area)} ({activeCount}/{TrackItemService.MaxActiveItemsPerArea})";
			Areas.Add(new SettingsAreaViewModel(header, all.Select(i => new SettingsItemViewModel(i)).ToList()));
		}
	}

	[RelayCommand]
	private async Task DeactivateAsync(SettingsItemViewModel row)
	{
		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Pasife çek",
			$"\"{row.Name}\" ana ekrandan kalkacak. Eski kayıtları silinmez; geçmişte ve kalem geçmişinde görünmeye devam eder. İstersen sonra yeniden aktif edebilirsin.",
			"Pasife çek", "Vazgeç");
		if (!confirmed)
			return;
		await RunAsync(() => items.DeactivateItemAsync(row.Item.Id), "Pasife çekilemedi");
	}

	[RelayCommand]
	private Task EditAsync(SettingsItemViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditItemPage)}?id={row.Item.Id}");

	[RelayCommand]
	private Task ReactivateAsync(SettingsItemViewModel row) =>
		RunAsync(() => items.ReactivateItemAsync(row.Item.Id), "Yeniden aktif edilemedi");

	private async Task RunAsync(Func<Task> action, string errorTitle)
	{
		try
		{
			await action();
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync(errorTitle, ex.Message, "Tamam");
		}
		await LoadAsync();
	}
}

/// <summary>Ayarlar'da bir alan: başlık ("Günlük (6/7)") ve kalemleri.</summary>
public record SettingsAreaViewModel(string Header, IReadOnlyList<SettingsItemViewModel> Items)
{
	public bool IsEmpty => Items.Count == 0;
}

/// <summary>Ayarlar'da bir kalem satırı.</summary>
public class SettingsItemViewModel(TrackItem item)
{
	public TrackItem Item { get; } = item;

	public string Name => Item.Name;

	public string Details => Item.IsActive
		? $"{DisplayNames.Of(Item.MeasureType)} · {DisplayNames.Of(Item.Frequency)}"
		: $"{DisplayNames.Of(Item.MeasureType)} · {DisplayNames.Of(Item.Frequency)} · pasif";

	private bool IsNote => Item.IsBuiltIn && Item.Name == BuiltInNames.Note;

	public bool CanDeactivate => Item.IsActive && !IsNote;

	public bool CanReactivate => !Item.IsActive;

	/// <summary>Not kalemi pasife çekilemez; satırda kısa bir açıklama görünür.</summary>
	public bool ShowNoteHint => IsNote;
}
