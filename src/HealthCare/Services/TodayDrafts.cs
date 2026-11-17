using HealthCare.ViewModels;

namespace HealthCare.Services;

/// <summary>
/// Ana ekranın kaydedilmemiş değerlerini sayfa yeniden kurulana kadar tutar. Bugün sayfası kaybolurken yazar, yeni
/// kurulan sayfa ilk yüklemede alır. Yalnızca bellekte: Android uygulamayı kapatırsa kaybolur (kullanıcı kararı).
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
	/// Tutulanları verir ve depoyu boşaltır; bir kez kullanılsın, sonradan kaydedilmiş bir değer yeniden belirmesin.
	/// Gün değiştiyse boş döner: dünkü değer bugüne kaydedilmesin (kullanıcı kararı).
	/// </summary>
	public (IReadOnlyDictionary<int, CardDraft> Cards, string Note) Take(DateTime today)
	{
		var result = _date == today ? (_cards, _note) : (new Dictionary<int, CardDraft>(), "");
		Keep(default, new Dictionary<int, CardDraft>(), "");
		return result;
	}
}
