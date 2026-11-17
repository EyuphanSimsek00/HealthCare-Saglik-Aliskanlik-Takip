using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;
using HealthCare.Pages;
using HealthCare.Views;
using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Kalem geçmişi: seçilen kalemin bütün kayıtları gün gün, en yeni üstte. Pasif kalemler de seçilebilir
/// (eski kayıtlarına ulaşmak için). Kayda dokununca Kaydı düzelt açılır. Listenin üstünde kalemin
/// son 7 ya da 30 gününün grafiği var.
/// </summary>
public partial class ItemHistoryViewModel(
	HealthCareDatabase database, TrackItemService items, EntryService entries, ChartService charts) : ObservableObject
{
	private static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

	public ObservableCollection<Choice<TrackItem>> Items { get; } = [];

	public ObservableCollection<ItemHistoryRowViewModel> Rows { get; } = [];

	[ObservableProperty]
	public partial Choice<TrackItem>? SelectedItem { get; set; }

	[ObservableProperty]
	public partial bool IsEmpty { get; set; }

	// Aralık seçimi yalnızca bu sayfa açıkken hatırlanır; sayfa her açılışta 30 günle gelir.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsSevenDays), nameof(IsThirtyDays))]
	public partial int ChartDays { get; set; } = ChartService.DefaultDays;

	public bool IsSevenDays => ChartDays == 7;

	public bool IsThirtyDays => ChartDays == 30;

	/// <summary>GraphicsView'a verilen çizim; veri değişince yeni örnek atanır ve grafik yeniden çizilir.</summary>
	[ObservableProperty]
	public partial ChartDrawable? Chart { get; set; }

	/// <summary>Kalemin grafiği var mı (Not/Yazı kalemlerinde yok).</summary>
	[ObservableProperty]
	public partial bool HasChart { get; set; }

	/// <summary>Grafik çizilecek kayıt var mı; yoksa "Bu aralıkta kayıt yok" yazar.</summary>
	[ObservableProperty]
	public partial bool HasChartData { get; set; }

	[ObservableProperty]
	public partial bool ChartIsEmpty { get; set; }

	/// <summary>Grafiğin altındaki açıklama (tansiyonun iki çizgisi, şeritteki dolu/boş nokta); yoksa boş.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasChartLegend))]
	public partial string ChartLegend { get; set; } = "";

	public bool HasChartLegend => ChartLegend.Length > 0;

	/// <summary>Şerit yalnızca noktalardan oluştuğu için çizgi grafikten alçak.</summary>
	[ObservableProperty]
	public partial double ChartHeight { get; set; } = 200;

	[ObservableProperty]
	public partial string ChartRange { get; set; } = "";

	partial void OnSelectedItemChanged(Choice<TrackItem>? value) => _ = LoadRowsAsync();

	[RelayCommand]
	private async Task SelectRangeAsync(string days)
	{
		ChartDays = int.Parse(days, System.Globalization.CultureInfo.InvariantCulture);
		await LoadChartAsync();
	}

	private async Task LoadChartAsync()
	{
		if (SelectedItem?.Value is not { } item)
		{
			HasChart = HasChartData = ChartIsEmpty = false;
			Chart = null;
			return;
		}

		var data = await charts.GetChartAsync(item.Id, ChartDays);
		HasChart = data.Kind != ChartKind.None;
		HasChartData = HasChart && !data.IsEmpty;
		ChartIsEmpty = HasChart && data.IsEmpty;
		ChartHeight = ChartDrawable.HeightFor(data);
		// Açıklama yalnızca grafik çizildiğinde; "Bu aralıkta kayıt yok" altında anlamsız kalır.
		ChartLegend = !HasChartData ? "" : item.MeasureType switch
		{
			MeasureType.BloodPressure => "● Büyük (düz çizgi)   ○ Küçük (kesikli çizgi)",
			MeasureType.YesNo => "● Var   ○ Yok   Boş gün: kayıt yok",
			MeasureType.Medicine => "● Alındı   ○ Alınmadı   Boş gün: kayıt yok",
			MeasureType.List => "Bu aralıkta her seçeneğin kaç kez seçildiği",
			_ => "",
		};
		ChartRange = $"{data.From.ToString("d MMMM", Turkish)} – {data.To.ToString("d MMMM", Turkish)}";
		Chart = new ChartDrawable(data, item.MeasureType);
	}

	public async Task LoadAsync()
	{
		await database.InitAsync();
		var selectedId = SelectedItem?.Value.Id;

		Items.Clear();
		// Önce Günlük, sonra Sağlık kalemleri. İki alanda aynı ad olabileceği için sağlık kalemlerine alan adı eklenir.
		foreach (var area in Enum.GetValues<Area>())
			foreach (var item in await items.GetAllItemsAsync(area))
			{
				// Simge başta: kalem her ekranda aynı simgeyle tanınsın.
				var label = area == Area.Health ? $"{ItemIcons.Display(item)} {item.Name} · {DisplayNames.Of(area)}" : $"{ItemIcons.Display(item)} {item.Name}";
				Items.Add(new Choice<TrackItem>(item, item.IsActive ? label : $"{label} (pasif)"));
			}

		// Düzeltme sonrası dönüşte seçim korunur ve liste yenilenir.
		var keep = Items.FirstOrDefault(c => c.Value.Id == selectedId) ?? Items.FirstOrDefault();
		if (keep == SelectedItem)
			await LoadRowsAsync();
		else
			SelectedItem = keep;
	}

	private async Task LoadRowsAsync()
	{
		await LoadChartAsync();
		Rows.Clear();
		if (SelectedItem?.Value is not { } item)
		{
			IsEmpty = true;
			return;
		}

		var options = item.MeasureType == MeasureType.List
			? await items.GetOptionsAsync(item.Id, includeInactive: true)
			: [];
		DateTime? previousDay = null;
		foreach (var entry in await entries.GetEntriesForItemAsync(item.Id))
		{
			var value = EntryText.Value(item, entry, options);
			if (entry.Period is { } period)
				value += $" · {DisplayNames.Of(period)}";
			// Gün başlığı yalnızca o günün ilk satırında görünür.
			var dayHeader = entry.Date == previousDay ? "" : DayRoute.Title(entry.Date);
			Rows.Add(new ItemHistoryRowViewModel(entry, dayHeader, $"{entry.Timestamp:HH:mm}", value));
			previousDay = entry.Date;
		}
		IsEmpty = Rows.Count == 0;
		// Hiç kaydı olmayan kalemde aşağıdaki "Bu kalemde kayıt yok." yeterli; grafik kartı ikinci bir boş mesaj göstermesin.
		if (IsEmpty)
			HasChart = false;
	}

	[RelayCommand]
	private Task EditEntryAsync(ItemHistoryRowViewModel row) =>
		Shell.Current.GoToAsync($"{nameof(EditEntryPage)}?id={row.Entry.Id}");
}

/// <summary>Kalem geçmişinde bir kayıt; <see cref="DayHeader"/> yalnızca günün ilk satırında dolu.</summary>
public record ItemHistoryRowViewModel(Entry Entry, string DayHeader, string Time, string Value)
{
	public bool HasDayHeader => DayHeader.Length > 0;
}
