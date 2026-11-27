using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Tests;

public class TrackItemServiceTests : DatabaseTestBase
{
    private TrackItemService _items = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _items = new TrackItemService(Db, Clock);
    }

    private static TrackItem NewItem(string name, Area area = Area.Daily, MeasureType type = MeasureType.Score) =>
        new() { Name = name, Area = area, MeasureType = type, Frequency = Frequency.Event };

    [Fact]
    public async Task AddItem_UpToSevenPerArea_Succeeds()
    {
        // 4 hazır kalem + 3 yeni = 7
        for (var i = 1; i <= 3; i++)
            await _items.AddItemAsync(NewItem($"Kalem {i}"));

        var active = await _items.GetActiveItemsAsync(Area.Daily);
        Assert.Equal(7, active.Count);
        Assert.Equal("Kalem 3", active[^1].Name);
    }

    [Fact]
    public async Task AddItem_EighthInArea_Throws()
    {
        for (var i = 1; i <= 3; i++)
            await _items.AddItemAsync(NewItem($"Kalem {i}"));

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddItemAsync(NewItem("Fazla")));
    }

    [Fact]
    public async Task AddItem_LimitIsPerArea()
    {
        for (var i = 1; i <= 3; i++)
            await _items.AddItemAsync(NewItem($"Kalem {i}"));

        for (var i = 1; i <= 7; i++)
            await _items.AddItemAsync(NewItem($"Sağlık {i}", Area.Health));

        Assert.Equal(7, (await _items.GetActiveItemsAsync(Area.Health)).Count);
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddItemAsync(NewItem("Fazla", Area.Health)));
    }

    [Fact]
    public async Task DeactivateItem_FreesSlot_AndKeepsRow()
    {
        for (var i = 1; i <= 3; i++)
            await _items.AddItemAsync(NewItem($"Kalem {i}"));
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");

        await _items.DeactivateItemAsync(energy.Id);
        await _items.AddItemAsync(NewItem("Yeni"));

        var stored = await _items.GetItemAsync(energy.Id);
        Assert.False(stored.IsActive);
        Assert.DoesNotContain(await _items.GetActiveItemsAsync(Area.Daily), i => i.Id == energy.Id);
    }

    [Fact]
    public async Task ReactivateItem_ReturnsToEnd()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        await _items.ReactivateItemAsync(energy.Id);

        var active = await _items.GetActiveItemsAsync(Area.Daily);
        Assert.Equal("Enerji", active[^1].Name);
    }

    [Fact]
    public async Task ReactivateItem_AreaFull_Throws()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);
        for (var i = 0; i < 4; i++)
            await _items.AddItemAsync(NewItem($"Kalem {i}"));

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.ReactivateItemAsync(energy.Id));
    }

    [Fact]
    public async Task ReactivateItem_SameNameActive_Throws()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);
        await _items.AddItemAsync(NewItem("enerji"));

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.ReactivateItemAsync(energy.Id));
    }

    [Fact]
    public async Task FindInactiveByName_InactiveItem_IsFound_IgnoringCase()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        var found = await _items.FindInactiveByNameAsync(Area.Daily, "enerji");

        Assert.Equal(energy.Id, found?.Id);
    }

    [Fact]
    public async Task FindInactiveByName_ActiveItemWithSameName_ReturnsNull()
    {
        // Aynı adla aktif kalem varsa çip "eklendi" sayılır; pasif eskisi yeniden aktif edilemez.
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);
        await _items.AddItemAsync(NewItem("Enerji"));

        Assert.Null(await _items.FindInactiveByNameAsync(Area.Daily, "Enerji"));
    }

    [Fact]
    public async Task FindInactiveByName_SeveralInactive_ReturnsLatest()
    {
        var first = await _items.AddItemAsync(NewItem("Su"));
        await _items.DeactivateItemAsync(first.Id);
        var second = await _items.AddItemAsync(NewItem("Su"));
        await _items.DeactivateItemAsync(second.Id);

        var found = await _items.FindInactiveByNameAsync(Area.Daily, "Su");

        Assert.Equal(second.Id, found?.Id);
    }

    [Fact]
    public async Task FindInactiveByName_NoneOrOtherArea_ReturnsNull()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        Assert.Null(await _items.FindInactiveByNameAsync(Area.Daily, "Olmayan"));
        Assert.Null(await _items.FindInactiveByNameAsync(Area.Health, "Enerji"));
    }

    [Fact]
    public async Task ReorderItems_SavesGivenOrder()
    {
        var daily = await _items.GetActiveItemsAsync(Area.Daily);
        var order = daily.Select(i => i.Id).Reverse().ToList();

        await _items.ReorderItemsAsync(Area.Daily, order);

        Assert.Equal(["Not", "Uyku", "Enerji", "Ruh hali"], (await _items.GetActiveItemsAsync(Area.Daily)).Select(i => i.Name));
    }

    [Fact]
    public async Task ReorderItems_InactiveItemIgnored_ReactivatedGoesToEnd()
    {
        var daily = await _items.GetActiveItemsAsync(Area.Daily);
        var energy = daily.Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        var rest = (await _items.GetActiveItemsAsync(Area.Daily)).Select(i => i.Id).Reverse().ToList();
        await _items.ReorderItemsAsync(Area.Daily, rest);
        await _items.ReactivateItemAsync(energy.Id);

        Assert.Equal(["Not", "Uyku", "Ruh hali", "Enerji"], (await _items.GetActiveItemsAsync(Area.Daily)).Select(i => i.Name));
    }

    [Fact]
    public async Task ReorderItems_ListDoesNotMatch_ThrowsAndKeepsOrder()
    {
        var daily = await _items.GetActiveItemsAsync(Area.Daily);
        var ids = daily.Select(i => i.Id).ToList();

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.ReorderItemsAsync(Area.Daily, ids.Skip(1).ToList()));
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.ReorderItemsAsync(Area.Daily, [ids[0], ids[0], ids[1], ids[2]]));
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.ReorderItemsAsync(Area.Daily, [.. ids.Skip(1), 9999]));

        Assert.Equal(daily.Select(i => i.Name), (await _items.GetActiveItemsAsync(Area.Daily)).Select(i => i.Name));
    }

    [Fact]
    public async Task DeactivateItem_Note_Throws()
    {
        var note = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Not");

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.DeactivateItemAsync(note.Id));
        Assert.True((await _items.GetItemAsync(note.Id)).IsActive);
    }

    [Theory]
    [InlineData(MeasureType.BloodPressure)]
    [InlineData(MeasureType.Medicine)]
    public async Task AddItem_HealthOnlyType_InDaily_Throws_InHealth_Succeeds(MeasureType type)
    {
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddItemAsync(NewItem("X", Area.Daily, type)));

        await _items.AddItemAsync(NewItem("X", Area.Health, type));
    }

    [Fact]
    public void AllowedTypes_DailyExcludesHealthOnly_HealthHasAll()
    {
        Assert.DoesNotContain(MeasureType.BloodPressure, TrackItemService.AllowedTypes(Area.Daily));
        Assert.DoesNotContain(MeasureType.Medicine, TrackItemService.AllowedTypes(Area.Daily));
        Assert.Contains(MeasureType.Duration, TrackItemService.AllowedTypes(Area.Daily));
        Assert.Equal(7, TrackItemService.AllowedTypes(Area.Daily).Count);
        Assert.Equal(Enum.GetValues<MeasureType>().Length, TrackItemService.AllowedTypes(Area.Health).Count);
    }

    [Fact]
    public async Task AllItems_ActiveFirstThenInactive()
    {
        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        var all = await _items.GetAllItemsAsync(Area.Daily);

        Assert.Equal(["Ruh hali", "Uyku", "Not", "Enerji"], all.Select(i => i.Name));
        Assert.False(all[^1].IsActive);
    }

    [Fact]
    public async Task AddItem_SameNameInSameArea_Throws()
    {
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddItemAsync(NewItem(" uyku ")));
    }

    [Fact]
    public async Task AddItem_SameNameInOtherArea_OrAfterDeactivation_Succeeds()
    {
        await _items.AddItemAsync(NewItem("Uyku", Area.Health));

        var energy = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Enerji");
        await _items.DeactivateItemAsync(energy.Id);
        await _items.AddItemAsync(NewItem("Enerji"));

        Assert.Single(await _items.GetActiveItemsAsync(Area.Daily), i => i.Name == "Enerji");
    }

    [Fact]
    public async Task AddItem_EmptyName_Throws()
    {
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddItemAsync(NewItem("  ")));
    }

    [Fact]
    public async Task AddItem_BloodPressure_ForcesUnit()
    {
        var item = NewItem("Tansiyon", Area.Health, MeasureType.BloodPressure);
        item.Unit = "başka";

        var saved = await _items.AddItemAsync(item);

        Assert.Equal("mmHg", (await _items.GetItemAsync(saved.Id)).Unit);
    }

    [Fact]
    public async Task AddItem_List_AddsOptionsInOrder()
    {
        var item = NewItem("Semptom", Area.Health, MeasureType.List);
        item.MultiSelect = true;

        var saved = await _items.AddItemAsync(item, ["Baş ağrısı", "Bulantı"]);

        var options = await _items.GetOptionsAsync(saved.Id);
        Assert.Equal(["Baş ağrısı", "Bulantı"], options.Select(o => o.Text));
        Assert.True((await _items.GetItemAsync(saved.Id)).MultiSelect);
    }

    [Theory]
    [InlineData("")]                   // seçenek yok
    [InlineData("Bulantı| bulantı ")]  // tekrar
    [InlineData("Bulantı|  ")]         // boş seçenek
    public async Task AddItem_List_InvalidOptions_Throws_AndAddsNothing(string joined)
    {
        var options = joined.Length == 0 ? [] : joined.Split('|');

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _items.AddItemAsync(NewItem("Semptom", Area.Health, MeasureType.List), options));

        Assert.Empty(await _items.GetActiveItemsAsync(Area.Health));
    }

    [Fact]
    public async Task AddItem_List_NullOptions_Throws()
    {
        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _items.AddItemAsync(NewItem("Semptom", Area.Health, MeasureType.List)));
    }

    [Fact]
    public async Task AddItem_NonList_ClearsMultiSelect()
    {
        var item = NewItem("Su");
        item.MultiSelect = true;

        var saved = await _items.AddItemAsync(item);

        Assert.False((await _items.GetItemAsync(saved.Id)).MultiSelect);
    }

    [Fact]
    public async Task AddOption_ToNonListItem_Throws()
    {
        var saved = await _items.AddItemAsync(NewItem("Su"));

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddOptionAsync(saved.Id, "Bir"));
    }

    [Fact]
    public async Task AddOption_Duplicate_Throws()
    {
        var saved = await _items.AddItemAsync(NewItem("Hava", type: MeasureType.List), ["Güneşli"]);

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.AddOptionAsync(saved.Id, "güneşli"));
    }

    [Fact]
    public async Task RenameOption_KeepsId()
    {
        var saved = await _items.AddItemAsync(NewItem("Semptom", type: MeasureType.List), ["Bulantı"]);
        var option = (await _items.GetOptionsAsync(saved.Id)).Single();

        await _items.RenameOptionAsync(option.Id, "Mide bulantısı");

        var renamed = (await _items.GetOptionsAsync(saved.Id)).Single();
        Assert.Equal(option.Id, renamed.Id);
        Assert.Equal("Mide bulantısı", renamed.Text);
    }

    [Fact]
    public async Task RenameOption_ToEmpty_Throws()
    {
        var saved = await _items.AddItemAsync(NewItem("Semptom", type: MeasureType.List), ["Bulantı"]);
        var option = (await _items.GetOptionsAsync(saved.Id)).Single();

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.RenameOptionAsync(option.Id, " "));
    }

    [Fact]
    public async Task DeactivateOption_LastActive_Throws()
    {
        var saved = await _items.AddItemAsync(NewItem("Hava", type: MeasureType.List), ["Güneşli"]);
        var only = (await _items.GetOptionsAsync(saved.Id)).Single();

        await Assert.ThrowsAsync<RuleViolationException>(() => _items.DeactivateOptionAsync(only.Id));
    }

    [Fact]
    public async Task UpdateItem_RenamesAndSetsUnit_KeepsType()
    {
        var item = await _items.AddItemAsync(NewItem("Adım", type: MeasureType.Number));

        await _items.UpdateItemAsync(item.Id, " Yürüyüş ", "adım", "500 mg", null);

        var updated = await _items.GetItemAsync(item.Id);
        Assert.Equal(("Yürüyüş", "adım", (string?)null, MeasureType.Number), (updated.Name, updated.Unit, updated.Dose, updated.MeasureType));
    }

    [Fact]
    public async Task UpdateItem_ChangesIcon_EmptyClearsIt()
    {
        var item = NewItem("Yürüyüş", type: MeasureType.Duration);
        item.Icon = "🚶";
        item = await _items.AddItemAsync(item);

        await _items.UpdateItemAsync(item.Id, item.Name, null, null, "🏃");
        Assert.Equal("🏃", (await _items.GetItemAsync(item.Id)).Icon);

        // Seçicide seçim kaldırılınca kalem simgesiz kalır; ekranda baş harfi görünür.
        await _items.UpdateItemAsync(item.Id, item.Name, null, null, " ");
        Assert.Null((await _items.GetItemAsync(item.Id)).Icon);
    }

    [Fact]
    public async Task AddItem_SavesIcon_BlankBecomesNull()
    {
        var withIcon = NewItem("Kahve", type: MeasureType.Number);
        withIcon.Icon = " ☕ ";
        var blank = NewItem("Meditasyon", type: MeasureType.Duration);
        blank.Icon = "  ";

        Assert.Equal("☕", (await _items.GetItemAsync((await _items.AddItemAsync(withIcon)).Id)).Icon);
        Assert.Null((await _items.GetItemAsync((await _items.AddItemAsync(blank)).Id)).Icon);
    }

    [Fact]
    public async Task UpdateItem_BuiltInRenameAllowed_NoteRenameThrows()
    {
        var daily = await _items.GetActiveItemsAsync(Area.Daily);
        await _items.UpdateItemAsync(daily.Single(i => i.Name == "Ruh hali").Id, "Duygu durumu", null, null, null);

        var note = daily.Single(i => i.Name == "Not");
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.UpdateItemAsync(note.Id, "Günlük notu", null, null, null));
        await _items.UpdateItemAsync(note.Id, "Not", null, null, null); // ad aynı kalırsa sorun yok
    }

    [Theory]
    [InlineData("enerji")]
    [InlineData("  ")]
    public async Task UpdateItem_SameNameOrEmpty_Throws(string name)
    {
        var mood = (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == "Ruh hali");
        await Assert.ThrowsAsync<RuleViolationException>(() => _items.UpdateItemAsync(mood.Id, name, null, null, null));
    }

    [Fact]
    public async Task DeactivateOption_HiddenFromActive_VisibleWithInactive()
    {
        var saved = await _items.AddItemAsync(NewItem("Semptom", type: MeasureType.List), ["Bulantı", "Baş dönmesi"]);
        var dizzy = (await _items.GetOptionsAsync(saved.Id)).Single(o => o.Text == "Baş dönmesi");

        await _items.DeactivateOptionAsync(dizzy.Id);

        Assert.Equal(["Bulantı"], (await _items.GetOptionsAsync(saved.Id)).Select(o => o.Text));
        Assert.Equal(2, (await _items.GetOptionsAsync(saved.Id, includeInactive: true)).Count);
    }
}
