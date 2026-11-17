using System.Globalization;

namespace HealthCare.Views;

/// <summary>
/// Saat ve dakika tekerleği; "Klavyeyle gir" ile iki sayı kutusuna geçilir.
/// Saat seçiminde (0-23, ":" ayıracı) ve süre girişinde (0-24, "sa"/"dk", dakika 5'er) kullanılır.
/// </summary>
public class HourMinuteWheel : ContentView
{
	public static readonly BindableProperty HoursProperty = BindableProperty.Create(
		nameof(Hours), typeof(int), typeof(HourMinuteWheel), 0, BindingMode.TwoWay,
		propertyChanged: (b, _, _) => ((HourMinuteWheel)b).SyncFromValues());

	public static readonly BindableProperty MinutesProperty = BindableProperty.Create(
		nameof(Minutes), typeof(int), typeof(HourMinuteWheel), 0, BindingMode.TwoWay,
		propertyChanged: (b, _, _) => ((HourMinuteWheel)b).SyncFromValues());

	public static readonly BindableProperty MaxHoursProperty = BindableProperty.Create(
		nameof(MaxHours), typeof(int), typeof(HourMinuteWheel), 23,
		propertyChanged: (b, _, _) => ((HourMinuteWheel)b).Rebuild());

	public static readonly BindableProperty MinuteStepProperty = BindableProperty.Create(
		nameof(MinuteStep), typeof(int), typeof(HourMinuteWheel), 1,
		propertyChanged: (b, _, _) => ((HourMinuteWheel)b).Rebuild());

	/// <summary>Süre görünümü: tekerleklerin yanında "sa"/"dk" yazar, saatler başında sıfırsız gösterilir.</summary>
	public static readonly BindableProperty IsDurationProperty = BindableProperty.Create(
		nameof(IsDuration), typeof(bool), typeof(HourMinuteWheel), false,
		propertyChanged: (b, _, _) => ((HourMinuteWheel)b).Rebuild());

	private readonly WheelPicker _hourWheel = new() { WidthRequest = 72 };
	private readonly WheelPicker _minuteWheel = new() { WidthRequest = 72 };
	private readonly Label _hourSuffix = Suffix();
	private readonly Label _minuteSuffix = Suffix();
	private readonly Label _separator = new() { Text = ":", FontSize = 22, FontFamily = "MontserratSemibold", VerticalOptions = LayoutOptions.Center };
	private readonly Entry _hourEntry = NumberEntry();
	private readonly Entry _minuteEntry = NumberEntry();
	private readonly Label _keyboardHint;
	private readonly HorizontalStackLayout _wheels;
	private readonly HorizontalStackLayout _keyboard;
	private readonly Button _toggle;
	private bool _syncing;
	private bool _applying; // klavyeden uygulanırken kutuların yazısı yeniden yazılmaz
	private (int Hours, int Minutes) _beforeKeyboard; // geçersiz yazıda bu değere dönülür

