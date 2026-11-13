using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class ChartAxisTests
{
    private static ChartPoint P(double v, double? v2 = null) => new(new DateTime(2026, 10, 23), v, v2);

    [Theory]
    [InlineData(MeasureType.Score)]
    [InlineData(MeasureType.Emoji)]
    public void ScoreAndEmoji_FixedOneToFive(MeasureType type)
    {
        var scale = ChartAxis.ForValues(type, [P(3)]);

        Assert.Equal(1, scale.Min);
        Assert.Equal(5, scale.Max);
        Assert.Equal([1.0, 2, 3, 4, 5], scale.Ticks);
    }

    [Fact]
    public void Number_RoundsOutward()
    {
        var scale = ChartAxis.ForValues(MeasureType.Number, [P(70.3), P(74.8)]);

        Assert.True(scale.Min <= 70.3 && scale.Max >= 74.8);
        Assert.Equal(70, scale.Min);
        Assert.Equal(75, scale.Max);
    }

    [Fact]
    public void Duration_StartsAtZero()
    {
        var scale = ChartAxis.ForValues(MeasureType.Duration, [P(7), P(8.5)]);

        Assert.Equal(0, scale.Min);
        Assert.True(scale.Max >= 8.5);
    }

    [Fact]
    public void BloodPressure_CoversBothValues()
    {
        var scale = ChartAxis.ForValues(MeasureType.BloodPressure, [P(120, 80), P(135, 85)]);

        Assert.True(scale.Min <= 80);
        Assert.True(scale.Max >= 135);
    }

    [Fact]
    public void SingleValue_CenteredWithRoom()
    {
        var scale = ChartAxis.ForValues(MeasureType.Number, [P(72), P(72)]);

        Assert.True(scale.Min < 72 && scale.Max > 72);
    }

    [Fact]
    public void ZeroOnly_StillHasRange()
    {
        var scale = ChartAxis.ForValues(MeasureType.Number, [P(0)]);

        Assert.True(scale.Min < 0 && scale.Max > 0);
    }

    [Fact]
    public void Ticks_AreFewAndEvenlySpaced()
    {
        var scale = ChartAxis.Nice(0.1, 997);

        Assert.InRange(scale.Ticks.Count, 3, 6);
        var step = scale.Ticks[1] - scale.Ticks[0];
        for (var i = 1; i < scale.Ticks.Count; i++)
            Assert.Equal(step, scale.Ticks[i] - scale.Ticks[i - 1], 6);
        Assert.Equal(scale.Min, scale.Ticks[0]);
        Assert.Equal(scale.Max, scale.Ticks[^1]);
    }

    [Fact]
    public void DayLabels_SevenDays_EveryDay()
    {
        var labels = ChartAxis.DayLabels(new DateTime(2026, 11, 7), new DateTime(2026, 11, 13));

        Assert.Equal(7, labels.Count);
        Assert.Equal(new DateTime(2026, 11, 7), labels[0]);
    }

    [Fact]
    public void DayLabels_ThirtyDays_WeeklyEndingToday()
    {
        var labels = ChartAxis.DayLabels(new DateTime(2026, 10, 15), new DateTime(2026, 11, 13));

        Assert.Equal(
            [new DateTime(2026, 10, 16), new DateTime(2026, 10, 23), new DateTime(2026, 10, 30),
             new DateTime(2026, 11, 6), new DateTime(2026, 11, 13)],
            labels);
    }
}
