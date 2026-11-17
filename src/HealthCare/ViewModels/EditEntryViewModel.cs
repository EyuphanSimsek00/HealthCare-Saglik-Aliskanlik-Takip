using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Kaydı düzelt: bir kaydın değeri ve aynı gün içinde saati düzeltilir.
/// Günün akışından açılır; Faz 6'daki gün detayı da kullanacak.
/// </summary>
public partial class EditEntryViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries) : ObservableObject
{
	private static readonly CultureInfo Turkish = new("tr-TR");

	private Entry? _original;

	[ObservableProperty]
	public partial ItemCardViewModel? Card { get; set; }

	[ObservableProperty]
	public partial string Title { get; set; } = "";

	/// <summary>Saat tekerleğinin saati ve dakikası.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TimeText))]
	public partial int Hours { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TimeText))]
	public partial int Minutes { get; set; }

	public string TimeText => $"{Hours:00}:{Minutes:00}";

	/// <summary>Saat yazı olarak durur; "Değiştir" ile tekerlek açılır, "Onayla" ile kapanır (kayıt sayfanın Kaydet'iyle).</summary>
	[ObservableProperty]
	public partial bool IsTimePickerOpen { get; set; }

	[RelayCommand]
	private void EditTime() => IsTimePickerOpen = true;

	[RelayCommand]
	private void ConfirmTime() => IsTimePickerOpen = false;

	private TimeSpan Time => new(Hours, Minutes, 0);

	public string DateText => _original is null ? "" : _original.Date.ToString("d MMMM dddd", Turkish);

	/// <summary>Kaydet yalnızca değer ya da saat değişmişken görünür.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial bool HasChanges { get; set; }

	partial void OnHoursChanged(int value) => RefreshHasChanges();

	partial void OnMinutesChanged(int value) => RefreshHasChanges();

	private TimeSpan OriginalTime => _original is null ? default : new TimeSpan(_original.Timestamp.Hour, _original.Timestamp.Minute, 0);

	private void RefreshHasChanges() =>
		HasChanges = Card is not null && (Card.HasChange || Time != OriginalTime);

	/// <summary>Sayfa kaydın kaleminin alanının rengini alır (Sağlık kaydı mercan).</summary>
	[ObservableProperty]
	public partial Area ItemArea { get; set; }

	public async Task LoadAsync(int entryId)
	{
		await database.InitAsync();
		var entry = await entries.GetEntryAsync(entryId);
		var item = await items.GetItemAsync(entry.TrackItemId);
		var options = item.MeasureType == MeasureType.List
			? await items.GetOptionsAsync(item.Id, includeInactive: true)
			: [];

		_original = entry;
		ItemArea = item.Area;
		Title = EntryText.Title(item, entry);
		Card = new ItemCardViewModel(item, [entry], options, RefreshHasChanges, editing: entry);
		Hours = OriginalTime.Hours;
		Minutes = OriginalTime.Minutes;
		OnPropertyChanged(nameof(DateText));
		RefreshHasChanges();
	}

	[RelayCommand(CanExecute = nameof(HasChanges))]
	private async Task SaveAsync()
	{
		if (_original is null || Card is null)
			return;

		try
		{
			var entry = Card.BuildEntry();
			// Saat değişmediyse kaydın ilk girildiği an (saniyesiyle) korunur.
			entry.Timestamp = Time == OriginalTime ? _original.Timestamp : _original.Date + Time;
			await entries.UpdateEntryAsync(entry);
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Kayıt düzeltilemedi", ex.Message, "Tamam");
			return;
		}

		await Shell.Current.GoToAsync("..");
	}

	[RelayCommand]
	private Task CancelAsync() => Shell.Current.GoToAsync("..");

	/// <summary>Onay sorusundan sonra kaydı kalıcı olarak siler.</summary>
	[RelayCommand]
	private async Task DeleteAsync()
	{
		if (_original is null)
			return;
		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Kaydı sil", "Bu kayıt kalıcı olarak silinecek. Geri alınamaz.", "Sil", "Vazgeç");
		if (!confirmed)
			return;

		await entries.DeleteEntryAsync(_original.Id);
		await Shell.Current.GoToAsync("..");
	}
}
