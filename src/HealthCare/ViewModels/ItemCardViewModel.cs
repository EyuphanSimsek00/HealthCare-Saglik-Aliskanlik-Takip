using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Ana ekrandaki bir kalem kartı ve kartın değer girişi.
/// "Günde bir" kalemde bugünkü kayıt, periyotlu kalemde seçili periyodun bugünkü kaydı kartta görünür ve düzeltilir;
/// olay kaleminde her kayıt yenidir.
/// </summary>
public partial class ItemCardViewModel : ObservableObject
{
	private static readonly CultureInfo Turkish = new("tr-TR");

	private readonly Action _changed;
	private readonly List<Entry> _todayEntries;
	private readonly IReadOnlyList<ListOption> _listOptions;

	/// <summary>Kaydı düzelt sayfasında true: giriş kayıtlı değerle dolu açılır. Ana ekranda giriş boş açılır, değer "Bugün" satırında görünür.</summary>
	private readonly bool _editing;

	/// <summary>Kartın güncellediği bugünkü kayıt (günde bir ya da seçili periyot); yoksa null.</summary>
	private Entry? _saved;

	/// <param name="editing">Doluysa kart yalnızca bu kaydı gösterir ve düzeltir (Kaydı düzelt sayfası); periyot değiştirilemez.</param>
	public ItemCardViewModel(TrackItem item, IReadOnlyList<Entry> todayEntries, IReadOnlyList<ListOption> listOptions, Action changed, Entry? editing = null)
	{
		Item = item;
		_changed = changed;
		_listOptions = listOptions;
		_editing = editing is not null;
		_todayEntries = [.. todayEntries];

		Options = item.MeasureType switch
		{
			MeasureType.Emoji => EmojiSet.Faces.Select((face, i) => new ValueOption(i + 1, face, 26, Select)).ToList(),
			MeasureType.Score => Enumerable.Range(1, 5).Select(i => new ValueOption(i, i.ToString(), 17, Select)).ToList(),
			MeasureType.YesNo => [new ValueOption(1, "Var", 15, Select), new ValueOption(0, "Yok", 15, Select)],
			MeasureType.Medicine => [new ValueOption(1, "Alındı", 15, Select), new ValueOption(0, "Alınmadı", 15, Select)],
			MeasureType.List => ListChoices(listOptions, todayEntries, Select),
			_ => [],
		};

		if (editing is not null)
		{
			Periods = [];
			ShowSaved(editing);
		}
		else if (item.Frequency == Frequency.Periodic)
		{
			Periods = Enum.GetValues<DayPeriod>().Select(p => new ValueOption((int)p, DisplayNames.Of(p), 15, SelectPeriod)).ToList();
			SelectedPeriod = DayPeriods.ForTime(DateTime.Now);
		}
		else
		{
			Periods = [];
			if (item.Frequency == Frequency.OncePerDay && todayEntries.Count > 0)
				Remember(todayEntries[^1]);
		}
	}

	public TrackItem Item { get; }

	public string Name => Item.Name;

	/// <summary>Kalemin simgesi: kayıtlı simge, yoksa adın baş harfi.</summary>
	public string Icon => ItemIcons.Display(Item);

	/// <summary>Kart başında sağdaki kısa ipucu: yalnızca "Günde bir" (ölçüm tipi ve birim kartta yazılmaz).</summary>
	public string Hint => DisplayNames.Hint(Item.Frequency);

	/// <summary>İlacın adı kartın başlığı; doz adın altında görünsün ki hangi ilaç olduğu tek bakışta anlaşılsın.</summary>
	public string Subtitle => DisplayNames.CardSubtitle(Item);

	/// <summary>Bugünkü kayıtların değeri ve saati; yalnızca ana ekranda ve kayıt varsa görünür.</summary>
	public string TodayLine => _editing ? "" : EntryText.TodayLine(Item, _todayEntries, _listOptions);

	public bool HasTodayLine => TodayLine.Length > 0;

	// --- Hangi giriş gösterilir ---

	public bool IsList => Item.MeasureType == MeasureType.List;

	public bool ShowOptions => Options.Count > 0 && !IsList;

	public bool ShowListOptions => IsList;

