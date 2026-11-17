namespace HealthCare.Pages;

/// <summary>
/// Yan menüden açılan üst düzey sayfa (Geçmiş, Kalem geçmişi, Ayarlar).
/// Geri tuşu uygulamayı kapatmaz, ana ekrana (Bugün) döner.
/// </summary>
public class TopLevelPage : ContentPage
{
	protected override bool OnBackButtonPressed()
	{
		Dispatcher.Dispatch(async () =>
		{
			// Geri tuşuna art arda basılınca ya da başka bir geçiş sürerken gezinme hata verebilir; bu durumda olduğu yerde
			// kalmak yeterli. Hata burada yakalanmazsa (olay işleyicisi gibi çalışıyor) uygulama kapanır.
			try
			{
				await Shell.Current.GoToAsync("//TodayPage");
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Ana ekrana dönülemedi: {ex}");
			}
		});
		return true;
	}
}
