using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using HealthCare.Services;

namespace HealthCare.ViewModels;

/// <summary>
/// Ayarlar, kalemler: seçili alanın aktif kalemleri (basılı tutup sürükleyerek sıralanır) ve pasif kalemleri.
/// Kalemler silinmez; pasif kalemin eski kayıtları geçmişte kalır.
/// </summary>
public partial class SettingsViewModel(HealthCareDatabase database, TrackItemService items, AppSettings settings) : ObservableObject
{
	/// <summary>"Kaydettikten sonra en üste dön" (varsayılan kapalı).</summary>
	public bool ScrollToTopAfterSave
	{
		get => settings.ScrollToTopAfterSave;
		set
		{
			if (settings.ScrollToTopAfterSave == value)
				return;
			settings.ScrollToTopAfterSave = value;
			OnPropertyChanged();
		}
	}

	// --- Alan seçimi ---

	// Ayarlar ana ekranda en son bakılan alanla açılır; burada alan değiştirmek ana ekranın alanını değiştirmez.
	[ObservableProperty]
	public partial Area SelectedArea { get; set; } = settings.LastArea;

	// Sayfa bir kez oluşup açık kalıyor. Ana ekranda alan değiştiyse Ayarlar ona uyar; değişmediyse (ör. Düzenle'den dönüş)
	// kullanıcının burada seçtiği alan korunur.
	private Area _homeAreaAtLastOpen = settings.LastArea;

	/// <summary>Sayfa her göründüğünde: ana ekranın alanı değiştiyse onu seç, sonra listeyi yükle.</summary>
	public Task AppearAsync()
	{
		if (settings.LastArea != _homeAreaAtLastOpen)
		{
			_homeAreaAtLastOpen = settings.LastArea;
			SelectedArea = settings.LastArea;
		}
		return LoadAsync();
	}

	/// <summary>Boş alan kartındaki büyük simge: Sağlık'ta stetoskop, Günlük'te filiz.</summary>
	public string EmptyIcon => SelectedArea == Area.Health ? "🩺" : "🌱";

	partial void OnSelectedAreaChanged(Area value) => OnPropertyChanged(nameof(EmptyIcon));

	/// <summary>Boş alan kartındaki "+ Kalem ekle": Kalem ekle seçili alanla açılır.</summary>
	[RelayCommand]
	private Task AddItemAsync() => Shell.Current.GoToAsync($"{nameof(AddItemPage)}?area={SelectedArea}");

	[RelayCommand]
	private async Task SelectAreaAsync(Area area)
	{
		if (area == SelectedArea)
			return;
		SelectedArea = area;
		await LoadAsync();
	}

	// --- Kalemler ---

	/// <summary>Sürüklenen liste. Sürükleme bu koleksiyonun sırasını değiştirir, sonra <see cref="SaveOrderAsync"/> kaydeder.</summary>
	public ObservableCollection<SettingsItemViewModel> ActiveItems { get; } = [];

	public ObservableCollection<SettingsItemViewModel> InactiveItems { get; } = [];

	[ObservableProperty]
	public partial string ActiveHeader { get; set; } = "";

	[ObservableProperty]
	public partial bool HasInactive { get; set; }

	[ObservableProperty]
	public partial bool HasActive { get; set; }

	[ObservableProperty]
	public partial bool IsEmpty { get; set; }

	// Yüklemeler üst üste binebilir (sayfa açılırken alan değiştirmek gibi); yalnızca en son başlayanın sonucu listeye yazılır,
	// yoksa Sağlık seçiliyken Günlük kalemleri görünebilir.
	private int _loadVersion;

	public async Task LoadAsync()
	{
		var version = ++_loadVersion;
		await database.InitAsync();
		var all = await items.GetAllItemsAsync(SelectedArea);
		if (version != _loadVersion)
			return;
		var active = all.Where(i => i.IsActive).ToList();

		ActiveItems.Clear();
		foreach (var item in active)
			ActiveItems.Add(new SettingsItemViewModel(item));
		InactiveItems.Clear();
		foreach (var item in all.Where(i => !i.IsActive))
			InactiveItems.Add(new SettingsItemViewModel(item));

		ActiveHeader = $"Ana ekrandaki kalemler ({active.Count}/{TrackItemService.MaxActiveItemsPerArea})";
		HasActive = active.Count > 0;
		HasInactive = InactiveItems.Count > 0;
		IsEmpty = all.Count == 0;
	}

