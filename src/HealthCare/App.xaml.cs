using HealthCare.Core.Data;
using Microsoft.Extensions.DependencyInjection;

namespace HealthCare;

public partial class App : Application
{
	private readonly HealthCareDatabase _database;

	public App(HealthCareDatabase database)
	{
		InitializeComponent();
		HealthCare.Services.AreaTheme.SetAppDefaults(Resources);
		// İlk sürümde koyu mod yok: telefon koyu moddayken de açık tema kullanılır.
		UserAppTheme = AppTheme.Light;
		_database = database;
	}

	protected override async void OnStart()
	{
		// Tabloları oluşturur; ilk açılışta hazır kalemleri ekler.
		await _database.InitAsync();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}