using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Tests;

public class ChartServiceTests : DatabaseTestBase
{
    private TrackItemService _items = null!;
    private EntryService _entries = null!;
    private ChartService _charts = null!;
    private int _itemCounter;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _items = new TrackItemService(Db, Clock);
        _entries = new EntryService(Db, Clock);
        _charts = new ChartService(Db, Clock);
    }

    private Task<TrackItem> AddItem(MeasureType type, IEnumerable<string>? options = null, bool multi = false) =>
        _items.AddItemAsync(new TrackItem
        {
            Name = $"{type} {++_itemCounter}", Area = Area.Health, MeasureType = type, Frequency = Frequency.Event,
            MultiSelect = multi,
        }, options);

    private async Task<Entry> AddAt(DateTime at, Entry entry)
    {
        Clock.Now = at;
        return await _entries.AddEntryAsync(entry);
    }

    [Theory]
    [InlineData(MeasureType.Number, ChartKind.Line)]
    [InlineData(MeasureType.Score, ChartKind.Line)]
    [InlineData(MeasureType.Emoji, ChartKind.Line)]
    [InlineData(MeasureType.Duration, ChartKind.Line)]
    [InlineData(MeasureType.BloodPressure, ChartKind.Line)]
    [InlineData(MeasureType.YesNo, ChartKind.DayStrip)]
    [InlineData(MeasureType.Medicine, ChartKind.DayStrip)]
    [InlineData(MeasureType.List, ChartKind.OptionCounts)]
    [InlineData(MeasureType.Text, ChartKind.None)]
    public void KindFor_EveryMeasureType(MeasureType type, ChartKind expected) =>
        Assert.Equal(expected, ChartService.KindFor(type));

    [Fact]
    public void KindFor_CoversAllMeasureTypes()
    {
        // Yeni bir ölçüm tipi eklenince grafiği düşünülmeden kalmasın diye.
        foreach (var type in Enum.GetValues<MeasureType>().Where(t => t != MeasureType.Text))
            Assert.NotEqual(ChartKind.None, ChartService.KindFor(type));
    }

    [Fact]
    public async Task Range_IncludesTodayAndLastNDays()
    {
        var item = await AddItem(MeasureType.Number);
        await AddAt(new DateTime(2026, 10, 1, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 1 });  // dışarıda
        await AddAt(new DateTime(2026, 10, 2, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 2 });  // ilk gün
        await AddAt(new DateTime(2026, 10, 31, 23, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 3 }); // bugün

        var chart = await _charts.GetChartAsync(item.Id, 30);

        Assert.Equal(new DateTime(2026, 10, 2), chart.From);
        Assert.Equal(new DateTime(2026, 10, 31), chart.To);
        Assert.Equal([2.0, 3.0], chart.Points.Select(p => p.Value));
    }

    [Fact]
    public async Task SevenDays_ExcludesOlderEntries()
    {
        var item = await AddItem(MeasureType.Score);
        await AddAt(new DateTime(2026, 10, 24, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 2 });
        await AddAt(new DateTime(2026, 10, 25, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 4 });

        Clock.Now = new DateTime(2026, 10, 31, 12, 0, 0);
        var chart = await _charts.GetChartAsync(item.Id, 7);

        Assert.Equal(new DateTime(2026, 10, 25), chart.From);
        Assert.Equal([4.0], chart.Points.Select(p => p.Value));
    }

    [Fact]
    public async Task SameDay_EveryEntryIsSeparatePoint_InTimeOrder()
    {
        var item = await AddItem(MeasureType.Emoji);
        await AddAt(new DateTime(2026, 10, 23, 8, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 2 });
        var noon = await AddAt(new DateTime(2026, 10, 23, 12, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 5 });
        await AddAt(new DateTime(2026, 10, 23, 20, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 3 });
        // Saati düzeltilen kayıt yeni saatine göre sıralanır.
        noon.Timestamp = new DateTime(2026, 10, 23, 7, 0, 0);
        await _entries.UpdateEntryAsync(noon);

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.Equal([5.0, 2.0, 3.0], chart.Points.Select(p => p.Value));
        Assert.Equal(new DateTime(2026, 10, 23, 7, 0, 0), chart.Points[0].Timestamp);
    }

    [Fact]
    public async Task BloodPressure_HasBothValues()
    {
        var item = await AddItem(MeasureType.BloodPressure);
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 120, Number2Value = 80 });

        var chart = await _charts.GetChartAsync(item.Id);

        var point = Assert.Single(chart.Points);
        Assert.Equal(120, point.Value);
        Assert.Equal(80, point.Value2);
    }

    [Fact]
    public async Task Number_HasNoSecondValue()
    {
        var item = await AddItem(MeasureType.Number);
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 72.5 });

        var point = Assert.Single((await _charts.GetChartAsync(item.Id)).Points);
        Assert.Null(point.Value2);
    }

    [Fact]
    public async Task Medicine_KeepsTakenAndNotTaken()
    {
        var item = await AddItem(MeasureType.Medicine);
        await AddAt(new DateTime(2026, 10, 22, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 1 });
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 0 });

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.Equal(ChartKind.DayStrip, chart.Kind);
        Assert.Equal([1.0, 0.0], chart.Points.Select(p => p.Value));
    }

    [Fact]
    public async Task OtherItemsEntries_NotIncluded()
    {
        var a = await AddItem(MeasureType.Number);
        var b = await AddItem(MeasureType.Number);
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = a.Id, NumberValue = 1 });
        await AddAt(new DateTime(2026, 10, 23, 10, 0, 0), new Entry { TrackItemId = b.Id, NumberValue = 2 });

        Assert.Equal([1.0], (await _charts.GetChartAsync(a.Id)).Points.Select(p => p.Value));
    }

    [Fact]
    public async Task InactiveItem_StillHasChart()
    {
        var item = await AddItem(MeasureType.Number);
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = item.Id, NumberValue = 4 });
        await _items.DeactivateItemAsync(item.Id);

        Assert.Single((await _charts.GetChartAsync(item.Id)).Points);
    }

    [Fact]
    public async Task NoEntries_IsEmpty()
    {
        var item = await AddItem(MeasureType.Number);

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.True(chart.IsEmpty);
    }

    [Fact]
    public async Task Text_HasNoChart()
    {
        var item = await AddItem(MeasureType.Text);
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0), new Entry { TrackItemId = item.Id, TextValue = "deneme" });

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.Equal(ChartKind.None, chart.Kind);
        Assert.Empty(chart.Points);
    }

    [Fact]
    public async Task List_CountsEachSelection_IncludesZeroAndUsedInactive()
    {
        var item = await AddItem(MeasureType.List, ["Baş ağrısı", "Bulantı", "Halsizlik"], multi: true);
        var options = await _items.GetOptionsAsync(item.Id);
        int headache = options[0].Id, nausea = options[1].Id, fatigue = options[2].Id;
        await AddAt(new DateTime(2026, 10, 22, 9, 0, 0),
            new Entry { TrackItemId = item.Id, TextValue = EntryService.FormatListValue([headache, nausea]) });
        await AddAt(new DateTime(2026, 10, 23, 9, 0, 0),
            new Entry { TrackItemId = item.Id, TextValue = EntryService.FormatListValue([headache]) });
        await _items.DeactivateOptionAsync(nausea);
        var unused = await _items.AddOptionAsync(item.Id, "Baş dönmesi");
        await _items.DeactivateOptionAsync(unused.Id);

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.Equal(ChartKind.OptionCounts, chart.Kind);
        Assert.False(chart.IsEmpty);
        // Seçilmemiş pasif seçenek (Baş dönmesi) görünmez; seçilmemiş aktif seçenek 0 ile görünür.
        Assert.Equal(
            [("Baş ağrısı", true, 2), ("Bulantı", false, 1), ("Halsizlik", true, 0)],
            chart.Options.Select(o => (o.Text, o.IsActive, o.Count)));
        Assert.Equal(fatigue, chart.Options[2].OptionId);
    }

    [Fact]
    public async Task List_NoSelectionsInRange_IsEmpty()
    {
        var item = await AddItem(MeasureType.List, ["A", "B"]);

        var chart = await _charts.GetChartAsync(item.Id);

        Assert.Equal(2, chart.Options.Count);
        Assert.True(chart.IsEmpty);
    }

    [Fact]
    public async Task ZeroDays_Throws()
    {
        var item = await AddItem(MeasureType.Number);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _charts.GetChartAsync(item.Id, 0));
    }
}
