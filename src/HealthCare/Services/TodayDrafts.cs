using HealthCare.ViewModels;

namespace HealthCare.Services;

/// <summary>
/// Ana ekranın kaydedilmemiş değerlerini sayfa yeniden kurulana kadar tutar. Bugün sayfası kaybolurken yazar, yeni
/// kurulan sayfa ilk yüklemede alır. Yalnızca bellekte: Android uygulamayı kapatırsa kaybolur; telefona yazmak
/// ayrı ve büyük bir iş olurdu, çıkıştaki soru zaten bunu hatırlatıyor.
/// </summary>
public sealed class TodayDrafts
{
	private DateTime _date;
	private IReadOnlyDictionary<int, CardDraft> _cards = new Dictionary<int, CardDraft>();
	private string _note = "";

	/// <summary>Sayfanın o anki kaydedilmemiş değerleri; öncekilerin yerine geçer.</summary>
	public void Keep(DateTime date, IReadOnlyDictionary<int, CardDraft> cards, string note)
	{
		_date = date;
		_cards = cards;
		_note = note;
	}

	/// <summary>
	/// Tutulanları verir, depoyu boşaltmaz: yeni sayfa kartlarını kurmayı bitirince <see cref="Clear"/> çağırır; kurulum
	/// yarıda kalırsa (hata ya da sayfa hemen kapandı) değerler kaybolmasın. Gün değiştiyse boş döner: dünkü değer
	/// bugüne kaydedilmesin.
	/// </summary>
	public (IReadOnlyDictionary<int, CardDraft> Cards, string Note) Peek(DateTime today) =>
		_date == today ? (_cards, _note) : (new Dictionary<int, CardDraft>(), "");

	/// <summary>Değerler bir sayfaya geçti ya da sayfa hâlâ elinde tutuyor; sonradan kaydedilen bir değer yeniden belirmesin.</summary>
	public void Clear() => Keep(default, new Dictionary<int, CardDraft>(), "");
}
