using System.Globalization;

namespace HealthCare.Core.Models;

/// <summary>
/// Sayı kutusunun yanındaki − / + düğmeleri. Değer 1 artar ya da azalır; ondalıklı değerde kesir korunur (72,5 → 73,5),
/// çünkü kullanıcı çoğunlukla aynı ölçümü bir birim oynatmak istiyor. Sayı kalemi eksi değer almadığı için 0'ın altına inilmez.
/// </summary>
public static class NumberStep
{
	/// <summary>
	/// Kutudaki yazıya adımı uygular. Boş kutuda + 1 yazar, − bir şey yapmaz. Okunamayan yazıya dokunulmaz;
	/// kullanıcının yazdığı bir şey sessizce silinmesin. Ayırıcı olarak kullanıcı nokta yazdıysa nokta, yoksa virgül kullanılır.
	/// </summary>
	public static string Apply(string? text, int delta)
	{
		var trimmed = text?.Trim() ?? "";
		if (trimmed.Length == 0)
			return delta > 0 ? delta.ToString(CultureInfo.InvariantCulture) : "";

		// decimal: 0,1 gibi değerlerde double'ın 73,30000001 gibi artıkları çıkmasın.
		if (!decimal.TryParse(trimmed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
			return text ?? "";

		var result = Math.Max(0, value + delta);
		var formatted = result.ToString(CultureInfo.InvariantCulture);
		return trimmed.Contains('.') ? formatted : formatted.Replace('.', ',');
	}
}
