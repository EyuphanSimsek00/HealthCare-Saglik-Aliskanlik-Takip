using HealthCare.Pages;

namespace HealthCare;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(AddItemPage), typeof(AddItemPage));
		Routing.RegisterRoute(nameof(DayFlowPage), typeof(DayFlowPage));
		Routing.RegisterRoute(nameof(EditEntryPage), typeof(EditEntryPage));
		Routing.RegisterRoute(nameof(NotesPage), typeof(NotesPage));
		Routing.RegisterRoute(nameof(EditItemPage), typeof(EditItemPage));
	}

	/// <summary>
	/// Yan menü açıkken geri tuşu yalnızca menüyü kapatır. MAUI bunu kendisi yapmıyor: Bugün'de basış uygulamayı
	/// kapatıyor (kaydedilmemiş değerler kayboluyordu), diğer sayfalarda menü açık kalıp Bugün'e gidiliyordu
	/// (2026-11-18 telefonda görüldü). Menü kapalıyken her sayfa kendi geri davranışını sürdürür.
	/// </summary>
	protected override bool OnBackButtonPressed()
	{
		if (FlyoutIsPresented)
		{
			FlyoutIsPresented = false;
			return true;
		}
		return base.OnBackButtonPressed();
	}
}
