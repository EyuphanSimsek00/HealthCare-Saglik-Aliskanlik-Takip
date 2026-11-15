using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Tests;

public class EntryServiceTests : DatabaseTestBase
{
    private TrackItemService _items = null!;
    private EntryService _entries = null!;
    private int _itemCounter;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _items = new TrackItemService(Db, Clock);
        _entries = new EntryService(Db, Clock);
    }

    private async Task<TrackItem> BuiltIn(string name) =>
        (await _items.GetActiveItemsAsync(Area.Daily)).Single(i => i.Name == name);

    private Task<TrackItem> AddItem(MeasureType type, Frequency frequency = Frequency.Event, bool multi = false,
        IEnumerable<string>? options = null) =>
        _items.AddItemAsync(new TrackItem
        {
            Name = $"{type} {++_itemCounter}", Area = Area.Health, MeasureType = type, Frequency = frequency, MultiSelect = multi,
        }, options);

    // --- Gün ve zaman ---

    [Fact]
    public async Task Add_SetsTodayAndTimestampFromClock()
    {
        Clock.Now = new DateTime(2026, 10, 23, 14, 30, 0);
        var mood = await BuiltIn("Ruh hali");

        var entry = await _entries.AddEntryAsync(new Entry
        {
            TrackItemId = mood.Id, NumberValue = 4, Date = new DateTime(2026, 10, 1), Timestamp = new DateTime(2026, 10, 1),
        });

        Assert.Equal(new DateTime(2026, 10, 23), entry.Date);
        Assert.Equal(new DateTime(2026, 10, 23, 14, 30, 0), entry.Timestamp);
    }

    [Fact]
    public async Task Add_AfterMidnight_CountsAsNewDay()
    {
        Clock.Now = new DateTime(2026, 10, 24, 1, 0, 0);
        var mood = await BuiltIn("Ruh hali");

        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 3 });

        Assert.Equal(new DateTime(2026, 10, 24), entry.Date);
        Assert.Single(await _entries.GetEntriesForDateAsync(new DateTime(2026, 10, 24)));
        Assert.Empty(await _entries.GetEntriesForDateAsync(new DateTime(2026, 10, 23)));
    }

    [Fact]
    public async Task GetEntriesForDate_OrderedByTime()
    {
        var mood = await BuiltIn("Ruh hali");
        Clock.Now = new DateTime(2026, 10, 23, 9, 0, 0);
        var first = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        Clock.Now = new DateTime(2026, 10, 23, 18, 0, 0);
        var second = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 4 });

        var day = await _entries.GetEntriesForDateAsync(new DateTime(2026, 10, 23, 12, 0, 0));

        Assert.Equal([first.Id, second.Id], day.Select(e => e.Id));
    }

    [Fact]
    public async Task Add_ToInactiveItem_Throws()
    {
        var energy = await BuiltIn("Enerji");
        await _items.DeactivateItemAsync(energy.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 3 }));
    }

    // --- Düzeltme ---

    [Fact]
    public async Task Update_PastEntry_ChangesValue()
    {
        var mood = await BuiltIn("Ruh hali");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        Clock.Now = Clock.Now.AddDays(3);

        entry.NumberValue = 5;
        entry.Timestamp = entry.Timestamp.AddHours(2);
        await _entries.UpdateEntryAsync(entry);

        var stored = await Db.Connection.GetAsync<Entry>(entry.Id);
        Assert.Equal(5, stored.NumberValue);
        Assert.Equal(new DateTime(2026, 10, 23, 12, 0, 0), stored.Timestamp);
        Assert.Equal(new DateTime(2026, 10, 23), stored.Date);
    }

    // --- Ana ekrandan bugünkü değeri değiştirme ---

    [Fact]
    public async Task ReplaceToday_SetsTimeToNowAndMarksUpdated()
    {
        var weight = await AddItem(MeasureType.Number, Frequency.OncePerDay);
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = weight.Id, NumberValue = 72 });
        Clock.Now = Clock.Now.AddHours(3);

        entry.NumberValue = 71.8;
        await _entries.ReplaceTodayValueAsync(entry);

        var stored = await Db.Connection.GetAsync<Entry>(entry.Id);
        Assert.Equal(71.8, stored.NumberValue);
        Assert.Equal(Clock.Now, stored.Timestamp);
        Assert.Equal(Clock.Now, stored.UpdatedAt);
        Assert.True(stored.IsUpdated);
    }

    [Fact]
    public async Task ReplaceToday_Periodic_KeepsPeriodAndTime_MarksUpdated()
    {
        var item = await AddItem(MeasureType.YesNo, Frequency.Periodic);
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Morning });
        var measuredAt = entry.Timestamp;
        Clock.Now = Clock.Now.AddHours(10);

        entry.NumberValue = 0;
        entry.Period = DayPeriod.Evening;
        await _entries.ReplaceTodayValueAsync(entry);

        var stored = await Db.Connection.GetAsync<Entry>(entry.Id);
        Assert.Equal(DayPeriod.Morning, stored.Period);
        Assert.Equal(measuredAt, stored.Timestamp);
        Assert.True(stored.IsUpdated);
    }

    [Fact]
    public async Task ReplaceToday_EntryOfPastDay_ThrowsStale()
    {
        var weight = await AddItem(MeasureType.Number, Frequency.OncePerDay);
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = weight.Id, NumberValue = 72 });
        Clock.Now = Clock.Now.AddDays(1);

        entry.NumberValue = 70;

        await Assert.ThrowsAsync<StaleEntryException>(() => _entries.ReplaceTodayValueAsync(entry));
    }

    [Fact]
    public async Task ReplaceToday_DeletedEntry_ThrowsStale()
    {
        var weight = await AddItem(MeasureType.Number, Frequency.OncePerDay);
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = weight.Id, NumberValue = 72 });
        await Db.Connection.DeleteAsync(entry);

        entry.NumberValue = 70;

        await Assert.ThrowsAsync<StaleEntryException>(() => _entries.ReplaceTodayValueAsync(entry));
    }

    [Fact]
    public async Task NewEntry_IsNotMarkedUpdated()
    {
        var weight = await AddItem(MeasureType.Number, Frequency.OncePerDay);

        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = weight.Id, NumberValue = 72 });

        Assert.False((await Db.Connection.GetAsync<Entry>(entry.Id)).IsUpdated);
    }

    [Fact]
    public async Task Update_KeepsUpdatedMarkAndDoesNotAddIt()
    {
        var weight = await AddItem(MeasureType.Number, Frequency.OncePerDay);
        var replaced = await _entries.AddEntryAsync(new Entry { TrackItemId = weight.Id, NumberValue = 72 });
        await _entries.ReplaceTodayValueAsync(new Entry { Id = replaced.Id, TrackItemId = weight.Id, NumberValue = 73 });
        var mood = await BuiltIn("Ruh hali");
        var plain = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });

        // Kaydı düzelt sayfası kaydı baştan kurar; işaret alanı boş gelir.
        await _entries.UpdateEntryAsync(new Entry { Id = replaced.Id, TrackItemId = weight.Id, NumberValue = 74, Timestamp = Clock.Now });
        plain.NumberValue = 3;
        await _entries.UpdateEntryAsync(plain);

        Assert.True((await Db.Connection.GetAsync<Entry>(replaced.Id)).IsUpdated);
        Assert.False((await Db.Connection.GetAsync<Entry>(plain.Id)).IsUpdated);
    }

    [Fact]
    public async Task Update_MovingToAnotherDay_Throws()
    {
        var mood = await BuiltIn("Ruh hali");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });

        entry.Timestamp = entry.Timestamp.AddDays(-1);

        await Assert.ThrowsAsync<RuleViolationException>(() => _entries.UpdateEntryAsync(entry));
    }

    [Fact]
    public async Task Update_MovingTimeEarlierSameDay_Allowed()
    {
        var mood = await BuiltIn("Ruh hali");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });

        entry.Timestamp = Clock.Now.Date.AddHours(8);
        await _entries.UpdateEntryAsync(entry);

        Assert.Equal(Clock.Now.Date.AddHours(8), (await Db.Connection.GetAsync<Entry>(entry.Id)).Timestamp);
    }

    [Fact]
    public async Task Update_MovingTimeIntoFuture_Throws()
    {
        var mood = await BuiltIn("Ruh hali");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });

        entry.Timestamp = Clock.Now.AddMinutes(1);

        await Assert.ThrowsAsync<RuleViolationException>(() => _entries.UpdateEntryAsync(entry));
    }

    [Fact]
    public async Task Update_ChangingItem_Throws()
    {
        var mood = await BuiltIn("Ruh hali");
        var energy = await BuiltIn("Enerji");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });

        entry.TrackItemId = energy.Id;

        await Assert.ThrowsAsync<RuleViolationException>(() => _entries.UpdateEntryAsync(entry));
    }

    [Fact]
    public async Task Update_EntryOfInactiveItem_Allowed()
    {
        var energy = await BuiltIn("Enerji");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 2 });
        await _items.DeactivateItemAsync(energy.Id);

        entry.NumberValue = 3;
        await _entries.UpdateEntryAsync(entry);

        Assert.Equal(3, (await Db.Connection.GetAsync<Entry>(entry.Id)).NumberValue);
    }

    // --- Değer denetimi ---

    [Theory]
    [InlineData(MeasureType.Score, 1)]
    [InlineData(MeasureType.Score, 5)]
    [InlineData(MeasureType.Emoji, 3)]
    [InlineData(MeasureType.YesNo, 0)]
    [InlineData(MeasureType.YesNo, 1)]
    [InlineData(MeasureType.Medicine, 1)]
    [InlineData(MeasureType.Number, 2.5)]
    public async Task Add_ValidNumber_Succeeds(MeasureType type, double value)
    {
        var item = await AddItem(type);

        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = value, TextValue = "x" });

        Assert.Equal(value, entry.NumberValue);
        Assert.Null(entry.TextValue);
    }

    [Theory]
    [InlineData(MeasureType.Score, 0d)]
    [InlineData(MeasureType.Score, 6d)]
    [InlineData(MeasureType.Emoji, 2.5)]
    [InlineData(MeasureType.YesNo, 2d)]
    [InlineData(MeasureType.Medicine, -1d)]
    [InlineData(MeasureType.Number, double.NaN)]
    [InlineData(MeasureType.Score, null)]
    public async Task Add_InvalidNumber_Throws(MeasureType type, double? value)
    {
        var item = await AddItem(type);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = value }));
    }

    [Fact]
    public async Task Add_BloodPressure_NeedsBothValues()
    {
        var bp = await AddItem(MeasureType.BloodPressure);

        var ok = await _entries.AddEntryAsync(new Entry { TrackItemId = bp.Id, NumberValue = 120, Number2Value = 80 });

        Assert.Equal((120d, 80d), (ok.NumberValue!.Value, ok.Number2Value!.Value));
        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = bp.Id, NumberValue = 120 }));
    }

    [Fact]
    public async Task Add_Note_TrimsText_RejectsEmpty()
    {
        var note = await BuiltIn("Not");

        var ok = await _entries.AddEntryAsync(new Entry { TrackItemId = note.Id, TextValue = "  Bugün yürüdüm. " });

        Assert.Equal("Bugün yürüdüm.", ok.TextValue);
        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = note.Id, TextValue = "   " }));
    }

    [Fact]
    public async Task Add_Periodic_RequiresPeriod()
    {
        var item = await AddItem(MeasureType.YesNo, Frequency.Periodic);

        var ok = await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Noon });

        Assert.Equal(DayPeriod.Noon, (await Db.Connection.GetAsync<Entry>(ok.Id)).Period);
        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1 }));
    }

    [Fact]
    public async Task Add_NonPeriodic_ClearsPeriod()
    {
        var mood = await BuiltIn("Ruh hali");

        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 3, Period = DayPeriod.Morning });

        Assert.Null(entry.Period);
    }

    [Fact]
    public async Task Add_NegativeNumber_Throws_ZeroAllowed()
    {
        var water = await AddItem(MeasureType.Number);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = water.Id, NumberValue = -0.5 }));
        Assert.Equal(0, (await _entries.AddEntryAsync(new Entry { TrackItemId = water.Id, NumberValue = 0 })).NumberValue);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(24.5)]
    public async Task Add_DurationOutOfRange_Throws(double hours)
    {
        var sleep = await BuiltIn("Uyku");
        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = hours }));
    }

    [Fact]
    public async Task Add_Duration_StoresHours()
    {
        var sleep = await BuiltIn("Uyku");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 6.75 });
        Assert.Equal(6.75, (await Db.Connection.GetAsync<Entry>(entry.Id)).NumberValue);
    }

    // --- Geçmiş ---

    [Fact]
    public async Task DaySummaries_PastDaysOfArea_NewestFirst_TodayExcluded()
    {
        var mood = await BuiltIn("Ruh hali");
        var health = await AddItem(MeasureType.YesNo);
        var day1 = Clock.Now.Date;

        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 3 });
        await _entries.AddEntryAsync(new Entry { TrackItemId = health.Id, NumberValue = 1 });
        Clock.Now = Clock.Now.AddDays(2);
        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 4 });
        Clock.Now = Clock.Now.AddDays(1);
        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 5 }); // bugün: listede yok

        var days = await _entries.GetDaySummariesAsync(Area.Daily, Clock.Now);

        Assert.Equal([new DaySummary(day1.AddDays(2), 1), new DaySummary(day1, 2)], days);
    }

    [Fact]
    public async Task DaySummaries_WithoutArea_CountBothAreas()
    {
        var mood = await BuiltIn("Ruh hali");
        var health = await AddItem(MeasureType.YesNo);
        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        await _entries.AddEntryAsync(new Entry { TrackItemId = health.Id, NumberValue = 1 });
        var day1 = Clock.Now.Date;
        Clock.Now = Clock.Now.AddDays(1);

        Assert.Equal([new DaySummary(day1, 2)], await _entries.GetDaySummariesAsync(null, Clock.Now));
    }

    [Fact]
    public async Task DaySummaries_IncludeInactiveItems()
    {
        var energy = await BuiltIn("Enerji");
        await _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 3 });
        await _items.DeactivateItemAsync(energy.Id);
        Clock.Now = Clock.Now.AddDays(1);

        Assert.Single(await _entries.GetDaySummariesAsync(Area.Daily, Clock.Now));
    }

    [Fact]
    public async Task EntriesForItem_AllDays_NewestFirst_OnlyThatItem()
    {
        var mood = await BuiltIn("Ruh hali");
        var energy = await BuiltIn("Enerji");
        var first = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        await _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 3 });
        Clock.Now = Clock.Now.AddDays(1);
        var second = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 4 });

        var list = await _entries.GetEntriesForItemAsync(mood.Id);

        Assert.Equal([second.Id, first.Id], list.Select(e => e.Id));
    }

    // --- Silme ---

    [Fact]
    public async Task Delete_RemovesOnlyThatEntry()
    {
        var mood = await BuiltIn("Ruh hali");
        var first = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        var second = await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 4 });

        await _entries.DeleteEntryAsync(first.Id);

        var left = await _entries.GetEntriesForDateAsync(Clock.Now);
        Assert.Equal([second.Id], left.Select(e => e.Id));
    }

    [Fact]
    public async Task Delete_OncePerDay_AllowsNewEntrySameDay()
    {
        var sleep = await BuiltIn("Uyku");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 7 });

        await _entries.DeleteEntryAsync(entry.Id);
        await _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 8 });

        Assert.Equal(8, (await _entries.GetEntriesForDateAsync(Clock.Now)).Single().NumberValue);
    }

    [Fact]
    public async Task Delete_PastEntry_Allowed()
    {
        var energy = await BuiltIn("Enerji");
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = energy.Id, NumberValue = 3 });
        Clock.Now = Clock.Now.AddDays(2);

        await _entries.DeleteEntryAsync(entry.Id);

        Assert.Empty(await _entries.GetEntriesForDateAsync(entry.Date));
    }

    // --- Tekrar engeli ---

    [Fact]
    public async Task Add_OncePerDay_SecondSameDay_Throws_NextDay_Succeeds()
    {
        var sleep = await BuiltIn("Uyku");
        await _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 7 });

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 8 }));

        Clock.Now = Clock.Now.AddDays(1);
        await _entries.AddEntryAsync(new Entry { TrackItemId = sleep.Id, NumberValue = 8 });
    }

    [Fact]
    public async Task Add_Periodic_SamePeriodTwice_Throws_OtherPeriod_Succeeds()
    {
        var item = await AddItem(MeasureType.YesNo, Frequency.Periodic);
        await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Morning });

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 0, Period = DayPeriod.Morning }));

        await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Evening });
        Assert.Equal(2, (await _entries.GetEntriesForDateAsync(Clock.Now)).Count);
    }

    [Fact]
    public async Task Update_Periodic_ToTakenPeriod_Throws_SamePeriod_Allowed()
    {
        var item = await AddItem(MeasureType.YesNo, Frequency.Periodic);
        await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Morning });
        var noon = await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, NumberValue = 1, Period = DayPeriod.Noon });

        noon.NumberValue = 0;
        await _entries.UpdateEntryAsync(noon);

        noon.Period = DayPeriod.Morning;
        await Assert.ThrowsAsync<RuleViolationException>(() => _entries.UpdateEntryAsync(noon));
    }

    [Fact]
    public async Task Add_Event_ManyPerDay_Allowed()
    {
        var mood = await BuiltIn("Ruh hali");

        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 2 });
        await _entries.AddEntryAsync(new Entry { TrackItemId = mood.Id, NumberValue = 4 });

        Assert.Equal(2, (await _entries.GetEntriesForDateAsync(Clock.Now)).Count);
    }

    // --- Liste ---

    private async Task<(TrackItem Item, List<ListOption> Options)> AddSymptom(bool multi)
    {
        var item = await AddItem(MeasureType.List, multi: multi, options: ["Baş ağrısı", "Bulantı", "Halsizlik"]);
        return (item, await _items.GetOptionsAsync(item.Id));
    }

    [Fact]
    public async Task Add_List_MultiSelect_StoresIds()
    {
        var (item, o) = await AddSymptom(multi: true);

        var entry = await _entries.AddEntryAsync(new Entry
        {
            TrackItemId = item.Id, TextValue = EntryService.FormatListValue([o[0].Id, o[1].Id]),
        });

        Assert.Equal([o[0].Id, o[1].Id], EntryService.ParseListValue(entry.TextValue));
    }

    [Fact]
    public async Task Add_List_SingleSelect_RejectsTwo()
    {
        var (item, o) = await AddSymptom(multi: false);

        await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, TextValue = EntryService.FormatListValue([o[0].Id]) });
        await Assert.ThrowsAsync<RuleViolationException>(() => _entries.AddEntryAsync(new Entry
        {
            TrackItemId = item.Id, TextValue = EntryService.FormatListValue([o[0].Id, o[1].Id]),
        }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("999")]
    public async Task Add_List_InvalidSelection_Throws(string value)
    {
        var (item, _) = await AddSymptom(multi: true);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, TextValue = value }));
    }

    [Fact]
    public async Task Add_List_OptionOfOtherItem_Throws()
    {
        var (item, _) = await AddSymptom(multi: true);
        var (_, other) = await AddSymptom(multi: true);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, TextValue = other[0].Id.ToString() }));
    }

    [Fact]
    public async Task List_InactiveOption_RejectedForNew_KeptInOldEntry()
    {
        var (item, o) = await AddSymptom(multi: true);
        var old = await _entries.AddEntryAsync(new Entry
        {
            TrackItemId = item.Id, TextValue = EntryService.FormatListValue([o[0].Id, o[1].Id]),
        });

        await _items.DeactivateOptionAsync(o[1].Id);

        await Assert.ThrowsAsync<RuleViolationException>(() =>
            _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, TextValue = o[1].Id.ToString() }));

        // Eski kayıt düzeltilirken pasif seçenek korunabilir.
        old.TextValue = EntryService.FormatListValue([o[1].Id, o[2].Id]);
        await _entries.UpdateEntryAsync(old);
        Assert.Equal([o[1].Id, o[2].Id], EntryService.ParseListValue((await Db.Connection.GetAsync<Entry>(old.Id)).TextValue));
    }

    [Fact]
    public async Task List_RenamedOption_OldEntryStillPointsToSameOption()
    {
        var (item, o) = await AddSymptom(multi: true);
        var entry = await _entries.AddEntryAsync(new Entry { TrackItemId = item.Id, TextValue = o[1].Id.ToString() });

        await _items.RenameOptionAsync(o[1].Id, "Mide bulantısı");

        var id = EntryService.ParseListValue((await Db.Connection.GetAsync<Entry>(entry.Id)).TextValue).Single();
        Assert.Equal("Mide bulantısı", (await Db.Connection.GetAsync<ListOption>(id)).Text);
    }
}
