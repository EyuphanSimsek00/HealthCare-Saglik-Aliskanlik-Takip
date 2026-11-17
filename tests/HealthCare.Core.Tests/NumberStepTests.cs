using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class NumberStepTests
{
    [Theory]
    [InlineData("72", 1, "73")]
    [InlineData("72", -1, "71")]
    [InlineData("72,5", 1, "73,5")]
    [InlineData("72.5", -1, "71.5")]
    [InlineData(" 8 ", 1, "9")]
    [InlineData("0,3", 1, "1,3")]
    public void Apply_StepsByOne_KeepingFractionAndSeparator(string text, int delta, string expected) =>
        Assert.Equal(expected, NumberStep.Apply(text, delta));

    [Theory]
    [InlineData("0", "0")]
    [InlineData("0,5", "0")]
    public void Apply_NeverGoesBelowZero(string text, string expected) =>
        Assert.Equal(expected, NumberStep.Apply(text, -1));

    [Fact]
    public void Apply_EmptyBox_PlusWritesOne_MinusDoesNothing()
    {
        Assert.Equal("1", NumberStep.Apply("", 1));
        Assert.Equal("", NumberStep.Apply("", -1));
        Assert.Equal("1", NumberStep.Apply(null, 1));
    }

    [Fact]
    public void Apply_UnreadableText_IsLeftAlone() =>
        Assert.Equal("1,2,3", NumberStep.Apply("1,2,3", 1));
}
