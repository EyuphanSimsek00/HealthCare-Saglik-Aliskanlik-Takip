using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Ana ekrandaki bir kalem kartı ve kartın değer girişi.
/// "Günde bir" kalemde bugünkü kayıt kartta görünür ve düzeltilir; olay kaleminde her kayıt yenidir.
/// </summary>
public partial class ItemCardViewModel : ObservableObject
{
	private static readonly CultureInfo Turkish = new("tr-TR");

	private readonly Action _changed;
	private readonly int _todayCount;
	private readonly DateTime? _lastTimestamp;

	/// <summary>"Günde bir" kalemin bugünkü kaydı; yoksa null.</summary>
	private Entry? _saved;

	public ItemCardViewModel(TrackItem item, IReadOnlyList<Entry> todayEntries, Action changed)
	{
		Item = item;
		_changed = changed;
		_todayCount = todayEntries.Count;
		_lastTimestamp = todayEntries.Count > 0 ? todayEntries.Max(e => e.Timestamp) : null;

		Options = item.MeasureType switch
		{
			MeasureType.Emoji => EmojiSet.Faces.Select((face, i) => new ValueOption(i + 1, face, 26)).ToList(),
			MeasureType.Score => Enumerable.Range(1, 5).Select(i => new ValueOption(i, i.ToString(), 17)).ToList(),
			MeasureType.YesNo => [new ValueOption(1, "Var", 15), new ValueOption(0, "Yok", 15)],
			_ => [],
		};

		if (item.Frequency == Frequency.OncePerDay && todayEntries.Count > 0)
			ShowSaved(todayEntries[^1]);
	}

	public TrackItem Item { get; }

	public string Name => Item.Name;

	public string Details
	{
		get
		{
			var details = $"{DisplayNames.Of(Item.MeasureType)} · {DisplayNames.Of(Item.Frequency)}";
			if (!string.IsNullOrEmpty(Item.Unit))
				details += $" · {Item.Unit}";
			if (Item.Frequency == Frequency.Event && _lastTimestamp is { } last)
				details += $" · bugün {_todayCount} kayıt, son {last:HH:mm}";
			return details;
		}
	}

	// --- Hangi giriş gösterilir ---

	/// <summary>Liste ve periyotlu kalemlerin girişi sonraki adımda; tansiyon ve ilaç Sağlık penceresinde (Faz 7).</summary>
	public bool IsSupported =>
		Item.Frequency != Frequency.Periodic
		&& Item.MeasureType is MeasureType.Emoji or MeasureType.Score or MeasureType.YesNo or MeasureType.Number or MeasureType.Text;

	public bool ShowOptions => IsSupported && Options.Count > 0;

	public bool ShowNumber => IsSupported && Item.MeasureType == MeasureType.Number;

	public bool ShowText => IsSupported && Item.MeasureType == MeasureType.Text;

	public bool ShowNotYet => !IsSupported;

	// --- Girilen değer ---

	public IReadOnlyList<ValueOption> Options { get; }

	[ObservableProperty]
	public partial double? SelectedValue { get; set; }

	[ObservableProperty]
	public partial string NumberText { get; set; } = "";

	[ObservableProperty]
	public partial string TextValue { get; set; } = "";

	partial void OnSelectedValueChanged(double? value)
	{
		foreach (var option in Options)
			option.IsSelected = option.Value == value;
		_changed();
	}

	partial void OnNumberTextChanged(string value) => _changed();

	partial void OnTextValueChanged(string value) => _changed();

	[RelayCommand]
	private void Select(ValueOption option)
	{
		// Seçili değere yeniden basınca seçim kalkar; kayıtlı değer ise yalnızca başka bir değerle değiştirilir.
		if (SelectedValue == option.Value)
		{
			if (_saved is null)
				SelectedValue = null;
			return;
		}
		SelectedValue = option.Value;
	}

	/// <summary>Kaydedilmemiş bir değer var mı (boş değil ve kayıtlı değerden farklı).</summary>
	public bool HasChange
	{
		get
		{
			if (!IsSupported)
				return false;

			switch (Item.MeasureType)
			{
				case MeasureType.Number:
					var text = NumberText.Trim();
					if (text.Length == 0)
						return false;
					return _saved is null || !TryParseNumber(text, out var number) || number != _saved.NumberValue;

				case MeasureType.Text:
					var trimmed = TextValue.Trim();
					return trimmed.Length > 0 && trimmed != _saved?.TextValue;

				default:
					return SelectedValue is not null && SelectedValue != _saved?.NumberValue;
			}
		}
	}

	/// <summary>Kaydedilecek kayıt: kayıtlı kayıt varsa onun düzeltilmiş hâli, yoksa yeni kayıt.</summary>
	public Entry BuildEntry()
	{
		var entry = _saved is null
			? new Entry { TrackItemId = Item.Id }
			: new Entry { Id = _saved.Id, TrackItemId = _saved.TrackItemId, Date = _saved.Date, Timestamp = _saved.Timestamp };

		switch (Item.MeasureType)
		{
			case MeasureType.Number:
				if (!TryParseNumber(NumberText.Trim(), out var number))
					throw new RuleViolationException("Geçerli bir sayı girilmelidir (ör. 7 ya da 7,5).");
				entry.NumberValue = number;
				break;
			case MeasureType.Text:
				entry.TextValue = TextValue;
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
		if (Item.Frequency == Frequency.OncePerDay)
		{
			ShowSaved(entry);
			_changed();
			return;
		}

		SelectedValue = null;
		NumberText = "";
		TextValue = "";
	}

	private void ShowSaved(Entry entry)
	{
		_saved = entry;
		SelectedValue = Options.Count > 0 ? entry.NumberValue : null;
		NumberText = entry.NumberValue is { } n && Item.MeasureType == MeasureType.Number ? n.ToString(Turkish) : "";
		TextValue = entry.TextValue ?? "";
	}

	/// <summary>Hem "7,5" hem "7.5" kabul edilir; binlik ayırıcı yoktur.</summary>
	private static bool TryParseNumber(string text, out double number) =>
		double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
		&& double.IsFinite(number);
}

/// <summary>Kartta basılabilen tek değer (emoji, puan ya da var/yok). Seçili değerin rengi değer anlamı taşımaz.</summary>
public partial class ValueOption(double value, string label, double fontSize) : ObservableObject
{
	public double Value { get; } = value;

	public string Label { get; } = label;

	public double FontSize { get; } = fontSize;

	[ObservableProperty]
	public partial bool IsSelected { get; set; }
}
