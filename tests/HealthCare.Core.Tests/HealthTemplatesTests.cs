using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Tests;

public class HealthTemplatesTests : DatabaseTestBase
{
    private TrackItemService _items = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _items = new TrackItemService(Db, Clock);
    }

    [Fact]
    public void All_HasTheChosenItems() =>
        Assert.Equal(
            ["Tansiyon", "Kan şekeri", "Kilo", "İlaç", "Nabız", "Baş ağrısı", "Sigara", "Alkol"],
            HealthTemplates.All.Select(t => t.Name));

    [Fact]
    public void Daily_HasTheChosenItems() =>
        Assert.Equal(["Su", "Egzersiz", "Kitap okuma", "Stres"], DailyTemplates.All.Select(t => t.Name));

    /// <summary>Her hazır kalem kendi alanına kurallara takılmadan eklenebilmeli; yer açmak için eklenen pasife çekilir.</summary>
    [Theory]
    [InlineData(Area.Health)]
    [InlineData(Area.Daily)]
    public async Task All_CanBeAddedToTheirArea(Area area)
    {
        var templates = area == Area.Health ? HealthTemplates.All : DailyTemplates.All;
        foreach (var t in templates)
        {
            var item = await _items.AddItemAsync(new TrackItem
            {
                Name = t.NameFromUser ? "Deneme ilacı" : t.Name,
                Area = area,
                MeasureType = t.MeasureType,
                Unit = t.Unit,
                Frequency = t.Frequency,
            });
            Assert.Equal(t.Unit, item.Unit);
            await _items.DeactivateItemAsync(item.Id);
        }
    }

    [Fact]
    public void Daily_UsesOnlyTypesAllowedInDaily() =>
        Assert.All(DailyTemplates.All, t => Assert.Contains(t.MeasureType, TrackItemService.AllowedTypes(Area.Daily)));

    [Fact]
    public void OnlyMedicineTakesNameFromUser() =>
        Assert.Equal([MeasureType.Medicine], HealthTemplates.All.Where(t => t.NameFromUser).Select(t => t.MeasureType));

    [Fact]
    public void CustomTypes_AreAllowedInHealth_AndExcludeBloodPressure()
    {
        Assert.All(HealthTemplates.CustomTypes, t => Assert.Contains(t, TrackItemService.AllowedTypes(Area.Health)));
        Assert.DoesNotContain(MeasureType.BloodPressure, HealthTemplates.CustomTypes);
    }
}
