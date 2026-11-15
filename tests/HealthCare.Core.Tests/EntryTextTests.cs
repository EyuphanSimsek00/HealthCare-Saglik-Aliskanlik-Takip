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

    [Fact]
    public void Time_AddsUpdatedOnlyWhenUpdated()
    {
        var at = new DateTime(2026, 11, 15, 22, 35, 0);
        Assert.Equal("22:35", EntryText.Time(new Entry { Timestamp = at }));
        Assert.Equal("22:35 · güncellendi", EntryText.Time(new Entry { Timestamp = at, UpdatedAt = at }));
    }
}
