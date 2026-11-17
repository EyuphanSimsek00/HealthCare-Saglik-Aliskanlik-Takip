namespace HealthCare.Views;

/// <summary>
/// Seçilen çipin kısaca büyüyüp geri dönmesi (modern ek 3): dokunuşun alındığı hissedilsin. Çipin "seçili" tetikleyicisinin
/// EnterActions'ına konur. Sayfa ilk açılırken zaten seçili gelen çip zıplamasın diye görünür olmadan çalışmaz.
/// </summary>
public class PopAction : TriggerAction<VisualElement>
{
	protected override async void Invoke(VisualElement sender)
	{
		if (!sender.IsLoaded)
			return;
		await sender.ScaleToAsync(1.08, 90, Easing.CubicOut);
		await sender.ScaleToAsync(1, 110, Easing.CubicIn);
	}
}
