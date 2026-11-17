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
	/// Boş kutuda + 1, − 0 yazar (0 elle yazmadan girilebilsin). Yanlışlıkla basılan düğmenin geri alınması
	/// <see cref="NumberStepper"/>'da. Okunamayan yazıya dokunulmaz; kullanıcının yazdığı bir şey sessizce silinmesin.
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

		var formatted = Math.Max(0, value + delta).ToString(CultureInfo.InvariantCulture);
		if (!trimmed.Contains('.'))
			formatted = formatted.Replace('.', ',');
		return formatted.Length > maxLength ? original : formatted;
	}
}

/// <summary>
/// Bir sayı kutusunun − / + düğmeleri. Boş kutudan başlanıp yalnızca düğmelerle oynanırsa başlangıca dönünce kutu yeniden
/// boşalır, Kaydet de kaybolur; 0 kalsaydı değer girilmiş sayılırdı (kullanıcı kararı, 2026-11-18):
/// + ile başlandıysa 0'a inen − (+ − , + + − −), − ile başlandıysa (kutu 0) basılan + kutuyu boşaltır.
/// Kayıtlı ya da elle yazılmış bir değerden geri sayarken 2 → 1 → 0 olağan iner. Kutu arada elle değiştirilirse
/// bu "boştan başladı" bilgisi unutulur. Her sayı kutusunun kendi örneği olur.
/// </summary>
public sealed class NumberStepper
{
	// Kutu boştan düğmelerle doldurulduysa son düğmenin yazdığı değer ve ilk düğmenin yönü (+1 ya da −1).
	// Kutudaki yazı _last'tan farklıysa kullanıcı elle değiştirmiş demektir.
	private string? _last;
	private int _startedWith;

	public string Step(string? text, int delta, int maxLength = int.MaxValue)
	{
		var current = text?.Trim() ?? "";
		if (current.Length == 0)
			_startedWith = Math.Sign(delta);
		else if (_last is null || current != _last)
			_startedWith = 0;

		var result = NumberStep.Apply(text, delta, maxLength);

		// Boştan yalnızca düğmelerle gelinen değerler tam sayı yazısıdır; "0" ile karşılaştırmak yeter.
		var backToStart = (_startedWith > 0 && delta < 0 && result == "0")
			|| (_startedWith < 0 && delta > 0 && current == "0");
		if (backToStart)
		{
			_startedWith = 0;
			result = "";
		}
		_last = _startedWith != 0 ? result : null;
		return result;
	}

	/// <summary>
	/// Kutu düğmeler dışında bir yoldan değişti (elle yazıldı, kayıtlı değer yüklendi, kayıttan sonra boşaldı): artık
	/// boştan düğmelerle başlamış sayılmaz. Yazı karşılaştırması bunu her zaman yakalayamaz; aynı yazı geri gelebilir.
	/// </summary>
	public void Reset()
	{
		_last = null;
		_startedWith = 0;
	}
}
