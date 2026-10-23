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
}
