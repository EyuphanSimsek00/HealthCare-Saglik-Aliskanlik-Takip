using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;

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
			// Not kalemi Faz 5'te ana ekranın altındaki not alanına bağlanacak; kart olarak gösterilmez.
			if (item.IsBuiltIn && item.Name == BuiltInNames.Note)
				continue;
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
}
