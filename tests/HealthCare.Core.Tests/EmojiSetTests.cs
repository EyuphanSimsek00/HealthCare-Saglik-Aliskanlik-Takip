using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class EmojiSetTests
{
    [Fact]
    public void Faces_AreFiveDistinct_InAgreedOrder()
    {
        Assert.Equal(["😢", "🙁", "😐", "🙂", "😁"], EmojiSet.Faces);
        Assert.Equal(5, EmojiSet.Faces.Distinct().Count());
    }

    [Theory]
    [InlineData(1, "😢")]
    [InlineData(5, "😁")]
    public void ForValue_MapsScoreToFace(int value, string face)
    {
        Assert.Equal(face, EmojiSet.ForValue(value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void ForValue_OutOfRange_Throws(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EmojiSet.ForValue(value));
    }
}
