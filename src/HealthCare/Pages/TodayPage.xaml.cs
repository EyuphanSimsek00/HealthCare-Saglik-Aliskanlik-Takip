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
	}

	/// <summary>
	/// Bugün'de geri tuşu uygulamayı kapatır; kaydedilmemiş değer varsa önce sorulur ki yazılanlar sessizce kaybolmasın
	/// (kullanıcı kararı, 2026-11-18). Yan menü açıkken bu noktaya gelinmez, AppShell menüyü kapatır.
	/// </summary>
	protected override bool OnBackButtonPressed()
	{
		if (_viewModel.UnsavedSummary is not { } unsaved)
			return base.OnBackButtonPressed();

		Dispatcher.Dispatch(async () =>
		{
			try
			{
				var leave = await DisplayAlertAsync("Kaydedilmemiş değerler var",
					$"{unsaved} Çıkarsan bunlar kaybolur.", "Çık", "Vazgeç");
				if (leave)
					Application.Current?.Quit();
			}
			catch (Exception)
			{
				// Soru gösterilemezse ekranda kalmak en güvenlisi; değerler yerinde durur.
			}
		});
		return true;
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
		// Kalem ekleme sayfasından dönüşte kartlar yenilenir.
		await _viewModel.LoadAsync();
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
		if (Window is { } window)
			window.Resumed -= OnWindowResumed;
	}

	private async void OnWindowResumed(object? sender, EventArgs e) => await _viewModel.RefreshIfDayChangedAsync();
}
