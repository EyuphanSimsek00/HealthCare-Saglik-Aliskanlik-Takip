using HealthCare.Core.Data;
using HealthCare.Core.Models;

namespace HealthCare.Core.Tests;

public class DatabaseTests : DatabaseTestBase
{
    [Fact]
    public async Task Init_AddsFourBuiltInDailyItems()
    {
        var items = await Db.Connection.Table<TrackItem>().OrderBy(i => i.SortOrder).ToListAsync();

        Assert.Equal(["Ruh hali", "Enerji", "Uyku", "Not"], items.Select(i => i.Name));
        Assert.All(items, i =>
        {
            Assert.True(i.IsBuiltIn);
            Assert.True(i.IsActive);
            Assert.Equal(Area.Daily, i.Area);
        });
        Assert.Equal((MeasureType.Emoji, Frequency.Event), (items[0].MeasureType, items[0].Frequency));
        Assert.Equal((MeasureType.Score, Frequency.Event), (items[1].MeasureType, items[1].Frequency));
        Assert.Equal((MeasureType.Duration, Frequency.OncePerDay, (string?)null), (items[2].MeasureType, items[2].Frequency, items[2].Unit));
        Assert.Equal((MeasureType.Text, Frequency.Event), (items[3].MeasureType, items[3].Frequency));
    }

    [Fact]
    public async Task Init_AddsUpdatedAtColumnToOldDatabase_KeepingEntries()
    {
        // 2026-11-15 öncesi veri tabanında "güncellendi" sütunu yoktu; telefondaki gerçek veri böyle.
        var oldPath = Path.Combine(Path.GetTempPath(), $"healthcare-old-{Guid.NewGuid():N}.db3");
        var old = new SQLite.SQLiteAsyncConnection(oldPath);
        await old.ExecuteAsync("CREATE TABLE Entry (Id integer primary key autoincrement not null, TrackItemId integer, " +
            "Date bigint, Timestamp bigint, NumberValue float, Number2Value float, TextValue varchar, Period integer)");
        await old.ExecuteAsync("INSERT INTO Entry (TrackItemId, Date, Timestamp, NumberValue) VALUES (1, ?, ?, 72)",
            Clock.Now.Date.Ticks, Clock.Now.Ticks);
        await old.CloseAsync();

        var upgraded = new HealthCareDatabase(oldPath, Clock);
        try
        {
            await upgraded.InitAsync();
            var entry = (await upgraded.Connection.Table<Entry>().ToListAsync()).Single();
            Assert.Equal(72, entry.NumberValue);
            Assert.False(entry.IsUpdated);
        }
        finally
        {
            await upgraded.CloseAsync();
            try { File.Delete(oldPath); } catch (IOException) { }
        }
    }

    [Fact]
    public async Task Init_UpgradesOldNumberSleepToDuration_KeepingEntries()
    {
        // 2026-10-26 öncesi veri tabanı: Uyku Sayı (saat) tipindeydi.
        var sleep = (await Db.Connection.Table<TrackItem>().ToListAsync()).Single(i => i.Name == "Uyku");
        sleep.MeasureType = MeasureType.Number;
        sleep.Unit = "saat";
        await Db.Connection.UpdateAsync(sleep);
        await Db.Connection.InsertAsync(new Entry { TrackItemId = sleep.Id, Date = Clock.Now.Date, Timestamp = Clock.Now, NumberValue = 7.5 });

        var reopened = new HealthCareDatabase(DatabasePath, Clock);
        await reopened.InitAsync();

        var upgraded = await reopened.Connection.GetAsync<TrackItem>(sleep.Id);
        Assert.Equal((MeasureType.Duration, (string?)null), (upgraded.MeasureType, upgraded.Unit));
        Assert.Equal(7.5, (await reopened.Connection.Table<Entry>().FirstAsync()).NumberValue);
        await reopened.CloseAsync();
    }

    [Fact]
    public async Task Init_BuiltInsGetIcons()
    {
        var items = await Db.Connection.Table<TrackItem>().OrderBy(i => i.SortOrder).ToListAsync();
        Assert.Equal(["🙂", "⚡", "🌙", "📝"], items.Select(i => i.Icon));
    }