	public bool ShowNumber => Item.MeasureType == MeasureType.Number;

	public bool ShowText => Item.MeasureType == MeasureType.Text;

	public bool ShowDuration => Item.MeasureType == MeasureType.Duration;

	public bool ShowBloodPressure => Item.MeasureType == MeasureType.BloodPressure;

	public bool ShowPeriods => Periods.Count > 0;

	/// <summary>
	/// İlaçta kayıt girilmemişse "almadın" değil "kayıt yok" yazılır (proje kuralı). Olay kaleminde bugün hiç kayıt yoksa,
	/// diğerlerinde kartta (ya da seçili periyotta) kayıtlı değer yoksa görünür.
	/// </summary>
	public bool ShowNoRecord =>
		Item.MeasureType == MeasureType.Medicine
		&& (Item.Frequency == Frequency.Event ? _todayEntries.Count == 0 : _saved is null);

	/// <summary>Not kaleminde 1000, diğer yazı kalemlerinde 500 karakter.</summary>
	public int TextMaxLength => Item.IsBuiltIn && Item.Name == BuiltInNames.Note ? 1000 : 500;

	// --- Periyot ---

	/// <summary>Sabah/öğle/akşam; yalnızca periyotlu kalemde dolu.</summary>
	public IReadOnlyList<ValueOption> Periods { get; }

	[ObservableProperty]
	public partial DayPeriod? SelectedPeriod { get; set; }

	partial void OnSelectedPeriodChanged(DayPeriod? value)
	{
		foreach (var option in Periods)
			option.IsSelected = value is { } p && option.Value == (int)p;

		// Periyot değişince kart o periyodun bugünkü kaydını güncelleyecek şekilde ayarlanır; yoksa yeni kayıt girilir.
		var entry = _todayEntries.LastOrDefault(e => e.Period == value);
		if (entry is null)
		{
			_saved = null;
			IsChanging = false;
			ClearInput();
			NotifyClosedState();
		}
		else
			Remember(entry);
		_changed();
	}

	private void SelectPeriod(ValueOption option) => SelectedPeriod = (DayPeriod)(int)option.Value;

	// --- Girilen değer ---

	/// <summary>Emoji, puan, var/yok ya da liste seçenekleri (liste seçeneğinde Value, seçenek numarasıdır).</summary>
	public IReadOnlyList<ValueOption> Options { get; }

	[ObservableProperty]
	public partial double? SelectedValue { get; set; }

	[ObservableProperty]
	public partial string NumberText { get; set; } = "";

	[ObservableProperty]
	public partial string TextValue { get; set; } = "";

	partial void OnSelectedValueChanged(double? value)
	{
		if (IsList)
			return;
		foreach (var option in Options)
			option.IsSelected = option.Value == value;
		_changed();
	}

	/// <summary>Tansiyonun büyük ve küçük değeri; iki ayrı kutuda yazılır.</summary>
	[ObservableProperty]
	public partial string BpHighText { get; set; } = "";

	[ObservableProperty]
	public partial string BpLowText { get; set; } = "";

	partial void OnBpHighTextChanged(string value) => _changed();

	partial void OnBpLowTextChanged(string value) => _changed();

	partial void OnNumberTextChanged(string value)
	{
		if (!_stepping)
			_stepper.Reset();
		_changed();
	}

	/// <summary>Sayı kutusunun alabileceği en çok karakter; − / + de bunu aşmaz.</summary>
	public int NumberMaxLength => 12;

	// Boş kutudan yalnızca düğmelerle oynanırsa başlangıca dönünce kutuyu yeniden boşaltır (bkz. NumberStepper).
	// Yazı düğmeler dışında bir yoldan değişince (elle yazma, kayıtlı değerin yüklenmesi, kayıttan sonra boşalma,
	// taşınan değer) bu bilgi sıfırlanır; yoksa "Değiştir" ile gelen kayıtlı 2'den geri sayınca 0 yerine kutu boşalırdı.
	private readonly NumberStepper _stepper = new();
	private bool _stepping;

	[RelayCommand]
	private void IncreaseNumber() => Step(1);

	[RelayCommand]
	private void DecreaseNumber() => Step(-1);

