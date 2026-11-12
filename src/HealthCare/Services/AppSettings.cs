using HealthCare.Core.Models;

namespace HealthCare.Services;

/// <summary>Kullanıcının detay ayarları; telefonda (Preferences) saklanır.</summary>
public class AppSettings
{
	private const string ScrollToTopKey = "ScrollToTopAfterSave";
	private const string LastAreaKey = "LastArea";

	/// <summary>Ana ekranda en son seçilen alan; uygulama bununla açılır. Sayı olarak saklanır (enum sırası değişmez).</summary>
	public Area LastArea
	{
		get
		{
			var stored = (Area)Preferences.Default.Get(LastAreaKey, (int)Area.Daily);
			return Enum.IsDefined(stored) ? stored : Area.Daily;
		}
		set => Preferences.Default.Set(LastAreaKey, (int)value);
	}

	/// <summary>Kaydettikten sonra ana ekran en üste dönsün mü. Varsayılan kapalı: ekran olduğu yerde kalır.</summary>
	public bool ScrollToTopAfterSave
	{
		get => Preferences.Default.Get(ScrollToTopKey, false);
		set => Preferences.Default.Set(ScrollToTopKey, value);
	}
}
