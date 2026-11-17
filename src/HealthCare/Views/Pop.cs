namespace HealthCare.Views;

/// <summary>
/// Dokunulan çipin kısaca büyüyüp geri dönmesi (modern ek 3): dokunuşun alındığı hissedilsin. Yalnızca kullanıcının
/// dokunuşunda çağrılır (çipin Tapped olayından); "Değiştir" ya da önerilen periyot gibi koddan gelen seçimlerde çip
/// zıplamaz. Değer çipleri, hazır kalem çipleri ve simge seçici aynı süreleri kullanır.
/// </summary>
public static class Pop
{
	public static async Task RunAsync(VisualElement element)
	{
		await element.ScaleToAsync(1.08, 90, Easing.CubicOut);
		await element.ScaleToAsync(1, 110, Easing.CubicIn);
	}
}