	private void Step(int delta)
	{
		_stepping = true;
		try
		{
			NumberText = _stepper.Step(NumberText, delta, NumberMaxLength);
		}
		finally
		{
			_stepping = false;
		}
	}

	partial void OnTextValueChanged(string value) => _changed();

	// --- Süre (saat + dakika tekerleği) ---

	/// <summary>Tekerlekte dakika adımı.</summary>
	public int DurationMinuteStep => 5;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(DurationText))]
	public partial int DurationHours { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(DurationText))]
	public partial int DurationMinutes { get; set; }

	/// <summary>Tekerlek her zaman bir değer gösterdiği için yalnızca kullanıcı oynattıysa değişiklik sayılır.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanConfirmDuration))]
	private partial bool DurationTouched { get; set; }

	private bool _settingDuration;

	/// <summary>
	/// Doluysa "Onayla" kaydı hemen yazar (ana ekran); boşsa yalnızca tekerleği kapatır ve kayıt sayfanın
	/// kendi Kaydet'iyle yapılır (Kaydı düzelt).
	/// </summary>
	public Func<ItemCardViewModel, Task>? SaveNow { get; init; }

	/// <summary>Seçim tekerleği açık mı. Değer yoksa açık; değer seçilip onaylanınca kapanır, yazısı görünür.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowDurationPicker), nameof(ShowDurationText), nameof(CanConfirmDuration))]
	public partial bool IsDurationPickerOpen { get; set; } = true;

	public bool ShowDurationPicker => ShowDuration && IsDurationPickerOpen;

	public bool ShowDurationText => ShowDuration && !IsDurationPickerOpen;

	/// <summary>Süre yazısı yalnızca Kaydı düzelt'te; ana ekranda aynı değer "Bugün" satırında yazdığı için yalnızca "Değiştir" kalır.</summary>
	public bool ShowDurationValue => _editing;

	/// <summary>"Onayla" yalnızca tekerlek oynatıldıysa görünür.</summary>
	public bool CanConfirmDuration => IsDurationPickerOpen && DurationTouched;

	/// <summary>Kayıtlı değer varken tekerlek yeniden açıldıysa "Vazgeç" ile değişmeden kapanır.</summary>
	public bool CanCancelDuration => _saved?.NumberValue is not null;

	public string DurationText => EntryText.Duration(DurationHours + DurationMinutes / 60.0);

	partial void OnDurationHoursChanged(int value) => OnDurationChanged();

	partial void OnDurationMinutesChanged(int value) => OnDurationChanged();

	private void OnDurationChanged()
	{
		if (_settingDuration)
			return;
		DurationTouched = true;
		_changed();
	}

	private void SetDuration(int hours, int minutes)
	{
		_settingDuration = true;
		DurationHours = hours;
		DurationMinutes = minutes;
		_settingDuration = false;
		DurationTouched = false;
	}

	[RelayCommand]
	private void EditDuration() => IsDurationPickerOpen = true;

	[RelayCommand]
	private async Task ConfirmDurationAsync()
	{
		if (SaveNow is null)
		{
			IsDurationPickerOpen = false;
			return;
		}
		await SaveNow(this);
	}

	[RelayCommand]
	private void CancelDuration()
	{
		if (_saved?.NumberValue is { } hours)
		{
			var total = (int)Math.Round(hours * 60);
			SetDuration(total / 60, total % 60);
		}
		IsDurationPickerOpen = false;
		_changed();
	}

	private void Select(ValueOption option)
	{
		if (IsList)
		{
			SelectListOption(option);
			_changed();
			return;
		}

		// Seçili değere yeniden basınca seçim kalkar. Kaydı düzelt'te kayıtlı değer ise yalnızca başka bir değerle
		// değiştirilir; ana ekranda giriş boş açıldığı için orada seçim her zaman kaldırılabilir.
		if (SelectedValue == option.Value)
		{
			if (!_editing)
				SelectedValue = null;
			return;
		}
		SelectedValue = option.Value;
	}

	private void SelectListOption(ValueOption option)
	{
		if (Item.MultiSelect)
		{
			option.IsSelected = !option.IsSelected;
			return;
		}

		if (option.IsSelected)
		{
			if (!_editing)
				option.IsSelected = false;
			return;
		}
		foreach (var other in Options)
			other.IsSelected = other == option;
	}

	private List<int> SelectedListIds() =>
		Options.Where(o => o.IsSelected).Select(o => (int)o.Value).ToList();

	/// <summary>Kaydedilmemiş bir değer var mı (boş değil ve kayıtlı değerden farklı).</summary>
	public bool HasChange
	{
		get
		{
			switch (Item.MeasureType)
			{
				case MeasureType.Number:
					var text = NumberText.Trim();
					if (text.Length == 0)
						return false;
					return _saved is null || !TryParseNumber(text, out var number) || number != _saved.NumberValue;

				case MeasureType.BloodPressure:
					// Tek kutu dolu olsa da Kaydet görünür; eksik değer kayıt sırasında açıklamayla bildirilir.
					var high = BpHighText.Trim();
					var low = BpLowText.Trim();
					if (high.Length == 0 && low.Length == 0)
						return false;
					return _saved is null
						|| !TryParseNumber(high, out var h) || !TryParseNumber(low, out var l)
						|| h != _saved.NumberValue || l != _saved.Number2Value;

				case MeasureType.Text:
					var trimmed = TextValue.Trim();
					return trimmed.Length > 0 && trimmed != _saved?.TextValue;

				case MeasureType.List:
					var ids = SelectedListIds();
					return ids.Count > 0
						&& (_saved is null || !ids.ToHashSet().SetEquals(EntryService.ParseListValue(_saved.TextValue)));

				case MeasureType.Duration:
					// Ana ekranda süre "Onayla" ile ayrı kaydedilir; genel Kaydet'e katılmaz.
					return SaveNow is null && DurationTouched
						&& (_saved?.NumberValue is not { } savedHours || Math.Round(savedHours * 60) != DurationHours * 60 + DurationMinutes);

				default:
					return SelectedValue is not null && SelectedValue != _saved?.NumberValue;
			}
		}
	}

	/// <summary>Kaydedilecek kayıt: kayıtlı kayıt varsa onun düzeltilmiş hâli, yoksa yeni kayıt.</summary>
	public Entry BuildEntry()
	{
		var entry = _saved is null
			? new Entry { TrackItemId = Item.Id, Period = SelectedPeriod }
			: new Entry { Id = _saved.Id, TrackItemId = _saved.TrackItemId, Date = _saved.Date, Timestamp = _saved.Timestamp, Period = _saved.Period };

		switch (Item.MeasureType)
		{
			case MeasureType.Number:
				if (!TryParseNumber(NumberText.Trim(), out var number))
					throw new RuleViolationException("Geçerli bir sayı girilmelidir (ör. 7 ya da 7,5).");
				entry.NumberValue = number;
				break;
			case MeasureType.BloodPressure:
				if (!TryParseNumber(BpHighText.Trim(), out var high) || !TryParseNumber(BpLowText.Trim(), out var low))
					throw new RuleViolationException("Tansiyon için büyük ve küçük değer girilmelidir.");
				entry.NumberValue = high;
				entry.Number2Value = low;
				break;
			case MeasureType.Text:
				entry.TextValue = TextValue;
				break;
			case MeasureType.List:
				entry.TextValue = EntryService.FormatListValue(SelectedListIds());
				break;
			case MeasureType.Duration:
				entry.NumberValue = DurationHours + DurationMinutes / 60.0;
				break;
			default:
				entry.NumberValue = SelectedValue;
				break;
		}
		return entry;
	}

	/// <summary>Kayıt başarıyla yazıldıktan sonra kartı yeni duruma getirir.</summary>
	public void MarkSaved(Entry entry)
	{
		_todayEntries.RemoveAll(e => e.Id == entry.Id);
		_todayEntries.Add(entry);
		OnPropertyChanged(nameof(TodayLine));
		OnPropertyChanged(nameof(HasTodayLine));

		if (Item.Frequency == Frequency.Event)
			ClearInput();
		else
			Remember(entry);
		_changed();
	}

	/// <summary>
	/// Kartın güncelleyeceği kaydı tutar. Kaydı düzelt'te değer girişe yazılır; ana ekranda giriş boşalır, çünkü kutuda
	/// duran bir değerin kayıtlı mı yoksa yeni yazılmış mı olduğu anlaşılmıyordu (değer "Bugün" satırında görünür).
	/// Süre istisna: tekerlek kapalı durur ve "Değiştir" açınca kayıtlı değerden başlasın diye değer yüklenir.
	/// </summary>
	private void Remember(Entry entry)
	{
		if (_editing || Item.MeasureType == MeasureType.Duration)
		{
			ShowSaved(entry);
			return;
		}
		_saved = entry;
		IsChanging = false;
		ClearInput();
		NotifyClosedState();
	}

	// --- Günde bir kalemde kapalı giriş ve "Değiştir" (süre kendi tekerlek düzenini kullanır) ---

	/// <summary>Ana ekranda kayıtlı değer varken "Değiştir"e basıldı mı.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowInput), nameof(ShowChangeButton), nameof(CanCancelChange))]
	public partial bool IsChanging { get; set; }

	private bool IsInputClosed =>
		!_editing && Item.MeasureType != MeasureType.Duration && Item.Frequency != Frequency.Event
		&& _saved is not null && !IsChanging;

	public bool ShowInput => !IsInputClosed;

	public bool ShowChangeButton => IsInputClosed;

	public bool CanCancelChange => !_editing && IsChanging;

	private void NotifyClosedState()
	{
		OnPropertyChanged(nameof(ShowInput));
		OnPropertyChanged(nameof(ShowChangeButton));
		OnPropertyChanged(nameof(CanCancelChange));
	}

	/// <summary>Giriş kayıtlı değerle açılır; küçük bir düzeltme (ör. 72,5 → 72,6) baştan yazmadan yapılabilsin.</summary>
	[RelayCommand]
	private void StartChange()
	{
		if (_saved is null)
			return;
		IsChanging = true;
		ShowSaved(_saved);
		_changed();
	}

	[RelayCommand]
	private void CancelChange()
	{
		IsChanging = false;
		ClearInput();
		_changed();
	}

	// --- Kaydedilmemiş değeri yeni karta taşıma ---

	/// <summary>
	/// Kartın kaydedilmemiş girişi; ana ekran kartları yeniden kurarken (başka sayfada veri değişti) eski karttan alınıp
	/// aynı kalemin yeni kartına konur. Böylece sayfalar arası gidip gelince seçimler kaybolmaz; her geçişte
	/// "kaydetmeden çıkılsın mı?" diye sormak yorucu olurdu (2026-11-18). Kaydedilecek bir şey yoksa null. Yalnızca "Değiştir"e basılıp bir şey değiştirilmediyse de null:
	/// kayıtlı değerin eski kopyası taşınırsa başka sayfada yapılan bir düzeltmenin üstüne yazılırdı.
	/// </summary>
	public CardDraft? TakeDraft()
	{
		if (!HasChange && !DurationTouched)
			return null;
		return new CardDraft(
			SelectedPeriod, SelectedValue, NumberText, BpHighText, BpLowText, TextValue,
			IsList ? SelectedListIds() : [],
			DurationTouched ? (DurationHours, DurationMinutes) : null);
	}

	/// <summary>
	/// Eski kartın girişini bu karta koyar. Kart veri tabanının güncel hâliyle kurulmuştur; değer onun üstüne yazılır.
	/// Artık olmayan bir seçenek (pasife çekilmiş liste seçeneği gibi) düşer. Kayıtlı değer varken giriş kapalıysa
	/// "Değiştir" açılır ki taşınan değer görünsün; aradaki kayıt silindiyse değer yeni kayıt olarak bekler.
	/// </summary>
	public void ApplyDraft(CardDraft draft)
	{
		if (Periods.Count > 0 && draft.Period is { } period)
			SelectedPeriod = period;
		if (IsInputClosed)
			StartChange();

		if (Options.Any(o => o.Value == draft.SelectedValue))
			SelectedValue = draft.SelectedValue;
		NumberText = draft.NumberText;
		BpHighText = draft.BpHighText;
		BpLowText = draft.BpLowText;
		TextValue = draft.TextValue;
		if (IsList)
			foreach (var option in Options)
				option.IsSelected = draft.ListIds.Contains((int)option.Value);
		if (draft.Duration is { } duration)
		{
			// Değer kartta zaten aynıysa özellik değişmez ve "oynatıldı" bilgisi kendiliğinden gelmez; elle verilir ki
			// "Onayla" görünsün ve değer bir sonraki taşımada da kaybolmasın.
			IsDurationPickerOpen = true;
			DurationHours = duration.Hours;
			DurationMinutes = duration.Minutes;
			DurationTouched = true;
		}
		_changed();
	}

	private void ShowSaved(Entry entry)
	{
		_saved = entry;
		SelectedValue = Options.Count > 0 && !IsList ? entry.NumberValue : null;
		NumberText = entry.NumberValue is { } n && Item.MeasureType == MeasureType.Number ? n.ToString(Turkish) : "";
		TextValue = Item.MeasureType == MeasureType.Text ? entry.TextValue ?? "" : "";
		var isBloodPressure = Item.MeasureType == MeasureType.BloodPressure;
		BpHighText = isBloodPressure ? entry.NumberValue?.ToString(Turkish) ?? "" : "";
		BpLowText = isBloodPressure ? entry.Number2Value?.ToString(Turkish) ?? "" : "";
		if (IsList)
		{
			var ids = EntryService.ParseListValue(entry.TextValue);
			foreach (var option in Options)
				option.IsSelected = ids.Contains((int)option.Value);
		}
		if (Item.MeasureType == MeasureType.Duration && entry.NumberValue is { } hours)
		{
			var total = (int)Math.Round(hours * 60);
			SetDuration(total / 60, total % 60);
			IsDurationPickerOpen = false;
		}
		OnPropertyChanged(nameof(CanCancelDuration));
		OnPropertyChanged(nameof(ShowNoRecord));
	}

	private void ClearInput()
	{
		IsDurationPickerOpen = true;
		SelectedValue = null;
		NumberText = "";
		BpHighText = "";
		BpLowText = "";
		TextValue = "";
		SetDuration(0, 0);
		OnPropertyChanged(nameof(ShowNoRecord));
		if (IsList)
			foreach (var option in Options)
				option.IsSelected = false;
	}

	/// <summary>Aktif seçenekler; bugünkü bir kayıtta seçili olan pasif seçenek de gösterilir.</summary>
	private static List<ValueOption> ListChoices(IReadOnlyList<ListOption> options, IReadOnlyList<Entry> todayEntries, Action<ValueOption> onTap)
	{
		var used = todayEntries.SelectMany(e => EntryService.ParseListValue(e.TextValue)).ToHashSet();
		return options
			.Where(o => o.IsActive || used.Contains(o.Id))
			.OrderBy(o => o.SortOrder)
			.Select(o => new ValueOption(o.Id, o.Text, 15, onTap))
			.ToList();
	}

	/// <summary>Hem "7,5" hem "7.5" kabul edilir; kural − / + düğmeleriyle ortak (NumberStep).</summary>
	private static bool TryParseNumber(string text, out double number) => NumberStep.TryParse(text, out number);
}

/// <summary>Bir kartın kaydedilmemiş girişi (bkz. <see cref="ItemCardViewModel.TakeDraft"/>).</summary>
public sealed record CardDraft(
	DayPeriod? Period, double? SelectedValue, string NumberText, string BpHighText, string BpLowText,
	string TextValue, IReadOnlyList<int> ListIds, (int Hours, int Minutes)? Duration);

/// <summary>Kartta basılabilen tek değer (emoji, puan, var/yok, liste seçeneği ya da periyot). Seçili değerin rengi değer anlamı taşımaz.</summary>
public partial class ValueOption(double value, string label, double fontSize, Action<ValueOption> onTap) : ObservableObject
{
	public double Value { get; } = value;

	public string Label { get; } = label;

	public double FontSize { get; } = fontSize;

	[ObservableProperty]
	public partial bool IsSelected { get; set; }

	[RelayCommand]
	private void Tap() => onTap(this);
}
