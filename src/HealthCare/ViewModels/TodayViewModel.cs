using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using HealthCare.Services;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>Ana ekran: bugünün tarihi, seçili alanın (Günlük/Sağlık) aktif kalemleri ve değer girişi.</summary>
public partial class TodayViewModel(HealthCareDatabase database, TrackItemService items, EntryService entries, AppSettings settings, TodayDrafts keptDrafts) : ObservableObject
{
	/// <summary>Kaydettikten sonra "en üste dön" ayarı açıksa sayfa kaydırmayı başa alır.</summary>
	public event Action? ScrollToTopRequested;

	private static readonly CultureInfo Turkish = new("tr-TR");

	/// <summary>
	/// Ekrandaki kart listeleri, alan başına bir tane; yalnızca seçili alanınki görünür. Önceden tek liste vardı ve her
	/// Günlük/Sağlık geçişinde kart görünümleri silinip baştan kuruluyordu (telefonda 1-3 sn donma). Şimdi bir alanın
	/// görünümleri o alan ilk açıldığında kurulur, sonraki geçişlerde yalnızca hangi listenin görüneceği değişir.
	/// </summary>
	public ObservableCollection<ItemCardViewModel> DailyCards { get; } = [];

	public ObservableCollection<ItemCardViewModel> HealthCards { get; } = [];

	private ObservableCollection<ItemCardViewModel> ShownCardsOf(Area area) => area == Area.Daily ? DailyCards : HealthCards;

	/// <summary>Seçili alanın kartları (kaydetme ve bekleyen sayısı yalnızca görünen alana bakar).</summary>
	private List<ItemCardViewModel> SelectedCards => _cardsByArea.GetValueOrDefault(SelectedArea) ?? [];

	// İki alanın kartları ayrı tutuluyor: alan değiştirip geri gelince yarım girilmiş değerler kaybolmasın.
	private readonly Dictionary<Area, List<ItemCardViewModel>> _cardsByArea = [];

	[ObservableProperty]
	public partial string DateText { get; set; } = "";

	// --- Alan seçimi (Günlük / Sağlık) ---

	/// <summary>Uygulama en son seçilen alanla açılır.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsDaily), nameof(IsHealth), nameof(ShowNoteSave))]
	public partial Area SelectedArea { get; set; } = settings.LastArea;

	public bool IsDaily => SelectedArea == Area.Daily;

	public bool IsHealth => SelectedArea == Area.Health;

	/// <summary>Sağlık alanı kalem eklenene kadar boştur; o zaman kısa bir açıklama gösterilir.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowAddLink))]
	public partial bool ShowEmptyHealth { get; set; }

	/// <summary>Kartların altındaki "+ Kalem ekle"; boş durum kartının kendi düğmesi varken gizlenir.</summary>
	public bool ShowAddLink => !ShowEmptyHealth;

	[RelayCommand]
	private void SelectArea(Area area)
	{
		if (area == SelectedArea)
			return;
		var watch = System.Diagnostics.Stopwatch.StartNew(); // GEÇİCİ ölçüm
		SelectedArea = area;
		settings.LastArea = area;
		PerfLog.Write($"Alan geçişi ({area}): renk/tema {watch.ElapsedMilliseconds} ms");
		ShowCardsOfSelectedArea();
		PerfLog.Write($"Alan geçişi ({area}): kartlar kuruldu {watch.ElapsedMilliseconds} ms");
		PerfLog.AfterNextFrame($"Alan geçişi ({area})", watch);
	}

	/// <summary>
	/// Boş listeye ilk kurulumda ilk bu kadar kart tek seferde konur (telefonda ekrana aşağı yukarı bu kadarı sığıyor);
	/// gerisi birer birer, her biri kendi karesinde eklenir. Hepsi tek seferde kurulunca ekran kartlar bitene kadar
	/// donuyordu (Günlük'te ~0,8 sn, 2026-12-11 ölçümü); böylece üstteki kartlar önce görünür.
	/// </summary>
	private const int FirstCardBatch = 3;

