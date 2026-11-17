namespace HealthCare.Services;

/// <summary>
/// Giriş kutusuna odaklanınca çevresindeki kutunun (InputField stili) kenarı alan rengine döner; çıkınca eski rengine.
/// Android'in alt çizgisini kaldırdığımız için (MauiProgram) hangi kutuya yazıldığı ancak böyle belli oluyor.
/// Entry ve Editor'ün genel stilinde açılır; kutu yoksa (üstte Border yoksa) hiçbir şey yapmaz.
/// </summary>
public static class InputFocus
{
	public static readonly BindableProperty HighlightProperty = BindableProperty.CreateAttached(
		"Highlight", typeof(bool), typeof(InputFocus), false,
		propertyChanged: (bindable, _, newValue) =>
		{
			if (bindable is not VisualElement input)
				return;
			input.Focused -= OnFocused;
			input.Unfocused -= OnUnfocused;
			if ((bool)newValue)
			{
				input.Focused += OnFocused;
				input.Unfocused += OnUnfocused;
			}
		});

	public static bool GetHighlight(BindableObject view) => (bool)view.GetValue(HighlightProperty);

	public static void SetHighlight(BindableObject view, bool value) => view.SetValue(HighlightProperty, value);

	private static void OnFocused(object? sender, FocusEventArgs e) => PaintBox(sender, "AreaAccent");

	private static void OnUnfocused(object? sender, FocusEventArgs e) => PaintBox(sender, "AreaEdge");

	// DynamicResource olarak verilir ki odak varken alan değişirse kenar da yeni alanın rengine geçsin.
	// Yalnızca InputField kutusu boyanır: kutusuz bir giriş yanlışlıkla kartın kenarını değiştirmesin.
	private static void PaintBox(object? sender, string key)
	{
		if (Application.Current?.Resources.TryGetValue("InputField", out var style) != true)
			return;
		for (var parent = (sender as Element)?.Parent; parent is not null; parent = parent.Parent)
		{
			if (parent is Border border)
			{
				if (border.Style == style)
					border.SetDynamicResource(Border.StrokeProperty, key);
				return;
			}
		}
	}
}
