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

#if ANDROID
		// Türkçe telefonda (Samsung Klavye) sayı kutusuna ondalık girilemiyordu: MAUI kutuya yalnızca cihaz dilinin
		// ayırıcısı olan virgülü kabul ettiriyor, klavye ise sayı modunda virgülü kapatıp nokta gönderiyor; sonuçta
		// ikisi de yazılamıyordu (2026-11-15, Galaxy M31s). Kutunun hem noktayı hem virgülü kabul etmesini sağlıyorum;
		// okurken ikisi de aynı sayılıyor (ItemCardViewModel.TryParseNumber). Klavye yine sayı klavyesi olarak açılsın
		// diye giriş tipi, karakter süzgeci ayarlandıktan sonra yeniden veriliyor (süzgeç tipi kendi değerine çeviriyor).
		// MAUI giriş tipini değiştiren her ayarda (klavye, kelime önerisi, yazım denetimi, salt okunur) kendi süzgecini
		// geri koyabiliyor; düzeltme sessizce kaybolmasın diye bu ayarların her uygulanışında yeniden yapılıyor.
		foreach (var key in new[] { nameof(IEntry.Keyboard), nameof(IEntry.IsTextPredictionEnabled), nameof(IEntry.IsSpellCheckEnabled), nameof(IEntry.IsReadOnly) })
			Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(key, (handler, entry) =>
			{
				if (entry.Keyboard != Keyboard.Numeric)
					return;
				handler.PlatformView.KeyListener = Android.Text.Method.DigitsKeyListener.GetInstance("0123456789.,");
				handler.PlatformView.SetRawInputType(Android.Text.InputTypes.ClassNumber | Android.Text.InputTypes.NumberFlagDecimal);
			});

		// Android'in giriş kutularının altındaki çizgiyi kaldırıyorum: kutular artık InputField çerçevesi içinde duruyor,
		// çizgi çerçevenin içinde ikinci bir kenar gibi görünüyordu. Çizgi, kutunun arka plan resminin rengi; rengi şeffaf
		// yapmak resmi (ve iç boşluğunu) koruyup yalnızca çizgiyi siler. Odak artık çerçevenin rengiyle gösteriliyor (InputFocus).
		var transparent = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
			handler.PlatformView.BackgroundTintList = transparent);
		Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
			handler.PlatformView.BackgroundTintList = transparent);
		// Seçici (Picker) de Android'de bir yazı kutusu; çerçeveli kutuların yanında çizgili kalmasın. Sağına ▾ işareti
		// konuyor (PickerArrow); uzun bir seçenek adı işaretin altına girmesin diye sağda ona yer bırakılıyor. Dokunma
		// alanı yine kutunun tamamı.
		Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
		{
			var view = handler.PlatformView;
			view.BackgroundTintList = transparent;
			var arrowSpace = (int)(24 * view.Resources!.DisplayMetrics!.Density);
			view.SetPadding(view.PaddingLeft, view.PaddingTop, arrowSpace, view.PaddingBottom);
		});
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
		// Shell, menüden başka sayfaya geçince Bugün sayfasını atıp dönüşte yenisini (ve yeni modelini) kuruyor. Kaydedilmemiş
		// seçimler sayfalar arasında bu tek örnekle taşınır (kullanıcı kararı, 2026-11-18). Modelin kendisi tek örnek
		// yapılamıyor: kart listesi atılan eski sayfaya bağlı kalıyor, liste değişince MAUI o sayfanın silinmiş
		// görünümlerine dokunup çöküyor (2026-11-18 telefonda görüldü).
		builder.Services.AddSingleton<TodayDrafts>();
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
