using System.Globalization;

namespace HealthCare.Core.Models;

/// <summary>
/// Sayı kutusundaki yazının okunması ve kutunun yanındaki − / + düğmeleri. Okuma kuralı kaydetme ile düğmelerde aynı
/// olsun diye tek yerde: hem "7,5" hem "7.5" kabul edilir, binlik ayırıcı yoktur.
/// </summary>
public static class NumberStep
{
	public static bool TryParse(string? text, out double number) =>
		double.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
		&& double.IsFinite(number);

	/// <summary>
	/// Değeri 1 artırır ya da azaltır; ondalıklı değerde kesir korunur (72,5 → 73,5), çünkü kullanıcı çoğunlukla aynı
	/// ölçümü bir birim oynatmak istiyor. Sayı kalemi eksi değer almadığı için 0'ın altına inilmez.
	/// Boş kutuda + 1, − 0 yazar; 1'de − kutuyu boşaltır. Böylece yanlışlıkla basılan + tek − ile tam geri alınır
	/// (kutu boşalınca Kaydet de kaybolur; 0 yazsaydı değer girilmiş sayılırdı) ve 0 elle yazmadan girilebilir
	/// (kullanıcı kararı, 2026-11-18). Okunamayan yazıya dokunulmaz; kullanıcının yazdığı bir şey sessizce silinmesin.
	/// Sonuç kutunun alabileceğinden uzunsa da dokunulmaz: kutu fazlasını kırpıp değeri on kat küçültürdü.
	/// Ayırıcı olarak kullanıcı nokta yazdıysa nokta, yoksa virgül kullanılır.
	/// </summary>
	public static string Apply(string? text, int delta, int maxLength = int.MaxValue)
	{
		var original = text ?? "";
		var trimmed = original.Trim();
		if (trimmed.Length == 0)
			return delta > 0 ? delta.ToString(CultureInfo.InvariantCulture) : "0";

		if (!TryParse(trimmed, out _))
			return original;

		// Hesap decimal ile: 0,1 gibi değerlerde double'ın 73,30000001 gibi artıkları çıkmasın.
		decimal value;
		try
		{
			value = decimal.Parse(trimmed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
		}
		catch (OverflowException)
		{
			return original;
		}

		if (delta < 0 && value == 1)
			return "";

		var formatted = Math.Max(0, value + delta).ToString(CultureInfo.InvariantCulture);
		if (!trimmed.Contains('.'))
			formatted = formatted.Replace('.', ',');
		return formatted.Length > maxLength ? original : formatted;
	}
}
