using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.ViewModels;

/// <summary>
/// Kalem düzenleme: ad, birim (sayı), doz (ilaç) Kaydet ile; liste seçenekleri eklendiği ya da pasife çekildiği anda
/// uygulanır. Ölçüm tipi, alan ve sıklık değişmez (eski kayıtlar anlamını yitirmesin). Not kaleminin adı sabittir.
/// </summary>
public partial class EditItemViewModel(HealthCareDatabase database, TrackItemService items) : ObservableObject
{
	private TrackItem? _item;

	[ObservableProperty]
	public partial string Name { get; set; } = "";

	[ObservableProperty]
	public partial string Unit { get; set; } = "";

	[ObservableProperty]
	public partial string Dose { get; set; } = "";

	[ObservableProperty]
	public partial string FixedInfo { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowNameFixedHint))]
	public partial bool CanRename { get; set; } = true;

	public bool ShowNameFixedHint => !CanRename;

	[ObservableProperty]
	public partial bool ShowUnit { get; set; }

	[ObservableProperty]
	public partial bool ShowDose { get; set; }

	[ObservableProperty]
	public partial bool ShowOptions { get; set; }

	/// <summary>Seçili simge; Kaydet ile yazılır. Simgesiz eski kalemde varsa hazır addan önerilen simge seçili gelir.</summary>
	[ObservableProperty]
	public partial string? Icon { get; set; }

	/// <summary>Sayfa kalemin alanının rengini alır (Sağlık kalemi mercan).</summary>
	[ObservableProperty]
	public partial Area ItemArea { get; set; }

	public ObservableCollection<EditOptionViewModel> Options { get; } = [];

	[ObservableProperty]
	public partial string NewOptionText { get; set; } = "";

	public async Task LoadAsync(int itemId)
	{
		await database.InitAsync();
		_item = await items.GetItemAsync(itemId);
		Name = _item.Name;
		Unit = _item.Unit ?? "";
		Dose = _item.Dose ?? "";
		Icon = _item.Icon ?? ItemIcons.Suggest(_item.Name, _item.MeasureType);
		ItemArea = _item.Area;
		FixedInfo = $"{DisplayNames.Of(_item.Area)} · {DisplayNames.Of(_item.MeasureType)} · {DisplayNames.Of(_item.Frequency)}";
		CanRename = !(_item.IsBuiltIn && _item.Name == BuiltInNames.Note);
		ShowUnit = _item.MeasureType == MeasureType.Number;
		ShowDose = _item.MeasureType == MeasureType.Medicine;
		ShowOptions = _item.MeasureType == MeasureType.List;
		await LoadOptionsAsync();
	}

	private async Task LoadOptionsAsync()
	{
		Options.Clear();
		if (_item is null || !ShowOptions)
			return;
		foreach (var option in await items.GetOptionsAsync(_item.Id, includeInactive: true))
			Options.Add(new EditOptionViewModel(option));
	}

	[RelayCommand]
	private async Task AddOptionAsync()
	{
		if (_item is null || NewOptionText.Trim().Length == 0)
			return;
		if (await RunAsync(() => items.AddOptionAsync(_item.Id, NewOptionText), "Seçenek eklenemedi"))
			NewOptionText = "";
		await LoadOptionsAsync();
	}

	[RelayCommand]
	private async Task DeactivateOptionAsync(EditOptionViewModel option)
	{
		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Seçeneği pasife çek",
			$"\"{option.Option.Text}\" artık seçilemeyecek. Eski kayıtlarda görünmeye devam eder.",
			"Pasife çek", "Vazgeç");
		if (!confirmed)
			return;
		await RunAsync(() => items.DeactivateOptionAsync(option.Option.Id), "Pasife çekilemedi");
		await LoadOptionsAsync();
	}

	[RelayCommand]
	private async Task SaveAsync()
	{
		if (_item is null)
			return;
		if (await RunAsync(() => items.UpdateItemAsync(_item.Id, Name, Unit, Dose, Icon), "Kaydedilemedi"))
			await Shell.Current.GoToAsync("..");
	}

	[RelayCommand]
	private Task CancelAsync() => Shell.Current.GoToAsync("..");

	private static async Task<bool> RunAsync(Func<Task> action, string errorTitle)
	{
		try
		{
			await action();
			return true;
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync(errorTitle, ex.Message, "Tamam");
			return false;
		}
	}
}

/// <summary>Kalem düzenlemede bir liste seçeneği.</summary>
public class EditOptionViewModel(ListOption option)
{
	public ListOption Option { get; } = option;

	public string Text => Option.IsActive ? Option.Text : $"{Option.Text} (pasif)";

	public bool CanDeactivate => Option.IsActive;
}
