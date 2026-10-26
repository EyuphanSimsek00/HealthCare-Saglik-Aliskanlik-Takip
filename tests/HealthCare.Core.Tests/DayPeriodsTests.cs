using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class DayPeriodsTests
{
    [Theory]
    [InlineData(0, 30, DayPeriod.Evening)]
    [InlineData(4, 59, DayPeriod.Evening)]
    [InlineData(5, 0, DayPeriod.Morning)]
    [InlineData(11, 59, DayPeriod.Morning)]
    [InlineData(12, 0, DayPeriod.Noon)]
    [InlineData(16, 59, DayPeriod.Noon)]
    [InlineData(17, 0, DayPeriod.Evening)]
    [InlineData(23, 59, DayPeriod.Evening)]
    public void ForTime_SuggestsPeriodByHour(int hour, int minute, DayPeriod expected)
    {
        Assert.Equal(expected, DayPeriods.ForTime(new DateTime(2026, 10, 26, hour, minute, 0)));
    }
}
