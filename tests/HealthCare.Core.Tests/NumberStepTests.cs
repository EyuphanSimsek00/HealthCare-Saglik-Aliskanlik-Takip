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
    public void Apply_ResultLongerThanBox_IsLeftAlone()
    {
        // Kutu 12 karakter alıyor; 13 haneli sonuç kırpılıp değeri on kat küçültürdü.
        Assert.Equal("999999999999", NumberStep.Apply("999999999999", 1, maxLength: 12));
        Assert.Equal("100", NumberStep.Apply("99", 1, maxLength: 3));
    }

    [Theory]
    [InlineData("7,5", 7.5)]
    [InlineData("7.5", 7.5)]
    [InlineData(" 12 ", 12)]
    public void TryParse_AcceptsCommaAndDot(string text, double expected)
    {
        Assert.True(NumberStep.TryParse(text, out var number));
        Assert.Equal(expected, number);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1,2,3")]
    [InlineData("abc")]
    public void TryParse_RejectsUnreadable(string text) =>
        Assert.False(NumberStep.TryParse(text, out _));

    [Fact]
    public void Apply_UnreadableText_IsLeftAlone() =>
        Assert.Equal("1,2,3", NumberStep.Apply("1,2,3", 1));
}