	/// <summary>Kartları birer birer ekleyen döngü, yeni bir kurulum başlayınca bununla durur.</summary>
	private int _showGeneration;

	private void ShowCardsOfSelectedArea()
	{
		var cards = SelectedCards;
		var shown = ShownCardsOf(SelectedArea);
		var generation = ++_showGeneration;
		// Bu alanın görünümleri aynı kartlarla kurulduysa dokunulmaz; geçiş yalnızca görünürlüğü değiştirir. Kurulum
		// araya giren bir alan geçişiyle yarım kaldıysa kaldığı yerden sürer.
		var isPrefix = shown.Count <= cards.Count && shown.SequenceEqual(cards.Take(shown.Count));
		if (!isPrefix)
		{
			// Dolu liste yenileniyor (başka sayfada veri değişti): eskisi gibi tek seferde kurulur. Parça parça kurulsa
			// sayfa bir an kısalır, aşağı kaydırılmış ekran yukarı zıplardı.
			shown.Clear();
			foreach (var card in cards)
				shown.Add(card);
		}
		else
		{
			while (shown.Count < Math.Min(cards.Count, FirstCardBatch))
				AddCard(shown, cards[shown.Count]);
			if (shown.Count < cards.Count)
				AddRemainingCards(shown, cards, generation);
		}
		ShowEmptyHealth = IsHealth && cards.Count == 0;
		RefreshHasChanges();
	}

	/// <summary>
	/// Kalan kartları birer birer ekler. Her eklemeden sonra Android önce ekranı çizer, sonra sıradaki ekleme çalışır;
	/// arada dokunuş ve kaydırma da işlenir. Alan değişir ya da sayfa yeniden yüklenirse döngü durur.
	/// async void bilerek: kart kurulurken çıkan hata önceki gibi uygulamayı düşürsün, sessizce kaybolmasın.
	/// </summary>
	private async void AddRemainingCards(ObservableCollection<ItemCardViewModel> shown, List<ItemCardViewModel> cards, int generation)
	{
		while (shown.Count < cards.Count)
		{
			await Task.Yield();
			if (generation != _showGeneration)
				return;
			AddCard(shown, cards[shown.Count]);
		}
		PerfLog.Write("Kartların hepsi eklendi"); // GEÇİCİ ölçüm
	}

