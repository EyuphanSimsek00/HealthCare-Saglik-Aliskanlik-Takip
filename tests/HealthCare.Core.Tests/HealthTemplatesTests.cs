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
    public void All_HasTheSevenChosenItems() =>
        Assert.Equal(
            ["Tansiyon", "Kan şekeri", "Kilo", "İlaç", "Nabız", "Baş ağrısı", "Sigara"],
            HealthTemplates.All.Select(t => t.Name));

    [Fact]
    public async Task All_CanBeAddedToHealthTogether()
    {
        // Yedisi birlikte eklenebilmeli: alan sınırı tam 7.
        foreach (var t in HealthTemplates.All)
        {
            await _items.AddItemAsync(new TrackItem
            {
                Name = t.NameFromUser ? "Deneme ilacı" : t.Name,
                Area = Area.Health,
                MeasureType = t.MeasureType,
                Unit = t.Unit,
                Frequency = t.Frequency,
            });
        }

        var active = await _items.GetActiveItemsAsync(Area.Health);
        Assert.Equal(7, active.Count);
        Assert.Equal("mmHg", active.Single(i => i.Name == "Tansiyon").Unit);
        Assert.Equal("paket", active.Single(i => i.Name == "Sigara").Unit);
    }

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
