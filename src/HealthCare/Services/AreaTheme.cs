using HealthCare.Core.Models;

namespace HealthCare.Services;

/// <summary>
/// Sayfayı seçili alanın rengine boyar: <c>services:AreaTheme.Area="{Binding SelectedArea}"</c>.
/// Renkler sayfanın kendi kaynaklarına yazılır, uygulamanın geneline değil. Böylece yalnızca o sayfa ve içindeki parçalar
/// (değer çipleri, tekerlek) mercana döner; Geçmiş gibi iki alanı birlikte gösteren sayfalar varsayılan yeşilde kalır.
/// Sayfadaki renkler <c>{DynamicResource AreaAccent}</c> gibi kullanılmalı; StaticResource bir kez okunur ve değişmez.
/// </summary>
public static class AreaTheme
{
	// Sayfanın kullandığı anahtar → Günlük'te ve Sağlık'ta okunacak renk (Colors.xaml).
	private static readonly (string Key, string Daily, string Health)[] Keys =
	[
		("AreaAccent", "Primary", "HealthAccent"),
		("AreaOnAccent", "OnPrimary", "HealthOnAccent"),
		("AreaStrong", "PrimaryStrong", "HealthStrong"),
		("AreaSoft", "PrimarySoft", "HealthSoft"),
		("AreaBackground", "PageBackground", "HealthBackground"),
		("AreaEdge", "CardEdgeDark", "HealthEdge"),
	];

	// Varsayılan Günlük: uygulama genelindeki Area* anahtarları zaten yeşil (SetAppDefaults), o yüzden ilk değer Günlük'se
	// yazmaya gerek yok. Yalnızca sayfa ve görünümlere bağlanır; kendi kaynakları olmayan bir şeye bağlanırsa sessizce geçilir.
	public static readonly BindableProperty AreaProperty = BindableProperty.CreateAttached(
		"Area", typeof(Area), typeof(AreaTheme), Area.Daily,
		propertyChanged: (bindable, _, newValue) =>
		{
			if (bindable is VisualElement element)
				Apply(element.Resources, (Area)newValue);
		});

	public static Area GetArea(BindableObject view) => (Area)view.GetValue(AreaProperty);

	public static void SetArea(BindableObject view, Area value) => view.SetValue(AreaProperty, value);

	/// <summary>
	/// Uygulama açılışında Area* anahtarlarına Günlük renklerini yazar. Temasız sayfalar (Geçmiş vb.) ve paylaşılan stiller
	/// bu varsayılanı kullanır. Renkler Colors.xaml'da bir kez yazılı kalsın diye burada kopyalanır.
	/// </summary>
	public static void SetAppDefaults(ResourceDictionary appResources) => Apply(appResources, Area.Daily, appResources);

	private static void Apply(ResourceDictionary target, Area area, ResourceDictionary? source = null)
	{
		source ??= Application.Current!.Resources;
		foreach (var (key, daily, health) in Keys)
			target[key] = source[area == Area.Health ? health : daily];
	}
}
