using HealthCare.ViewModels;

namespace HealthCare.Views;

public partial class ItemValueInput : ContentView
{
	public ItemValueInput()
	{
		using var perf = HealthCare.Services.PerfLog.Measure("  Kart girişi kuruldu (XAML)"); // GEÇİCİ ölçüm
		InitializeComponent();
	}

	// Kurulan girişin hangi kart için olduğu: aynı kart yeniden bağlanırsa giriş baştan kurulmasın.
	private ItemCardViewModel? _builtFor;

	// Tansiyonda "İleri" tuşuyla geçilecek kutu; kalıptan kurulduğu için x:Name ile alanı oluşmuyor.
	private Entry? _bpLowEntry;

	/// <summary>
	/// Kart bağlanınca yalnızca o kalemin tipine uyan giriş kalıbı kurulur. Kalemin tipi kart boyunca değişmez
	/// (tip değişirse kalem yeniden yüklenir ve yeni kart gelir), o yüzden bir kez kurmak yeterli.
	/// </summary>
	protected override void OnBindingContextChanged()
	{
		base.OnBindingContextChanged();
		var card = BindingContext as ItemCardViewModel;
		if (ReferenceEquals(card, _builtFor))
			return;
		_builtFor = card;
		_bpLowEntry = null;
		InputHost.Content = card is null ? null : Build(InputTemplateFor(card));
		DurationHost.Content = card is { ShowDuration: true } ? Build("DurationInput") : null;
		if (card is { ShowBloodPressure: true } && InputHost.Content is Grid bp)
			_bpLowEntry = bp.Children.OfType<Border>().Last().Content is Grid low ? low.Children.OfType<Entry>().FirstOrDefault() : null;
	}

	/// <summary>Tipe göre kalıp adı; seçim mantığı modeldeki Show... bayraklarıyla aynı.</summary>
	private static string? InputTemplateFor(ItemCardViewModel card) => card switch
	{
		{ ShowListOptions: true } => "ListInput",
		{ ShowNumber: true } => "NumberInput",
		{ ShowBloodPressure: true } => "BloodPressureInput",
		{ ShowText: true } => "TextInput",
		{ ShowOptions: true } => "OptionsInput",
		_ => null, // süre kendi yerinde kurulur
	};

	private View? Build(string? key) =>
		key is not null && Resources.TryGetValue(key, out var template) ? (View)((DataTemplate)template).CreateContent() : null;

	// Büyük değeri yazıp klavyede "İleri"ye basınca imleç Küçük kutusuna geçsin; telefonda kendiliğinden geçmiyordu.
	private void OnBpHighCompleted(object? sender, EventArgs e) => _bpLowEntry?.Focus();

	// Çipe dokununca kısa animasyon; seçim işini çipin komutu yapar.
	private void OnChipTapped(object? sender, TappedEventArgs e)
	{
		if (sender is VisualElement chip)
			_ = Pop.RunAsync(chip);
	}
}