    [Fact]
    public async Task Init_OldItemsWithoutIcon_GetIconByNameOrMedicine()
    {
        // 2026-11-17 öncesi kalemlerin simgesi yoktu. Hazır adlar ve ilaçlar simge alır; bilinmeyen boş kalır (baş harf gösterilir).
        await Db.Connection.ExecuteAsync("UPDATE TrackItem SET Icon = NULL");
        await Db.Connection.ExecuteAsync("PRAGMA user_version = 0"); // simge gelmeden önceki veri tabanı
        await Db.Connection.InsertAllAsync(new[]
        {
            new TrackItem { Name = "Kilo", Area = Area.Health, MeasureType = MeasureType.Number },
            new TrackItem { Name = "Kas gevşetici", Area = Area.Health, MeasureType = MeasureType.Medicine },
            new TrackItem { Name = "Yürüyüş", Area = Area.Daily, MeasureType = MeasureType.Duration },
            new TrackItem { Name = "Kahve", Area = Area.Daily, MeasureType = MeasureType.Number, Icon = "☕" },
        });

        var reopened = new HealthCareDatabase(DatabasePath, Clock);
        await reopened.InitAsync();
        var icons = (await reopened.Connection.Table<TrackItem>().ToListAsync()).ToDictionary(i => i.Name, i => i.Icon);
        await reopened.CloseAsync();

        Assert.Equal("🌙", icons["Uyku"]);
        Assert.Equal("⚖️", icons["Kilo"]);
        Assert.Equal("💊", icons["Kas gevşetici"]);
        Assert.Null(icons["Yürüyüş"]);
        Assert.Equal("☕", icons["Kahve"]); // kullanıcının seçtiği simgeye dokunulmaz
    }

    [Fact]
    public async Task Init_IconUpgradeRunsOnce_LaterIconlessItemStaysEmpty()
    {
        // Simge geldikten sonra eklenmiş simgesiz kalem, adı hazır bir adla eşleşse de sonraki açılışta simge almaz.
        await Db.Connection.InsertAsync(new TrackItem { Name = "Su", Area = Area.Daily, MeasureType = MeasureType.Number });

        var reopened = new HealthCareDatabase(DatabasePath, Clock);
        await reopened.InitAsync();
        var water = (await reopened.Connection.Table<TrackItem>().ToListAsync()).Single(i => i.Name == "Su");
        await reopened.CloseAsync();

        Assert.Null(water.Icon);
    }

    [Fact]
    public async Task Init_ReopenSameFile_DoesNotDuplicateBuiltIns()
    {
        await Db.InitAsync();
        var reopened = new HealthCareDatabase(DatabasePath, Clock);
        await reopened.InitAsync();

        Assert.Equal(4, await reopened.Connection.Table<TrackItem>().CountAsync());
        await reopened.CloseAsync();
    }

    [Fact]
    public async Task Entry_RoundTripsAllFields()
    {
        var entry = new Entry
        {
            TrackItemId = 1,
            Date = new DateTime(2026, 10, 23),
            Timestamp = new DateTime(2026, 10, 23, 8, 15, 0),
            NumberValue = 120,
            Number2Value = 80,
            TextValue = "3;5",
            Period = DayPeriod.Evening,
        };
        await Db.Connection.InsertAsync(entry);

        var loaded = await Db.Connection.GetAsync<Entry>(entry.Id);

        Assert.Equivalent(entry, loaded);
    }

    [Fact]
    public async Task Entry_NullPeriod_StaysNull()
    {
        var entry = new Entry { TrackItemId = 1, Date = new DateTime(2026, 10, 23), Timestamp = new DateTime(2026, 10, 23, 9, 0, 0) };
        await Db.Connection.InsertAsync(entry);

        var loaded = await Db.Connection.GetAsync<Entry>(entry.Id);

        Assert.Null(loaded.Period);
        Assert.Null(loaded.NumberValue);
    }

    [Fact]
    public void ListTemplates_ContainWeatherAndSymptom()
    {
        Assert.Equal(["Hava durumu", "Semptom"], ListTemplates.All.Select(t => t.Name));
        Assert.False(ListTemplates.All[0].MultiSelect);
        Assert.True(ListTemplates.All[1].MultiSelect);
    }
}
