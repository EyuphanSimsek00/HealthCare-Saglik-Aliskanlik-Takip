using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class DisplayNamesTests
{
    [Fact]
    public void EveryEnumValue_HasDistinctName()
    {
        AssertAllNamed<Area>(DisplayNames.Of);
        AssertAllNamed<MeasureType>(DisplayNames.Of);
        AssertAllNamed<Frequency>(DisplayNames.Of);
        AssertAllNamed<DayPeriod>(DisplayNames.Of);
    }

    private static void AssertAllNamed<T>(Func<T, string> name) where T : struct, Enum
    {
        var names = Enum.GetValues<T>().Select(name).ToList();
        Assert.All(names, n => Assert.False(string.IsNullOrWhiteSpace(n)));
        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Theory]
    [InlineData(Frequency.OncePerDay, "Günde bir")]
    [InlineData(Frequency.Event, "")]
    [InlineData(Frequency.Periodic, "")]
    public void Hint_OnlyOncePerDay(Frequency frequency, string expected) =>
        Assert.Equal(expected, DisplayNames.Hint(frequency));

    [Fact]
    public void Subtitles_CardShowsOnlyDose_SettingsShowsTypeAndFrequency()
    {
        var medicine = new TrackItem { Name = "Kas gevşetici", MeasureType = MeasureType.Medicine, Frequency = Frequency.OncePerDay, Dose = "500 mg" };
        var score = new TrackItem { Name = "Enerji", MeasureType = MeasureType.Score, Frequency = Frequency.Event };

        Assert.Equal("500 mg", DisplayNames.CardSubtitle(medicine));
        Assert.Equal("", DisplayNames.CardSubtitle(score));
        Assert.Equal("İlaç · Günde bir · 500 mg", DisplayNames.SettingsSubtitle(medicine));
        Assert.Equal("Puan · Olay", DisplayNames.SettingsSubtitle(score));
    }
}
