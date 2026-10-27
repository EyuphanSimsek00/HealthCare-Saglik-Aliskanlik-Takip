namespace HealthCare.Services;

/// <summary>Kullanıcının detay ayarları; telefonda (Preferences) saklanır.</summary>
public class AppSettings
{
	private const string ScrollToTopKey = "ScrollToTopAfterSave";

	/// <summary>Kaydettikten sonra ana ekran en üste dönsün mü. Varsayılan kapalı: ekran olduğu yerde kalır.</summary>
	public bool ScrollToTopAfterSave
	{
		get => Preferences.Default.Get(ScrollToTopKey, false);
		set => Preferences.Default.Set(ScrollToTopKey, value);
	}
}