	private static void AddCard(ObservableCollection<ItemCardViewModel> shown, ItemCardViewModel card)
	{
		var cardWatch = System.Diagnostics.Stopwatch.StartNew(); // GEÇİCİ ölçüm
		shown.Add(card);
		PerfLog.Write($"    Kart {card.Name} ({card.Item.MeasureType}, {card.Item.Frequency}): {cardWatch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
	}

	/// <summary>Kaydet butonu yalnızca kaydedilmemiş bir değer varken görünür.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial bool HasChanges { get; set; }

	private DateTime _loadedDate;

	/// <summary>
	/// Uygulama arka plandan dönünce çağrılır: yalnızca gün değiştiyse sayfa yeniden yüklenir
	/// (aynı gündeyse kaydedilmemiş kart değerleri silinmesin).
	/// </summary>
	public async Task RefreshIfDayChangedAsync()
	{
		if (_loadedDate != default && DateTime.Now.Date != _loadedDate)
			await LoadAsync();
	}

	/// <summary>Kartlar kurulduğunda veri tabanının sayacı; değişmediyse sayfa yeniden yüklenmez.</summary>
	private long _loadedVersion = -1;

	/// <summary>
	/// Sayfa her göründüğünde çağrılır. Başka sayfada veri değişmediyse (yalnızca Geçmiş'e bakıp dönmek gibi) ve gün aynıysa
	/// hiçbir şey yapılmaz: kaydedilmemiş seçimler olduğu gibi kalır, boşuna veri tabanı da okunmaz.
	/// </summary>
	public async Task LoadIfChangedAsync()
	{
		// Aynı sayfa geri geldi (alt sayfadan dönüş): değerler kartlarda duruyor, kaybolurken bırakılan kopya artık eski.
		// Silinmezse sonradan kaydedilen bir değer, sayfa bir gün yeniden kurulunca bekleyen değer olarak geri gelirdi.
		if (_loadedDate != default)
			keptDrafts.Clear();
		if (_loadedDate == DateTime.Now.Date && _loadedVersion == database.Version)
			return;
		await LoadAsync();
	}

	/// <summary>Kartlardaki kaydedilmemiş değerler, kalem numarasına göre.</summary>
	private Dictionary<int, CardDraft> CurrentDrafts() =>
		_cardsByArea.Values.SelectMany(cards => cards)
			.Select(card => (card.Item.Id, Draft: card.TakeDraft()))
			.Where(d => d.Draft is not null)
			.ToDictionary(d => d.Id, d => d.Draft!);

	/// <summary>
	/// Sayfa kaybolurken çağrılır: Shell başka menü sayfasına geçince bu sayfayı ve modelini atabiliyor; kaydedilmemiş
	/// değerler ve yarım not yeni kurulan sayfaya taşınsın diye bir kenara yazılır.
	/// </summary>
	public void KeepDrafts()
	{
		// Kartlar kurulurken sayfa kapanırsa kartlar henüz boş; şimdi yazmak depodakileri silerdi. Kurulum bitince yazılır.
		if (_loading)
		{
			_keepWhenLoaded = true;
			return;
		}
		if (_loadedDate != default)
			keptDrafts.Keep(_loadedDate, CurrentDrafts(), NoteText);
	}

	private bool _loading;
	private bool _keepWhenLoaded;

	/// <summary>
	/// Kartları veri tabanından baştan kurar ve her kalemin kaydedilmemiş değerini yeni kartına taşır (kalem pasife
	/// çekildiyse düşer). Değerler, aynı sayfa yeniden yükleniyorsa eski kartlardan, sayfa yeni kurulduysa bir önceki
	/// sayfanın bıraktıklarından gelir. Gün değiştiyse taşınmaz: dünkü değer bugüne kaydedilmesin (kullanıcı kararı).
	/// </summary>
	public async Task LoadAsync()
	{
		_loading = true;
		try
		{
			await LoadCoreAsync();
		}
		finally
		{
			_loading = false;
		}
		if (_keepWhenLoaded)
		{
			_keepWhenLoaded = false;
			KeepDrafts();
		}
	}

	private async Task LoadCoreAsync()
	{
		var watch = System.Diagnostics.Stopwatch.StartNew(); // GEÇİCİ ölçüm
		PerfLog.Write("  Yükleme: başladı"); // GEÇİCİ ölçüm
		await database.InitAsync();
		PerfLog.Write($"  Yükleme: InitAsync {watch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
		var today = DateTime.Now.Date;
		// İlk yükleme: bir önceki (Shell'in attığı) sayfanın bıraktıkları. Depo ancak kartlar kurulunca boşaltılır;
		// arada hata olursa değerler bir sonraki denemede yine bulunur. İlk yüklemenin bitmediği _loadedDate'in hâlâ boş
		// olmasından anlaşılır, o yüzden tarih en sonda yazılır.
		var firstLoad = _loadedDate == default;
		IReadOnlyDictionary<int, CardDraft> drafts;
		if (firstLoad)
		{
			var kept = keptDrafts.Peek(today);
			drafts = kept.Cards;
			NoteText = kept.Note;
		}
		else
			drafts = _loadedDate == today ? CurrentDrafts() : new Dictionary<int, CardDraft>();
		// Sayaç okumadan önce alınır: okuma sırasında bir yazma olursa bir sonraki görünüşte yine yüklensin.
		var version = database.Version;
		DateText = today.ToString("d MMMM dddd", Turkish);

		PerfLog.Write($"  Yükleme: taslaklar hazır {watch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
		var todayList = await entries.GetEntriesForDateAsync(today);
		PerfLog.Write($"  Yükleme: günün kayıtları ({todayList.Count}) {watch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
		var todayEntries = todayList.ToLookup(e => e.TrackItemId);

		_cardsByArea.Clear();
		foreach (var area in Enum.GetValues<Area>())
		{
			var cards = new List<ItemCardViewModel>();
			var activeItems = await items.GetActiveItemsAsync(area);
			PerfLog.Write($"  Yükleme: {area} kalemleri okundu ({activeItems.Count}) {watch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
			foreach (var item in activeItems)
			{
				// Not kalemi kart olarak değil, kartların altındaki not alanında gösterilir.
				if (item.IsBuiltIn && item.Name == BuiltInNames.Note)
				{
					_noteItem = item;
					NoteIcon = ItemIcons.Display(item);
					NoteSummary = NoteSummaryText(todayEntries[item.Id].ToList());
					continue;
				}
				var options = item.MeasureType == MeasureType.List
					? await items.GetOptionsAsync(item.Id, includeInactive: true)
					: [];
				var card = new ItemCardViewModel(item, todayEntries[item.Id].ToList(), options, RefreshHasChanges) { SaveNow = SaveCardNowAsync };
				if (drafts.TryGetValue(item.Id, out var draft))
					card.ApplyDraft(draft);
				cards.Add(card);
			}
			_cardsByArea[area] = cards;
			PerfLog.Write($"  Yükleme: {area} kart modelleri kuruldu {watch.ElapsedMilliseconds} ms"); // GEÇİCİ ölçüm
		}
		PerfLog.Write($"Yükleme: veri tabanı + kart modelleri {watch.ElapsedMilliseconds} ms ({_cardsByArea.Values.Sum(c => c.Count)} kart)");
		// Kartlar yenilendi; görünmeyen alanın listesi eski kartları tutmasın. O alan açıldığında yeni kartlarla kurulur.
		// Açılışta iki alanı birden kurmamak da bu yüzden: açılış süresi yalnızca seçili alana bağlı kalsın.
		foreach (var area in Enum.GetValues<Area>().Where(a => a != SelectedArea))
			ShownCardsOf(area).Clear();
		ShowCardsOfSelectedArea();
		PerfLog.Write($"Yükleme: kart görünümleri kuruldu {watch.ElapsedMilliseconds} ms");
		PerfLog.AfterNextFrame("Yükleme", watch);
		await RefreshFlowSummaryAsync(todayList);
		_loadedVersion = version;
		_loadedDate = today;
		if (firstLoad)
			keptDrafts.Clear();
	}

	// --- Günün akışı bağlantısı (akışın kendisi ayrı sayfada) ---

	[ObservableProperty]
	public partial string FlowSummary { get; set; } = "";

	/// <summary>Akış iki alanı birlikte gösterdiği için sayı da iki alanın toplamıdır.</summary>
	private Task RefreshFlowSummaryAsync(List<Entry> todayList)
	{
		FlowSummary = todayList.Count == 0 ? "Bugün henüz kayıt yok" : $"Bugün {todayList.Count} kayıt";
		return Task.CompletedTask;
	}

	[RelayCommand]
	private Task OpenFlowAsync() => Shell.Current.GoToAsync(nameof(DayFlowPage));

	[RelayCommand]
	private Task OpenNotesAsync() => Shell.Current.GoToAsync(nameof(NotesPage));

	/// <summary>
	/// Tek kartı hemen kaydeder (süre tekerleğinin "Onayla"sı). Diğer kartlardaki kaydedilmemiş değerler silinmesin diye
	/// sayfa yeniden yüklenmez; yalnızca bu kart ve akış özeti güncellenir.
	/// </summary>
	private async Task SaveCardNowAsync(ItemCardViewModel card)
	{
		if (await ReloadIfStaleAsync())
			return;
		try
		{
			await SaveCardAsync(card);
		}
		catch (StaleEntryException ex)
		{
			await ReloadAfterStaleAsync(ex);
			return;
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync($"{card.Name} kaydedilemedi", ex.Message, "Tamam");
			return;
		}

		await AfterSaveAsync($"{card.Name} kaydedildi");
	}

	private async Task SaveCardAsync(ItemCardViewModel card)
	{
		var entry = card.BuildEntry();
		if (entry.Id == 0)
			entry = await entries.AddEntryAsync(entry);
		else
			entry = await entries.ReplaceTodayValueAsync(entry);
		card.MarkSaved(entry);
	}

	/// <summary>
	/// Sayfa gece yarısından önce açıldıysa kartlar dünü gösterir; kaydetmeden önce yenilenir ki yeni değer dünün
	/// kaydına yazılmaya çalışılmasın ve "Bugün" satırı iki günü karıştırmasın. Yazılmış değerler bu durumda silinir;
	/// kullanıcıya nedeni söylenir.
	/// </summary>
	private async Task<bool> ReloadIfStaleAsync()
	{
		if (_loadedDate == default || DateTime.Now.Date == _loadedDate)
			return false;
		await ReloadAfterStaleAsync(new StaleEntryException("Gün değişti; kartlar yeni güne göre yenilendi. Değeri yeniden girebilirsin."));
		return true;
	}

	private async Task ReloadAfterStaleAsync(StaleEntryException ex)
	{
		await Shell.Current.DisplayAlertAsync("Kaydedilemedi", ex.Message, "Tamam");
		await LoadAsync();
	}

	private void RefreshHasChanges()
	{
		var pending = SelectedCards.Count(c => c.HasChange);
		PendingText = $"{pending} kalem kaydedilmedi";
		HasChanges = pending > 0;
	}

	/// <summary>Alt çubukta kaç kalemin kaydedilmeyi beklediği.</summary>
	[ObservableProperty]
	public partial string PendingText { get; set; } = "";

	[RelayCommand]
	private void OpenMenu() => Shell.Current.FlyoutIsPresented = true;

	[RelayCommand]
	private Task AddItemAsync() => Shell.Current.GoToAsync($"{nameof(AddItemPage)}?area={SelectedArea}");

	[RelayCommand(CanExecute = nameof(HasChanges))]
	private async Task SaveAsync()
	{
		if (await ReloadIfStaleAsync())
			return;
		var toSave = SelectedCards.Where(c => c.HasChange).ToList();
		foreach (var card in toSave)
		{
			try
			{
				await SaveCardAsync(card);
			}
			catch (StaleEntryException ex)
			{
				await ReloadAfterStaleAsync(ex);
				return;
			}
			catch (RuleViolationException ex)
			{
				// Önceki kartlar kaydedildi; hatalı kartın değeri düzeltilsin diye ekranda kalır.
				await Shell.Current.DisplayAlertAsync($"{card.Name} kaydedilemedi", ex.Message, "Tamam");
				RefreshHasChanges();
				// Önceki kartlar kendi kaydını yerinde güncelledi; sayfaya dönünce boşuna yeniden yüklenmesin.
				_loadedVersion = database.Version;
				return;
			}
		}

		await AfterSaveAsync(toSave.Count == 1 ? $"{toSave[0].Name} kaydedildi" : $"{toSave.Count} kalem kaydedildi");
	}

	/// <summary>
	/// Çıkarken kaybolacak olanların kısa özeti ("2 kalem ve not kaydedilmedi."); hiçbir şey yoksa boş. Geri tuşuyla
	/// uygulamadan çıkmadan önce sorulur (kullanıcı kararı, 2026-11-18). İki alan da sayılır: Günlük'te yazılıp Sağlık'a
	/// geçilince o değerler ekranda görünmez ama hâlâ bekler. Sağlık'tayken gizli kalan yarım not da sayılır.
	/// </summary>
	public string? UnsavedSummary
	{
		get
		{
			var pending = _cardsByArea.Values.SelectMany(cards => cards).Count(c => c.HasChange);
			if (pending == 0)
				return HasNote ? "Not kaydedilmedi." : null;
			return HasNote ? $"{pending} kalem ve not kaydedilmedi." : $"{pending} kalem kaydedilmedi.";
		}
	}

	/// <summary>Kayıttan sonra altta kısa süre görünen bildirim ("Kaydedildi" şeridi); sayfa gösterir.</summary>
	public event Action<string>? SavedNotice;

	/// <summary>
	/// Kayıttan sonra sayfa yeniden yüklenmez (kartlar yerinde güncellenir), böylece ekran olduğu yerde kalır;
	/// ayar açıksa en üste dönülür. Kaydın alındığı altta kısa bir bildirimle söylenir.
	/// </summary>
	private async Task AfterSaveAsync(string notice)
	{
		RefreshHasChanges();
		await RefreshFlowSummaryAsync(await entries.GetEntriesForDateAsync(DateTime.Now.Date));
		// Kartlar kendi kaydını yerinde güncelledi; sayfaya dönünce bu kayıt yüzünden boşuna yeniden yüklenmesin.
		_loadedVersion = database.Version;
		// Bildirim ekran güncellendikten sonra: arada bir hata olursa "kaydedildi" denip ekran yarım kalmasın.
		SavedNotice?.Invoke(notice);
		if (settings.ScrollToTopAfterSave)
			ScrollToTopRequested?.Invoke();
	}

	// --- Not alanı ---

	/// <summary>Not kutusunun en fazla karakter sayısı.</summary>
	public int NoteMaxLength => 1000;

	private TrackItem? _noteItem;

	/// <summary>Not kartının başlığındaki simge (Not kaleminin simgesi; düzenlenirse o görünür).</summary>
	[ObservableProperty]
	public partial string NoteIcon { get; set; } = "📝";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNote), nameof(ShowNoteSave))]
	[NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
	public partial string NoteText { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNoteSummary))]
	public partial string NoteSummary { get; set; } = "";

	public bool HasNoteSummary => NoteSummary.Length > 0;

	/// <summary>Notun Kaydet butonu yalnızca kutuda yazı varken görünür; kalemlerin Kaydet'inden bağımsızdır.</summary>
	public bool HasNote => !string.IsNullOrWhiteSpace(NoteText);

	/// <summary>Not kartı yalnızca Günlük'te; Sağlık'a geçince yarım not kutuda kalır ama Kaydet'i gizlenir.</summary>
	public bool ShowNoteSave => IsDaily && HasNote;

	private static string NoteSummaryText(List<Entry> notes) =>
		notes.Count == 0 ? "" : $"bugün {notes.Count} not, son {notes.Max(e => e.Timestamp):HH:mm}";

	[RelayCommand(CanExecute = nameof(HasNote))]
	private async Task SaveNoteAsync()
	{
		if (_noteItem is null)
			return;

		try
		{
			await entries.AddEntryAsync(new Entry { TrackItemId = _noteItem.Id, TextValue = NoteText });
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Not kaydedilemedi", ex.Message, "Tamam");
			return;
		}

		NoteText = "";
		// Kartlardaki kaydedilmemiş değerler silinmesin diye yalnızca not özeti ve akış özeti yenilenir.
		var todayList = await entries.GetEntriesForDateAsync(DateTime.Now.Date);
		NoteSummary = NoteSummaryText(todayList.Where(e => e.TrackItemId == _noteItem.Id).ToList());
		await RefreshFlowSummaryAsync(todayList);
		_loadedVersion = database.Version;
		SavedNotice?.Invoke("Not kaydedildi");
	}
}
