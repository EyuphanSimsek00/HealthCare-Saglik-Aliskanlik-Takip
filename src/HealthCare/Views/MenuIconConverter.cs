using System.Globalization;

namespace HealthCare.Views;

/// <summary>
/// Yan menü maddesinin başlığından simgesini verir (modern ek 5). Shell'in kendi simge alanı resim istiyor; emoji
/// yazı olarak kalsın, renkli çizilsin diye başlıktan eşlenir. Bilinmeyen başlıkta simge boş kalır.
/// </summary>
public class MenuIconConverter : IValueConverter
{
	private static readonly Dictionary<string, string> Icons = new()
	{
		["Bugün"] = "🏠",
		["Geçmiş"] = "📅",
		["Kalem geçmişi"] = "📈",
		["Ayarlar"] = "⚙️",
	};

	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is string title ? Icons.GetValueOrDefault(title, "") : "";

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