	/// <summary>
	/// Sürükleme bitince listenin yeni sırası kaydedilir. Başarılıysa liste yeniden kurulmaz: sıra ekranda zaten doğru ve
	/// sürükleme animasyonu bitmeden listeyi boşaltmak satırların zıplamasına yol açabilir.
	/// Olay işleyicisi async void olduğu için her hata burada yakalanır; yoksa uygulama kapanır.
	/// </summary>
	public async Task SaveOrderAsync()
	{
		try
		{
			await items.ReorderItemsAsync(SelectedArea, ActiveItems.Select(r => r.Item.Id).ToList());
		}
		catch (Exception ex)
		{
			var message = ex is RuleViolationException ? ex.Message : "Sıra kaydedilirken bir sorun oluştu.";
			await Shell.Current.DisplayAlertAsync("Sıra kaydedilemedi", message, "Tamam");
			await LoadAsync();
		}
	}

	/// <summary>Satırdaki ⋮: Düzenle ve (Not hariç) Pasife çek. İki ayrı düğme satırı kalabalıklaştırıyordu.</summary>
	[RelayCommand]
	private async Task ShowActionsAsync(SettingsItemViewModel row)
	{
		const string edit = "Düzenle";
		const string deactivate = "Pasife çek";
		var choice = row.CanDeactivate
			? await Shell.Current.DisplayActionSheetAsync(row.Name, "Vazgeç", null, edit, deactivate)
			: await Shell.Current.DisplayActionSheetAsync(row.Name, "Vazgeç", null, edit);

		if (choice == edit)
			await EditAsync(row);
		else if (choice == deactivate)
			await DeactivateAsync(row);
	}

	private async Task DeactivateAsync(SettingsItemViewModel row)
	{
		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Pasife çek",
			$"\"{row.Name}\" ana ekrandan kalkacak. Eski kayıtları silinmez; geçmişte ve kalem geçmişinde görünmeye devam eder. İstersen sonra yeniden aktif edebilirsin.",
			"Pasife çek", "Vazgeç");
		if (!confirmed)
			return;
		await RunAsync(() => items.DeactivateItemAsync(row.Item.Id), "Pasife çekilemedi");
	}

	private Task EditAsync(SettingsItemViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditItemPage)}?id={row.Item.Id}&area={row.Item.Area}");

	[RelayCommand]
	private Task ReactivateAsync(SettingsItemViewModel row) =>
		RunAsync(() => items.ReactivateItemAsync(row.Item.Id), "Yeniden aktif edilemedi");

	private async Task RunAsync(Func<Task> action, string errorTitle)
	{
		try
		{
			await action();
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync(errorTitle, ex.Message, "Tamam");
		}
		await LoadAsync();
	}
}

/// <summary>Ayarlar'da bir kalem satırı.</summary>
public class SettingsItemViewModel(TrackItem item)
{
	public TrackItem Item { get; } = item;

	public string Name => Item.Name;

	/// <summary>Kalemin simgesi: kayıtlı simge, yoksa adın baş harfi.</summary>
	public string Icon => ItemIcons.Display(Item);

	/// <summary>Ana ekran kartıyla aynı başlık: ilaçta adın altında doz.</summary>
	public string Subtitle => Item.MeasureType == MeasureType.Medicine ? Item.Dose ?? "" : "";

	private bool IsNote => Item.IsBuiltIn && Item.Name == BuiltInNames.Note;

	public bool CanDeactivate => Item.IsActive && !IsNote;

	/// <summary>Not kalemi pasife çekilemez; satırda kısa bir açıklama görünür.</summary>
	public bool ShowNoteHint => IsNote;
}
