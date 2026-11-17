using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Tests;

/// <summary>
/// Ana ekran, başka sayfadan dönünce veri değişmediyse kartları yeniden kurmaz (kaydedilmemiş seçimler kalsın diye).
/// Bunun için her yazma sayacı artırmalı, okuma artırmamalı.
/// </summary>
public class DataVersionTests : DatabaseTestBase
{
    private TrackItemService _items = null!;
    private EntryService _entries = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _items = new TrackItemService(Db, Clock);
        _entries = new EntryService(Db, Clock);
    }

    private async Task<TrackItem> EnergyAsync() =>
        (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");

    [Fact]
    public async Task Reading_DoesNotChangeVersion()
    {
        var before = Db.Version;
        await _items.GetActiveItemsAsync(Area.Daily);
        await _entries.GetEntriesForDateAsync(Clock.Now.Date);
        Assert.Equal(before, Db.Version);
    }

    [Fact]
    public async Task EntryAddUpdateDelete_EachChangeVersion()
    {
        var energy = await EnergyAsync();

        var v0 = Db.Version;
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 3 });
        var v1 = Db.Version;
        Assert.True(v1 > v0);

        entry.NumberValue = 4;
        await _entries.UpdateEntryAsync(entry);
        var v2 = Db.Version;
        Assert.True(v2 > v1);

        await _entries.DeleteEntryAsync(entry.Id);
        Assert.True(Db.Version > v2);
    }

    [Fact]
    public async Task ItemChanges_ChangeVersion()
    {
        var energy = await EnergyAsync();

        var v0 = Db.Version;
        await _items.DeactivateItemAsync(energy.Id);
        var v1 = Db.Version;
        Assert.True(v1 > v0);

        await _items.ReactivateItemAsync(energy.Id);
        var v2 = Db.Version;
        Assert.True(v2 > v1);

        // Sıralama UpdateAll ile toplu yazılıyor; o da sayılmalı.
        var ids = (await _items.GetActiveItemsAsync(Area.Daily)).Select(i => i.Id).Reverse().ToList();
        await _items.ReorderItemsAsync(Area.Daily, ids);
        Assert.True(Db.Version > v2);
    }
}
