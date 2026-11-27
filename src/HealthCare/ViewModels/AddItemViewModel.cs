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

	/// <summary>Seçilen simge. Hazır kalemde onun simgesiyle dolar; kendi kaleminde boşsa ekranda adın baş harfi görünür.</summary>
	[ObservableProperty]
	public partial string? Icon { get; set; }

	[ObservableProperty]
	public partial string Unit { get; set; } = "";

	[ObservableProperty]
	public partial string Dose { get; set; } = "";

	public bool ShowUnit => CurrentType == MeasureType.Number;

	public bool ShowDose => CurrentType == MeasureType.Medicine;

	public bool ShowBloodPressureUnit => CurrentType == MeasureType.BloodPressure;

	public bool ShowEmojiPreview => CurrentType == MeasureType.Emoji;

	public string BloodPressureUnit => TrackItemService.BloodPressureUnit;

	public string EmojiPreview { get; } = string.Join("   ", EmojiSet.Faces);

	// --- Liste tipi ---

	public bool ShowListOptions => CurrentType == MeasureType.List;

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

		// Sağlık'ta form sade olsun diye "Kendi kalemin" yalnızca kısıtlı tipleri sunar; Günlük değişmedi.
		var types = value.Value == Area.Health ? HealthTemplates.CustomTypes : TrackItemService.AllowedTypes(value.Value);
		var previous = SelectedMeasureType?.Value;
		MeasureTypes.Clear();
		foreach (var type in types)
			MeasureTypes.Add(new Choice<MeasureType>(type, DisplayNames.Of(type)));

		SelectedMeasureType = MeasureTypes.FirstOrDefault(c => c.Value == previous) ?? MeasureTypes[0];

		// Alan değişince hazır kalem seçimi sıfırlanır; form bir seçim yapılana kadar gizli kalır.
		_template = null;
		HasReadyChoice = false;
		ReadyChoices.Clear();
		OnPropertyChanged(nameof(ShowForm));
		NotifyTypeDependents();

		_ = RefreshCapacityAsync(value.Value);
	}

	// --- Hazır kalemler (iki alanda da; 2026-11-16'ya kadar yalnızca Sağlık'taydı) ---

	/// <summary>Seçili alanın hazır kalemleri ve sonda "Kendi kalemin".</summary>
	public ObservableCollection<ReadyChoice> ReadyChoices { get; } = [];

	/// <summary>Seçili hazır kalem; null ise ya henüz seçim yok ya da "Kendi kalemin" seçili.</summary>
	private ItemTemplate? _template;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowForm))]
	public partial bool HasReadyChoice { get; set; }

	/// <summary>Form, bir hazır kalem ya da "Kendi kalemin" seçilene kadar gizlidir.</summary>
	public bool ShowForm => HasReadyChoice;

	public bool ShowTypePicker => _template is null;

	public bool ShowTemplateType => _template is not null;

	/// <summary>Hazır kalemde tip değiştirilemez; seçim kutusu yerine yazı olarak gösterilir.</summary>
	public string TemplateTypeText => _template is null ? "" : DisplayNames.Of(_template.MeasureType);

	public string NamePlaceholder => CurrentType == MeasureType.Medicine ? "İlacın adı" : "Örn. Su, Baş ağrısı";

	private MeasureType? CurrentType => _template?.MeasureType ?? SelectedMeasureType?.Value;

	private void NotifyTypeDependents()
	{
		foreach (var name in new[] { nameof(ShowUnit), nameof(ShowDose), nameof(ShowBloodPressureUnit), nameof(ShowEmojiPreview),
			nameof(ShowListOptions), nameof(ShowTypePicker), nameof(ShowTemplateType), nameof(TemplateTypeText), nameof(NamePlaceholder) })
			OnPropertyChanged(name);
	}

	partial void OnSelectedMeasureTypeChanged(Choice<MeasureType>? value) => OnPropertyChanged(nameof(NamePlaceholder));

	private void BuildReadyChoices(Area area, IReadOnlyCollection<TrackItem> itemsOfArea)
	{
		ReadyChoices.Clear();
		foreach (var template in area == Area.Health ? HealthTemplates.All : DailyTemplates.All)
		{
			// Aynı adla aktif kalem varsa yeniden eklenemez; ilaçta her ilaç ayrı kalem olduğu için hep seçilebilir.
			var added = !template.NameFromUser
				&& itemsOfArea.Any(i => i.IsActive && string.Equals(i.Name, template.Name, StringComparison.CurrentCultureIgnoreCase));
			// Aktif kalem yoksa ama aynı adla pasif bir kalem varsa çip bunu söyler; yeni kalem açmak yine seçilebilir.
			var inactive = template.NameFromUser || added ? null : TrackItemService.FindInactiveByName(itemsOfArea, template.Name);
			var label = added ? $"{template.Name} (eklendi)" : inactive is null ? template.Name : $"{template.Name} (pasif)";
			ReadyChoices.Add(new ReadyChoice(template, label, !added, c => _ = ChooseReadyAsync(c), inactive));
		}
		ReadyChoices.Add(new ReadyChoice(null, "+ Kendi kalemin", true, c => _ = ChooseReadyAsync(c)));
	}

	/// <summary>
	/// Çipe dokunulunca: aynı adda pasif kalem varsa önce kullanıcıya sorulur, çünkü "Yeni kalem oluştur" eski kayıtları
	/// ayrı bir kalemde bırakır (kalem geçmişinde ikiye bölünür). Karar kullanıcıda kalır.
	/// </summary>
	private async Task ChooseReadyAsync(ReadyChoice choice)
	{
		// Çift dokunuşta iki eylem listesi üst üste açılmasın; ikinci dokunuş yok sayılır.
		if (_isChoosing)
			return;
		_isChoosing = true;
		try
		{
			if (choice.InactiveItem is { } old)
			{
				const string reactivate = "Yeniden aktif et";
				const string createNew = "Yeni kalem oluştur";
				var answer = await Shell.Current.DisplayActionSheetAsync(
					// Android eylem listesi başlığı en çok iki satır gösterir; uzun açıklama "…" ile kesiliyordu.
					$"“{old.Name}” pasifte. Eski kayıtlarla devam edilsin mi?",
					"Vazgeç", null, reactivate, createNew);

				if (answer == reactivate)
				{
					await _database.InitAsync();
					await _items.ReactivateItemAsync(old.Id);
					await Shell.Current.GoToAsync("..");
					return;
				}

				if (answer != createNew)
					return;
			}

			ChooseReady(choice);
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Yeniden aktif edilemedi", ex.Message, "Tamam");
		}
		catch (Exception ex)
		{
			// Çipe dokunuş "fire-and-forget" çalıştığı için hata yutulmasın; kullanıcı bir şeyin ters gittiğini görsün.
			await Shell.Current.DisplayAlertAsync("Bir sorun oluştu", ex.Message, "Tamam");
		}
		finally
		{
			_isChoosing = false;
		}
	}

	private bool _isChoosing;

	private void ChooseReady(ReadyChoice choice)
	{
		if (!choice.IsAvailable)
			return;
		foreach (var c in ReadyChoices)
			c.IsSelected = c == choice;

		_template = choice.Template;
		HasReadyChoice = true;
		Dose = "";
		Icon = _template is { } chosen ? ItemIcons.Suggest(chosen.Name, chosen.MeasureType) : null;
		if (_template is { } t)
		{
			Name = t.NameFromUser ? "" : t.Name;
			Unit = t.Unit ?? "";
			SelectedFrequency = Frequencies.First(f => f.Value == t.Frequency);
		}
		else
		{
			Name = "";
			Unit = "";
			SelectedMeasureType = MeasureTypes[0];
		}
		NotifyTypeDependents();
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
		var all = await _items.GetAllItemsAsync(area);
		var count = all.Count(i => i.IsActive);
		if (SelectedArea?.Value != area)
			return; // bu arada alan değiştiyse eski sonucu yazma

		BuildReadyChoices(area, all);

		IsAreaFull = count >= TrackItemService.MaxActiveItemsPerArea;
		CapacityText = IsAreaFull
			? $"Bu alanda {count}/{TrackItemService.MaxActiveItemsPerArea} kalem var. Yeni kalem eklemek için önce bir kalemi pasife çekmek gerekir."
			: $"Bu alanda {count}/{TrackItemService.MaxActiveItemsPerArea} kalem var.";
	}

	private bool CanSave() => !IsAreaFull;

	[RelayCommand(CanExecute = nameof(CanSave))]
	private async Task SaveAsync()
	{
		if (SelectedArea is null || CurrentType is not { } type || SelectedFrequency is null)
			return;

		var item = new TrackItem
		{
			Name = Name,
			Area = SelectedArea.Value,
			MeasureType = type,
			Frequency = SelectedFrequency.Value,
			Unit = ShowUnit && !string.IsNullOrWhiteSpace(Unit) ? Unit.Trim() : null,
			Dose = ShowDose && !string.IsNullOrWhiteSpace(Dose) ? Dose.Trim() : null,
			MultiSelect = ShowListOptions && MultiSelect,
			// Seçicide görünen neyse o kaydedilir; seçilmediyse kalem simgesiz kalır ve ekranda adının baş harfi görünür.
			Icon = Icon,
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

/// <summary>Kalem ekle'de basılabilen hazır kalem çipi; Template boşsa "Kendi kalemin". Seçili rengi her çipte aynıdır.</summary>
public partial class ReadyChoice(ItemTemplate? template, string label, bool isAvailable, Action<ReadyChoice> onTap, TrackItem? inactiveItem = null) : ObservableObject
{
	public ItemTemplate? Template { get; } = template;

	/// <summary>Aynı adla pasife çekilmiş kalem varsa o; dokununca yeniden aktif etme önerilir.</summary>
	public TrackItem? InactiveItem { get; } = inactiveItem;

	public string Label { get; } = label;

	/// <summary>Aynı adla zaten eklenmiş hazır kalem soluk görünür ve seçilemez.</summary>
	public bool IsAvailable { get; } = isAvailable;

	public double ChipOpacity => IsAvailable ? 1 : 0.45;

	[ObservableProperty]
	public partial bool IsSelected { get; set; }

	[RelayCommand]
	private void Tap() => onTap(this);
}

/// <summary>Hazır liste seçimi; Template boşsa "Boş liste".</summary>
public record TemplateChoice(ListTemplate? Template, string Label)
{
	public override string ToString() => Label;
}
