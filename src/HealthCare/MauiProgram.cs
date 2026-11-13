using HealthCare.Core.Data;
using HealthCare.Core.Services;
using HealthCare.Pages;
using HealthCare.Services;
using HealthCare.ViewModels;
using Microsoft.Extensions.Logging;

namespace HealthCare;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("Montserrat-Regular.ttf", "MontserratRegular");
				fonts.AddFont("Montserrat-SemiBold.ttf", "MontserratSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		// Veri yalnızca telefonda: uygulamanın kendi klasöründe tek SQLite dosyası.
		var databasePath = Path.Combine(FileSystem.AppDataDirectory, "healthcare.db3");
		builder.Services.AddSingleton(_ => new HealthCareDatabase(databasePath));
		builder.Services.AddSingleton<TrackItemService>();
		builder.Services.AddSingleton<EntryService>();
		builder.Services.AddSingleton<ChartService>();
		builder.Services.AddSingleton<AppSettings>();

		builder.Services.AddTransient<TodayPage>();
		builder.Services.AddTransient<TodayViewModel>();
		builder.Services.AddTransient<AddItemPage>();
		builder.Services.AddTransient<AddItemViewModel>();
		builder.Services.AddTransient<DayFlowPage>();
		builder.Services.AddTransient<DayFlowViewModel>();
		builder.Services.AddTransient<EditEntryPage>();
		builder.Services.AddTransient<EditEntryViewModel>();
		builder.Services.AddTransient<NotesPage>();
		builder.Services.AddTransient<NotesViewModel>();
		builder.Services.AddTransient<HistoryPage>();
		builder.Services.AddTransient<HistoryViewModel>();
		builder.Services.AddTransient<ItemHistoryPage>();
		builder.Services.AddTransient<ItemHistoryViewModel>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<SettingsViewModel>();
		builder.Services.AddTransient<EditItemPage>();
		builder.Services.AddTransient<EditItemViewModel>();

		return builder.Build();
	}
}