	public HourMinuteWheel()
	{
		_hourWheel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(WheelPicker.SelectedIndex) && !_syncing)
				Hours = _hourWheel.SelectedIndex;
		};
		_minuteWheel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(WheelPicker.SelectedIndex) && !_syncing)
				Minutes = _minuteWheel.SelectedIndex * MinuteStep;
		};

		_wheels = new HorizontalStackLayout
		{
			Spacing = 6,
			Children = { _hourWheel, _hourSuffix, _separator, _minuteWheel, _minuteSuffix },
		};

		// Geçerli değer yazıldığı anda uygulanır; geçersiz değer kutudan çıkınca geri alınır.
		_hourEntry.TextChanged += (_, _) => ApplyKeyboard(revertInvalid: false);
		_minuteEntry.TextChanged += (_, _) => ApplyKeyboard(revertInvalid: false);
		_hourEntry.Unfocused += (_, _) => ApplyKeyboard();
		_minuteEntry.Unfocused += (_, _) => ApplyKeyboard();
		_hourEntry.Completed += (_, _) => ApplyKeyboard();
		_minuteEntry.Completed += (_, _) => ApplyKeyboard();
		// Boş Label Android'de yine bir satır yer kaplıyor; uyarı yalnızca metni varken görünür.
		_keyboardHint = new Label { FontSize = 13, TextColor = (Color)Application.Current!.Resources["TextSecondary"], IsVisible = false };
		_keyboard = new HorizontalStackLayout
		{
			Spacing = 6,
			IsVisible = false,
			// Kutular diğer giriş kutuları gibi InputField çerçevesinde; Android'in alt çizgisi kaldırıldı (MauiProgram).
			Children = { InputBox(_hourEntry), new Label { Text = ":", FontSize = 22, VerticalOptions = LayoutOptions.Center }, InputBox(_minuteEntry) },
		};

		_toggle = new Button
		{
			Text = "Klavyeyle gir",
			BackgroundColor = Colors.Transparent,
			Padding = new Thickness(0),
			HorizontalOptions = LayoutOptions.Start,
		};
		// Renk bulunduğu sayfanın alanından gelir (AreaTheme): Sağlık'ta mercan.
		_toggle.SetDynamicResource(Button.TextColorProperty, "AreaStrong");
		_toggle.Clicked += (_, _) => ToggleKeyboard();

		Content = new VerticalStackLayout
		{
			Spacing = 2,
			Children = { _wheels, _keyboard, _keyboardHint, _toggle },
		};
		Rebuild();
	}

	public int Hours
	{
		get => (int)GetValue(HoursProperty);
		set => SetValue(HoursProperty, value);
	}

	public int Minutes
	{
		get => (int)GetValue(MinutesProperty);
		set => SetValue(MinutesProperty, value);
	}

	public int MaxHours
	{
		get => (int)GetValue(MaxHoursProperty);
		set => SetValue(MaxHoursProperty, value);
	}

	public int MinuteStep
	{
		get => (int)GetValue(MinuteStepProperty);
		set => SetValue(MinuteStepProperty, value);
	}

	public bool IsDuration
	{
		get => (bool)GetValue(IsDurationProperty);
		set => SetValue(IsDurationProperty, value);
	}

	private void Rebuild()
	{
		var step = Math.Max(1, MinuteStep);
		var hourFormat = IsDuration ? "0" : "00";
		_syncing = true;
		_hourWheel.Items = Enumerable.Range(0, MaxHours + 1).Select(h => h.ToString(hourFormat, CultureInfo.InvariantCulture)).ToList();
		_minuteWheel.Items = Enumerable.Range(0, 60 / step).Select(i => (i * step).ToString("00", CultureInfo.InvariantCulture)).ToList();
		_syncing = false;
		_hourSuffix.Text = "sa";
		_minuteSuffix.Text = "dk";
		_hourSuffix.IsVisible = _minuteSuffix.IsVisible = IsDuration;
		_separator.IsVisible = !IsDuration;
		SyncFromValues();
	}

	/// <summary>Hours/Minutes dışarıdan değişince tekerlekler ve kutular güncellenir.</summary>
	private void SyncFromValues()
	{
		var step = Math.Max(1, MinuteStep);
		_syncing = true;
		_hourWheel.SelectedIndex = Math.Clamp(Hours, 0, MaxHours);
		_minuteWheel.SelectedIndex = Math.Clamp((int)Math.Round(Minutes / (double)step), 0, 60 / step - 1);
		if (!_applying)
		{
			_hourEntry.Text = Hours.ToString(CultureInfo.InvariantCulture);
			_minuteEntry.Text = Minutes.ToString("00", CultureInfo.InvariantCulture);
		}
		_syncing = false;
	}

	private void ToggleKeyboard()
	{
		var toKeyboard = !_keyboard.IsVisible;
		if (!toKeyboard)
		{
			ApplyKeyboard();
			// Tekerleğe dönünce dakika en yakın adıma oturur.
			var step = Math.Max(1, MinuteStep);
			var snapped = Math.Min((int)Math.Round(Minutes / (double)step) * step, 60 - step);
			if (snapped != Minutes)
				Minutes = snapped;
		}
		_keyboard.IsVisible = toKeyboard;
		_wheels.IsVisible = !toKeyboard;
		SetHint("");
		_toggle.Text = toKeyboard ? "Tekerlekle seç" : "Klavyeyle gir";
		if (toKeyboard)
		{
			_beforeKeyboard = (Hours, Minutes);
			_hourEntry.Focus();
		}
	}

	/// <summary>Kutulardaki değer geçerliyse uygulanır; değilse önceki değere dönülür.</summary>
	private void ApplyKeyboard(bool revertInvalid = true)
	{
		if (_syncing || !_keyboard.IsVisible)
			return;
		var hoursOk = int.TryParse(_hourEntry.Text, out var h) && h >= 0 && h <= MaxHours;
		var minutesOk = int.TryParse(_minuteEntry.Text, out var m) && m >= 0 && m <= 59;
		if (hoursOk && minutesOk)
		{
			SetHint("");
			_applying = true;
			Hours = h;
			Minutes = m;
			_applying = false;
			return;
		}

		SetHint($"Saat 0-{MaxHours}, dakika 0-59 arasında olmalıdır.");
		// Yazım sırasında uygulanmış ara değer (ör. "25" yazılırken "2") kaydedilmesin.
		_applying = true;
		(Hours, Minutes) = _beforeKeyboard;
		_applying = false;
		if (revertInvalid)
			SyncFromValues();
	}

	private void SetHint(string text)
	{
		_keyboardHint.Text = text;
		_keyboardHint.IsVisible = text.Length > 0;
	}

	private static Label Suffix() =>
		new() { FontSize = 15, VerticalOptions = LayoutOptions.Center, TextColor = (Color)Application.Current!.Resources["TextSecondary"] };

	private static Entry NumberEntry() =>
		new() { Keyboard = Keyboard.Numeric, MaxLength = 2, WidthRequest = 56, FontSize = 22, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };

	private static Border InputBox(Entry entry) =>
		new() { Style = (Style)Application.Current!.Resources["InputField"], Padding = new Thickness(4, 0), Content = entry };
}
