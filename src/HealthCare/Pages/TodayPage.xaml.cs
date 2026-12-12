using HealthCare.ViewModels;

namespace HealthCare.Pages;

public partial class TodayPage : ContentPage
{
	private readonly TodayViewModel _viewModel;

	public TodayPage(TodayViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_viewModel.ScrollToTopRequested += () => _ = Scroller.ScrollToAsync(0, 0, animated: true);
		_viewModel.SavedNotice += message => _ = ShowNoticeAsync(message);
		_viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(TodayViewModel.SelectedArea))
				HideKeyboard();
		};
	}

	/// <summary>
	/// Alan değişince odaktaki kutu bırakılır ve klavye kapanır. Diğer alanın kartları artık silinmiyor, yalnızca
	/// gizleniyor; bu yapılmazsa klavye açık kalıyor ve yazılanlar görünmeyen kutuya gidiyordu (telefonda görüldü).
	/// </summary>
	private static void HideKeyboard()
	{
#if ANDROID
		var activity = Platform.CurrentActivity;
		if (activity?.CurrentFocus is not { } focused)
			return;
		var keyboard = activity.GetSystemService(Android.Content.Context.InputMethodService) as Android.Views.InputMethods.InputMethodManager;
		keyboard?.HideSoftInputFromWindow(focused.WindowToken, Android.Views.InputMethods.HideSoftInputFlags.None);
		focused.ClearFocus();
#endif
	}

	/// <summary>
	/// Bugün'de geri tuşu uygulamayı kapatır; kaydedilmemiş değer varsa önce sorulur ki yazılanlar sessizce kaybolmasın
	/// (kullanıcı kararı, 2026-11-18). Yan menü açıkken bu noktaya gelinmez, AppShell menüyü kapatır.
	/// </summary>
	protected override bool OnBackButtonPressed()
	{
		// "Çık" seçildiyse geri tuşu yeniden gönderilir ve bu sefer Android'in olağan çıkışı yapılır; böylece soru çıksa da
		// çıkmasa da uygulamadan çıkış aynı şekilde olur. Android 12'de bu çıkış uygulamayı arka plana alır; değerler bellekte
		// kalır ve geri dönülünce görünür, ama Android uygulamayı kapatırsa kaybolur. Soru bu yüzden "kaybolabilir" der.
		if (_exitConfirmed || _viewModel.UnsavedSummary is not { } unsaved)
		{
			_exitConfirmed = false;
			return base.OnBackButtonPressed();
		}
		// Hızlı iki basışta iki soru üst üste açılmasın.
		if (_askingExit)
			return true;

		_askingExit = true;
		Dispatcher.Dispatch(async () =>
		{
			try
			{
				var leave = await DisplayAlertAsync("Kaydedilmemiş değerler var",
					$"{unsaved} Çıkarsan bunlar kaybolabilir.", "Çık", "Vazgeç");
				if (leave)
					ExitWithNormalBack();
			}
			catch (Exception ex)
			{
				// Soru gösterilemezse ekranda kalmak en güvenlisi; değerler yerinde durur.
				System.Diagnostics.Debug.WriteLine($"Çıkış sorusu gösterilemedi: {ex}");
			}
			finally
			{
				_askingExit = false;
			}
		});
		return true;
	}

	private bool _askingExit;
	private bool _exitConfirmed;

	private void ExitWithNormalBack()
	{
		_exitConfirmed = true;
#if ANDROID
		(Platform.CurrentActivity as AndroidX.Activity.ComponentActivity)?.OnBackPressedDispatcher.OnBackPressed();
#else
		Application.Current?.Quit();
#endif
	}

	// Üst üste iki kayıtta önceki bildirimin solması yenisini erken kapatmasın diye her gösterim kendi numarasını taşır.
	private int _noticeVersion;

	private async Task ShowNoticeAsync(string message)
	{
		var version = ++_noticeVersion;
		NoticeText.Text = message;
		Notice.IsVisible = true;
		await Notice.FadeToAsync(1, 150);
		await Task.Delay(1800);
		if (version != _noticeVersion)
			return;
		await Notice.FadeToAsync(0, 250);
		if (version == _noticeVersion)
			Notice.IsVisible = false;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Başka sayfada veri değiştiyse (kalem eklendi, sıra değişti, kayıt silindi) kartlar yenilenir; kaydedilmemiş
		// seçimler yeni kartlara taşınır. Değişmediyse sayfa olduğu gibi kalır.
		await _viewModel.LoadIfChangedAsync();
		// Arka plandan dönüşte gün değiştiyse kartlar yenilenir.
		if (Window is { } window)
		{
			window.Resumed -= OnWindowResumed;
			window.Resumed += OnWindowResumed;
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		// Menüden başka sayfaya geçilince Shell bu sayfayı atabiliyor; kaydedilmemiş değerler yeni sayfaya taşınsın.
		_viewModel.KeepDrafts();
		if (Window is { } window)
			window.Resumed -= OnWindowResumed;
	}

	private async void OnWindowResumed(object? sender, EventArgs e) => await _viewModel.RefreshIfDayChangedAsync();
}
