using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.ViewModels;

public partial class AddItemViewModel : ObservableObject
{
	private readonly HealthCareDatabase _database;
	private readonly TrackItemService _items;

	public AddItemViewModel(HealthCareDatabase database, TrackItemService items)
	{
		_database = database;
		_items = items;
		SelectedArea = Areas[0];
		SelectedFrequency = Frequencies[0];
		SelectedTemplate = Templates[0];
	}

	public IReadOnlyList<Choice<Area>> Areas { get; } =
		Enum.GetValues<Area>().Select(a => new Choice<Area>(a, DisplayNames.Of(a))).ToList();

	public IReadOnlyList<Choice<Frequency>> Frequencies { get; } =
		Enum.GetValues<Frequency>().Select(f => new Choice<Frequency>(f, DisplayNames.Of(f))).ToList();

	/// <summary>Seçili alana göre süzülür (tansiyon ve ilaç yalnızca sağlıkta).</summary>
	public ObservableCollection<Choice<MeasureType>> MeasureTypes { get; } = [];

	[ObservableProperty]
	public partial string Name { get; set; } = "";

	[ObservableProperty]
	public partial Choice<Area>? SelectedArea { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowUnit), nameof(ShowDose), nameof(ShowBloodPressureUnit), nameof(ShowEmojiPreview), nameof(ShowListOptions))]
	public partial Choice<MeasureType>? SelectedMeasureType { get; set; }

	[ObservableProperty]
	public partial string Unit { get; set; } = "";

	[ObservableProperty]
	public partial string Dose { get; set; } = "";

	public bool ShowUnit => SelectedMeasureType?.Value == MeasureType.Number;

	public bool ShowDose => SelectedMeasureType?.Value == MeasureType.Medicine;

	public bool ShowBloodPressureUnit => SelectedMeasureType?.Value == MeasureType.BloodPressure;

	public bool ShowEmojiPreview => SelectedMeasureType?.Value == MeasureType.Emoji;

	public string BloodPressureUnit => TrackItemService.BloodPressureUnit;

	public string EmojiPreview { get; } = string.Join("   ", EmojiSet.Faces);

	// --- Liste tipi ---

	public bool ShowListOptions => SelectedMeasureType?.Value == MeasureType.List;

	/// <summary>"Boş liste" ve hazır şablonlar. Şablon seçilince seçenekler ve çoklu seçim doldurulur.</summary>
	public IReadOnlyList<TemplateChoice> Templates { get; } =
	[
		new(null, "Boş liste"),
		.. ListTemplates.All.Select(t => new TemplateChoice(t, t.Name)),
	];

	[ObservableProperty]
	public partial TemplateChoice? SelectedTemplate { get; set; }

	public ObservableCollection<string> Options { get; } = [];

	[ObservableProperty]
	public partial string NewOptionText { get; set; } = "";

	[ObservableProperty]
	public partial bool MultiSelect { get; set; }

	partial void OnSelectedTemplateChanged(TemplateChoice? value)
	{
		Options.Clear();
		var template = value?.Template;
		if (template is null)
		{
			MultiSelect = false;
			return;
		}

		foreach (var option in template.Options)
			Options.Add(option);
		MultiSelect = template.MultiSelect;
		if (string.IsNullOrWhiteSpace(Name))
			Name = template.Name;
	}

	[RelayCommand]
	private async Task AddOptionAsync()
	{
		var text = NewOptionText.Trim();
		if (text.Length == 0)
			return;
		if (Options.Any(o => string.Equals(o, text, StringComparison.CurrentCultureIgnoreCase)))
		{
			await Shell.Current.DisplayAlertAsync("Seçenek eklenemedi", "Bu seçenek listede zaten var.", "Tamam");
			return;
		}

		Options.Add(text);
		NewOptionText = "";
	}

	[RelayCommand]
	private void RemoveOption(string option) => Options.Remove(option);

	[ObservableProperty]
	public partial Choice<Frequency>? SelectedFrequency { get; set; }

	public void SelectArea(Area area) =>
		SelectedArea = Areas.FirstOrDefault(a => a.Value == area) ?? SelectedArea;

	partial void OnSelectedAreaChanged(Choice<Area>? value)
	{
		if (value is null)
			return;

		var previous = SelectedMeasureType?.Value;
		MeasureTypes.Clear();
		foreach (var type in TrackItemService.AllowedTypes(value.Value))
			MeasureTypes.Add(new Choice<MeasureType>(type, DisplayNames.Of(type)));

		SelectedMeasureType = MeasureTypes.FirstOrDefault(c => c.Value == previous) ?? MeasureTypes[0];

		_ = RefreshCapacityAsync(value.Value);
	}

	// --- 7 kalem sınırı ---

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial bool IsAreaFull { get; set; }

	[ObservableProperty]
	public partial string CapacityText { get; set; } = "";

	private async Task RefreshCapacityAsync(Area area)
	{
		await _database.InitAsync();
		var count = (await _items.GetActiveItemsAsync(area)).Count;
		if (SelectedArea?.Value != area)
			return; // bu arada alan değiştiyse eski sonucu yazma

		IsAreaFull = count >= TrackItemService.MaxActiveItemsPerArea;
		CapacityText = IsAreaFull
			? $"Bu alanda {count}/{TrackItemService.MaxActiveItemsPerArea} kalem var. Yeni kalem eklemek için önce bir kalemi pasife çekmek gerekir."
			: $"Bu alanda {count}/{TrackItemService.MaxActiveItemsPerArea} kalem var.";
	}

	private bool CanSave() => !IsAreaFull;

	[RelayCommand(CanExecute = nameof(CanSave))]
	private async Task SaveAsync()
	{
		if (SelectedArea is null || SelectedMeasureType is null || SelectedFrequency is null)
			return;

		var item = new TrackItem
		{
			Name = Name,
			Area = SelectedArea.Value,
			MeasureType = SelectedMeasureType.Value,
			Frequency = SelectedFrequency.Value,
			Unit = ShowUnit && !string.IsNullOrWhiteSpace(Unit) ? Unit.Trim() : null,
			Dose = ShowDose && !string.IsNullOrWhiteSpace(Dose) ? Dose.Trim() : null,
			MultiSelect = ShowListOptions && MultiSelect,
		};

		try
		{
			await _database.InitAsync();
			await _items.AddItemAsync(item, ShowListOptions ? Options : null);
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Kalem eklenemedi", ex.Message, "Tamam");
			return;
		}

		await Shell.Current.GoToAsync("..");
	}
}

/// <summary>Seçim kutusunda gösterilen değer; kutu metin olarak <see cref="Label"/>'ı gösterir.</summary>
public record Choice<T>(T Value, string Label)
{
	public override string ToString() => Label;
}

/// <summary>Hazır liste seçimi; Template boşsa "Boş liste".</summary>
public record TemplateChoice(ListTemplate? Template, string Label)
{
	public override string ToString() => Label;
}
