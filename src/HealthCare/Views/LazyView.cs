namespace HealthCare.Views;

/// <summary>
/// İçeriğini ancak <see cref="When"/> ilk kez doğru olduğunda kurar; sonra yalnızca gösterip gizler.
/// Android'de IsVisible="False" olan bir düğme de gerçek görünüm olarak kuruluyor. Kartlarda çoğu zaman gizli duran
/// "Değiştir", "Vazgeç", "Onayla" ve süre tekerleği her kart açılışında boşuna kuruluyordu; telefonda Günlük
/// ekranının çizilmesi bunlar yüzünden ~220 ms uzuyordu (2026-12-11 ölçümü).
/// </summary>
[ContentProperty(nameof(Template))]
public class LazyView : ContentView
{
	public static readonly BindableProperty WhenProperty = BindableProperty.Create(
		nameof(When), typeof(bool), typeof(LazyView), false,
		propertyChanged: (bindable, _, _) => ((LazyView)bindable).Update());

	private DataTemplate? _template;

	public LazyView() => IsVisible = false;

	public bool When
	{
		get => (bool)GetValue(WhenProperty);
		set => SetValue(WhenProperty, value);
	}

	public DataTemplate? Template
	{
		get => _template;
		set
		{
			_template = value;
			// XAML'de bağlama, şablon atanmadan önce de değerini verebilir; o durumda kurulum burada yapılır.
			Update();
		}
	}

	private void Update()
	{
		if (When && Content is null && _template is not null)
			Content = (View)_template.CreateContent();
		IsVisible = When;
	}
}
