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
}
