using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class EntryTextTests
{
    private static string ValueOf(MeasureType type, Entry entry, string? unit = null, IReadOnlyCollection<ListOption>? options = null) =>
        EntryText.Value(new TrackItem { Name = "Kalem", MeasureType = type, Unit = unit }, entry, options ?? []);

    [Fact]
    public void Emoji_ShowsFace() =>
        Assert.Equal("🙂", ValueOf(MeasureType.Emoji, new Entry { NumberValue = 4 }));

    [Fact]
    public void Score_ShowsOutOfFive() =>
        Assert.Equal("3/5", ValueOf(MeasureType.Score, new Entry { NumberValue = 3 }));

    [Theory]
    [InlineData(1, "Var")]
    [InlineData(0, "Yok")]
    public void YesNo_ShowsWord(double value, string expected) =>
        Assert.Equal(expected, ValueOf(MeasureType.YesNo, new Entry { NumberValue = value }));

    [Theory]
    [InlineData(1, "Alındı")]
    [InlineData(0, "Alınmadı")]
    public void Medicine_ShowsTaken(double value, string expected) =>
        Assert.Equal(expected, ValueOf(MeasureType.Medicine, new Entry { NumberValue = value }));

    [Fact]
    public void Number_UsesTurkishDecimalAndUnit() =>
        Assert.Equal("7,5 saat", ValueOf(MeasureType.Number, new Entry { NumberValue = 7.5 }, "saat"));

    [Fact]
    public void Number_WithoutUnit() =>
        Assert.Equal("2", ValueOf(MeasureType.Number, new Entry { NumberValue = 2 }));

    [Fact]
    public void BloodPressure_ShowsBothValues() =>
        Assert.Equal("120/80 mmHg", ValueOf(MeasureType.BloodPressure, new Entry { NumberValue = 120, Number2Value = 80 }, "mmHg"));

    [Theory]
    [InlineData(7.5, "7 sa 30 dk")]
    [InlineData(8, "8 sa")]
    [InlineData(0.75, "45 dk")]
    [InlineData(0, "0 dk")]
    [InlineData(6.0833333, "6 sa 5 dk")]
    public void Duration_ShowsHoursAndMinutes(double hours, string expected) =>
        Assert.Equal(expected, ValueOf(MeasureType.Duration, new Entry { NumberValue = hours }));

    [Fact]
    public void Text_ShowsText() =>
        Assert.Equal("Yürüyüş", ValueOf(MeasureType.Text, new Entry { TextValue = "Yürüyüş" }));

    [Fact]
    public void List_ShowsOptionNamesInSavedOrder_IncludingInactive()
    {
        ListOption[] options =
        [
            new() { Id = 1, Text = "Baş ağrısı" },
            new() { Id = 2, Text = "Bulantı", IsActive = false },
            new() { Id = 3, Text = "Halsizlik" },
        ];
        Assert.Equal("Halsizlik, Bulantı", ValueOf(MeasureType.List, new Entry { TextValue = "3;2" }, options: options));
    }

    [Fact]
    public void Title_AddsPeriod()
    {
        var item = new TrackItem { Name = "Kahve" };
        Assert.Equal("Kahve · Öğle", EntryText.Title(item, new Entry { Period = DayPeriod.Noon }));
        Assert.Equal("Kahve", EntryText.Title(item, new Entry()));
    }

    private static readonly DateTime Day = new(2026, 11, 16);

    [Fact]
    public void TodayLine_Empty_WhenNoEntries() =>
        Assert.Equal("", EntryText.TodayLine(new TrackItem { MeasureType = MeasureType.Score }, [], []));

    [Fact]
    public void TodayLine_ListsEntriesInTimeOrder()
    {
        var item = new TrackItem { MeasureType = MeasureType.Score };
        Entry[] entries =
        [
            new() { NumberValue = 4, Timestamp = Day.AddHours(14).AddMinutes(20) },
            new() { NumberValue = 3, Timestamp = Day.AddHours(9).AddMinutes(10) },
        ];

        Assert.Equal("Bugün: 3/5 (09:10) · 4/5 (14:20)", EntryText.TodayLine(item, entries, []));
    }

    [Fact]
    public void TodayLine_ShowsLastThreeWithEllipsis()
    {
        var item = new TrackItem { MeasureType = MeasureType.Number };
        var entries = Enumerable.Range(1, 5).Select(i => new Entry { NumberValue = i, Timestamp = Day.AddHours(i) });

        Assert.Equal("Bugün: … 3 (03:00) · 4 (04:00) · 5 (05:00)", EntryText.TodayLine(item, entries, []));
    }

    [Fact]
    public void TodayLine_UpdatedOncePerDay_ShowsUnitAndMark()
    {
        var item = new TrackItem { MeasureType = MeasureType.Number, Unit = "kg" };
        var at = Day.AddHours(23).AddMinutes(40);

        Assert.Equal("Bugün: 79 kg (23:40 · güncellendi)",
            EntryText.TodayLine(item, [new Entry { NumberValue = 79, Timestamp = at, UpdatedAt = at }], []));
    }

    [Fact]
    public void TodayLine_Periodic_AddsPeriodName()
    {
        var item = new TrackItem { MeasureType = MeasureType.YesNo };
        Entry[] entries =
        [
            new() { NumberValue = 1, Period = DayPeriod.Morning, Timestamp = Day.AddHours(8) },
            new() { NumberValue = 0, Period = DayPeriod.Evening, Timestamp = Day.AddHours(20) },
        ];

        Assert.Equal("Bugün: Sabah Var (08:00) · Akşam Yok (20:00)", EntryText.TodayLine(item, entries, []));
    }

    [Fact]
    public void TodayLine_ShortensLongText()
    {
        var item = new TrackItem { MeasureType = MeasureType.Text };
        var line = EntryText.TodayLine(item, [new Entry { TextValue = new string('a', 50), Timestamp = Day }], []);

        Assert.Equal($"Bugün: {new string('a', 29)}… (00:00)", line);
    }

    [Fact]
    public void TodayLine_DoesNotSplitEmoji()
    {
        var item = new TrackItem { MeasureType = MeasureType.Text };
        var text = new string('a', 28) + "😊😊😊";

        var line = EntryText.TodayLine(item, [new Entry { TextValue = text, Timestamp = Day }], []);

        Assert.Equal($"Bugün: {new string('a', 28)}😊… (00:00)", line);
    }

    [Fact]
    public void Time_AddsUpdatedOnlyWhenUpdated()
    {
        var at = new DateTime(2026, 11, 15, 22, 35, 0);
        Assert.Equal("22:35", EntryText.Time(new Entry { Timestamp = at }));
        Assert.Equal("22:35 · güncellendi", EntryText.Time(new Entry { Timestamp = at, UpdatedAt = at }));
    }
}
