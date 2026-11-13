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
        var scale = ChartAxis.ForValues(MeasureType.Number, [P(70.5), P(74.5)]);

        Assert.Equal(70, scale.Min);
        Assert.Equal(75, scale.Max);
    }

    [Fact]
    public void ValuesOnEdge_GetOneStepOfRoom()
    {
        // 120/80 tam eksen çizgisine denk geliyordu; nokta kenara yapışmasın.
        var scale = ChartAxis.ForValues(MeasureType.BloodPressure, [P(120, 80)]);

        Assert.True(scale.Min < 80);
        Assert.True(scale.Max > 120);
    }

    [Fact]
    public void PositiveValues_AxisDoesNotGoBelowZero()
    {
        var scale = ChartAxis.ForValues(MeasureType.Number, [P(0), P(3)]);

        Assert.Equal(0, scale.Min);
    }

    [Fact]
    public void Duration_ZeroValue_AxisStaysAtZero()
    {
        var scale = ChartAxis.ForValues(MeasureType.Duration, [P(0), P(8)]);

        Assert.Equal(0, scale.Min);
        Assert.True(scale.Max > 8);
    }

    [Theory]
    [InlineData(1, 2, true)]   // aynı gün
    [InlineData(1, 26, true)]  // ertesi gün
    [InlineData(1, 49, false)] // arada bir kayıtsız gün
    public void ShouldConnect_OnlySameOrNextDay(int fromHour, int toHour, bool expected)
    {
        var start = new DateTime(2026, 10, 23);
        var a = new ChartPoint(start.AddHours(fromHour), 1);
        var b = new ChartPoint(start.AddHours(toHour), 1);

        Assert.Equal(expected, ChartAxis.ShouldConnect(a, b));
    }

    [Fact]
    public void ShouldConnect_LateNightToEarlyMorning_IsNextDay()
    {
        var a = new ChartPoint(new DateTime(2026, 10, 23, 23, 50, 0), 1);
        var b = new ChartPoint(new DateTime(2026, 10, 25, 0, 10, 0), 1);

        Assert.False(ChartAxis.ShouldConnect(a, b));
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

        Assert.InRange(scale.Ticks.Count, 3, 8);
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
