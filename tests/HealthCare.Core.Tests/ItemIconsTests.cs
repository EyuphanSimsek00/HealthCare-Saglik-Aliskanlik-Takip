using HealthCare.Core.Data;
using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class ItemIconsTests
{
    [Fact]
    public void EveryReadyItemHasAnIconInTheChoiceList()
    {
        // Hazır kalemin simgesi seçim listesinde yoksa düzenlerken seçili görünmez.
        var names = new[] { "Ruh hali", "Enerji", "Uyku", BuiltInNames.Note }
            .Concat(DailyTemplates.All.Select(t => t.Name))
            .Concat(HealthTemplates.All.Select(t => t.Name));
        Assert.All(names, name => Assert.Contains(ItemIcons.ForName(name)!, ItemIcons.Choices));
    }

    [Fact]
    public void Choices_AreUnique() =>
        Assert.Equal(ItemIcons.Choices.Count, ItemIcons.Choices.Distinct().Count());

    [Theory]
    [InlineData("  KAN ŞEKERİ ", "🩸")]
    [InlineData("KITAP OKUMA", "📖")] // İngilizce klavye: noktasız büyük I
    [InlineData("İLAÇ", "💊")]
    public void ForName_IgnoresCaseAndSpaces(string name, string expected) =>
        Assert.Equal(expected, ItemIcons.ForName(name));

    [Fact]
    public void Display_SavedIconWins() =>
        Assert.Equal("🎯", ItemIcons.Display(new TrackItem { Name = "Uyku", Icon = "🎯" }));

    [Fact]
    public void Suggest_MedicineGetsPill() =>
        Assert.Equal("💊", ItemIcons.Suggest("Kas gevşetici", MeasureType.Medicine));

    [Theory]
    [InlineData("yürüyüş", "Y")]
    [InlineData("su", "S")] // hazır adla eşleşse de simgesiz kalem öneri almaz; yalnızca kayıt karar verir
    [InlineData("ishal", "İ")] // Türkçe büyük harf
    [InlineData("  ", "•")]
    public void Display_UnknownWithoutIcon_ShowsInitial(string name, string expected) =>
        Assert.Equal(expected, ItemIcons.Display(new TrackItem { Name = name, MeasureType = MeasureType.Score }));
}
