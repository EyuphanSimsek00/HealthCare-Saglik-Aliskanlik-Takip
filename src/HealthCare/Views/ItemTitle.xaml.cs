namespace HealthCare.Views;

/// <summary>Kalem başlığı: simge kutusu + ad (+ isteğe bağlı alt satır) + sağda kısa ipucu. Değerleri dışarıdan bağlanır.</summary>
public partial class ItemTitle : ContentView
{
	public static readonly BindableProperty IconProperty = BindableProperty.Create(nameof(Icon), typeof(string), typeof(ItemTitle), "");

	public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(ItemTitle), "");

	public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
		nameof(Subtitle), typeof(string), typeof(ItemTitle), "",
		propertyChanged: (bindable, _, _) => ((ItemTitle)bindable).OnPropertyChanged(nameof(HasSubtitle)));

	public static readonly BindableProperty HintProperty = BindableProperty.Create(
		nameof(Hint), typeof(string), typeof(ItemTitle), "",
		propertyChanged: (bindable, _, _) => ((ItemTitle)bindable).OnPropertyChanged(nameof(HasHint)));

	public ItemTitle()
	{
		InitializeComponent();
	}

	public string Icon
	{
		get => (string)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	/// <summary>Adın altındaki ince satır; ilaçta doz. Boşsa yer kaplamaz.</summary>
	public string Subtitle
	{
		get => (string)GetValue(SubtitleProperty);
		set => SetValue(SubtitleProperty, value);
	}

	public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

	/// <summary>Sağdaki kısa ipucu ("Günde bir"); boşsa görünmez.</summary>
	public string Hint
	{
		get => (string)GetValue(HintProperty);
		set => SetValue(HintProperty, value);
	}

	public bool HasHint => !string.IsNullOrWhiteSpace(Hint);
}
