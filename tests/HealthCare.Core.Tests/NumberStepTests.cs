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
    public void Apply_EmptyBox_PlusWritesOne_MinusWritesZero()
    {
        Assert.Equal("1", NumberStep.Apply("", 1));
        Assert.Equal("0", NumberStep.Apply("", -1));
        Assert.Equal("1", NumberStep.Apply(null, 1));
    }

    [Theory]
    [InlineData("1", "0")]
    [InlineData("1,5", "0,5")]
    [InlineData("0,5", "0")]
    public void Apply_CountsDownThroughOneToZero(string text, string expected) =>
        Assert.Equal(expected, NumberStep.Apply(text, -1));

    [Fact]
    public void Stepper_PlusThenMinus_FromEmpty_GivesEmptyBoxBack()
    {
        // Yanlışlıkla basılan + tek − ile tam geri alınmalı; kutu boş kalınca Kaydet de kaybolur.
        var stepper = new NumberStepper();
        var afterPlus = stepper.Step("", 1);
        Assert.Equal("1", afterPlus);
        Assert.Equal("", stepper.Step(afterPlus, -1));
    }

    [Fact]
    public void Stepper_MinusThenPlus_FromEmpty_GivesEmptyBoxBack()
    {
        var stepper = new NumberStepper();
        var afterMinus = stepper.Step("", -1);
        Assert.Equal("0", afterMinus);
        Assert.Equal("", stepper.Step(afterMinus, 1));
    }

    [Fact]
    public void Stepper_CountsDownFromLoadedValueToZero_WithoutEmptyStep()
    {
        // Kayıtlı ya da yazılmış değerden geri sayarken arada boş kutu olmamalı.
        var stepper = new NumberStepper();
        var text = "2";
        text = stepper.Step(text, -1);
        Assert.Equal("1", text);
        text = stepper.Step(text, -1);
        Assert.Equal("0", text);
    }

    [Fact]
    public void Stepper_PlusPlusMinusMinus_FromEmpty_GivesEmptyBoxBack()
    {
        // Boştan yalnızca düğmelerle oynanınca başlangıca dönüş kutuyu boşaltır (kullanıcı kararı).
        var stepper = new NumberStepper();
        var text = stepper.Step("", 1);
        text = stepper.Step(text, 1);
        Assert.Equal("2", text);
        text = stepper.Step(text, -1);
        Assert.Equal("1", text);
        Assert.Equal("", stepper.Step(text, -1));
    }

    [Fact]
    public void Stepper_MinusTwiceThenPlus_FromEmpty_GivesEmptyBoxBack()
    {
        // − ile başlandı: 0'da kalır, + başlangıca döndürür.
        var stepper = new NumberStepper();
        var text = stepper.Step("", -1);
        text = stepper.Step(text, -1);
        Assert.Equal("0", text);
        Assert.Equal("", stepper.Step(text, 1));
    }

    [Fact]
    public void Stepper_AfterEmptying_NextPressStartsAgain()
    {
        var stepper = new NumberStepper();
        var text = stepper.Step(stepper.Step("", 1), -1);
        Assert.Equal("", text);
        Assert.Equal("0", stepper.Step(text, -1));
    }

    [Fact]
    public void Stepper_AfterReset_SameTextCountsDownToZero()
    {
        // + + ile 2 yazılıp kaydedildi, sonra "Değiştir" kayıtlı 2'yi kutuya geri yazdı (aynı yazı): sayfa Reset çağırır,
        // kayıtlı değerden geri sayma 0'a inmeli.
        var stepper = new NumberStepper();
        stepper.Step(stepper.Step("", 1), 1);
        stepper.Reset();
        var text = stepper.Step("2", -1);
        Assert.Equal("1", text);
        Assert.Equal("0", stepper.Step(text, -1));
    }

    [Fact]
    public void Stepper_BoxChangedByHandAfterStep_CountsDownToZero()
    {
        // + ile 1 yazıldıktan sonra kutuya elle 2 yazıldı: artık boştan başlamış sayılmaz, 0'a iner.
        var stepper = new NumberStepper();
        stepper.Step("", 1);
        var text = stepper.Step("2", -1);
        Assert.Equal("1", text);
        Assert.Equal("0", stepper.Step(text, -1));
    }

    [Fact]
    public void Apply_ZeroStaysZero_AndCountsUp()
    {
        Assert.Equal("0", NumberStep.Apply("0", -1));
        Assert.Equal("1", NumberStep.Apply("0", 1));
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
