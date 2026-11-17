using HealthCare.Core.Models;

namespace HealthCare.Views;

/// <summary>
/// Kalem simgesi seçici: Kalem ekle ve Kalemi düzenle birlikte kullanır. <see cref="SelectedIcon"/> iki yönlü bağlanır.
/// Seçili simge alanın rengini alır (AreaTheme); listede olmayan bir simge seçiliyse hiçbiri işaretli görünmez.
/// </summary>
public class IconPicker : ContentView
{
	public static readonly BindableProperty SelectedIconProperty = BindableProperty.Create(
		nameof(SelectedIcon), typeof(string), typeof(IconPicker), null, BindingMode.TwoWay,
		propertyChanged: (bindable, _, _) => ((IconPicker)bindable).Refresh());

	private readonly List<(string Icon, Border Chip)> _chips = [];

	public IconPicker()
	{
		var wrap = new WrapLayout();
		foreach (var icon in ItemIcons.Choices)
		{
			// Görünüm ortak Chip stilinden (değer çipleri ve hazır kalem çipleriyle aynı); burada yalnızca kare genişlik.
			var chip = new Border
			{
				Style = (Style)Application.Current!.Resources["Chip"],
				WidthRequest = 48,
				Padding = new Thickness(0),
				Content = new Label
				{
					Text = icon,
					FontSize = 22,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
				},
			};
			var tap = new TapGestureRecognizer();
			// Seçili olana yeniden dokunmak seçimi kaldırır: yanlışlıkla seçilen simgeden baş harfe dönebilmek için.
			tap.Tapped += async (_, _) =>
			{
				SelectedIcon = SelectedIcon == icon ? null : icon;
				// Seçilen çip değer çipleri gibi kısaca büyüyüp döner (modern ek 3).
				if (SelectedIcon == icon)
				{
					await chip.ScaleToAsync(1.08, 90, Easing.CubicOut);
					await chip.ScaleToAsync(1, 110, Easing.CubicIn);
				}
			};
			SemanticProperties.SetHint(chip, "Seçmek ya da seçimi kaldırmak için dokun");
			chip.GestureRecognizers.Add(tap);

			_chips.Add((icon, chip));
			wrap.Children.Add(chip);
		}
		Content = wrap;
		Refresh();
	}

	public string? SelectedIcon
	{
		get => (string?)GetValue(SelectedIconProperty);
		set => SetValue(SelectedIconProperty, value);
	}

	// Renkler hep kaynak anahtarıyla verilir (düz renk atanmaz); böylece sayfa Sağlık'a geçince seçili olan da mercana döner.
	private void Refresh()
	{
		foreach (var (icon, chip) in _chips)
		{
			var selected = icon == SelectedIcon;
			// Ekran okuyucu seçili olanı renkten anlayamaz; açıklamada söylenir.
			SemanticProperties.SetDescription(chip, selected ? $"Simge {icon}, seçili" : $"Simge {icon}");
			chip.SetDynamicResource(BackgroundColorProperty, selected ? "AreaAccent" : "AreaBackground");
			chip.SetDynamicResource(Border.StrokeProperty, selected ? "AreaAccent" : "AreaEdge");
		}
	}
}
