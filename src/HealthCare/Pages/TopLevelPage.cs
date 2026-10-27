namespace HealthCare.Pages;

/// <summary>
/// Yan menüden açılan üst düzey sayfa (Geçmiş, Kalem geçmişi, Ayarlar).
/// Geri tuşu uygulamayı kapatmaz, ana ekrana (Bugün) döner.
/// </summary>
public class TopLevelPage : ContentPage
{
	protected override bool OnBackButtonPressed()
	{
		Dispatcher.Dispatch(async () => await Shell.Current.GoToAsync("//TodayPage"));
		return true;
	}
}
