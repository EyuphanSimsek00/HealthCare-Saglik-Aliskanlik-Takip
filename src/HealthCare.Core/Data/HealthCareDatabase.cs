using HealthCare.Core.Models;
using SQLite;

namespace HealthCare.Core.Data;

/// <summary>
/// Yerel SQLite veri tabanı. Tabloları oluşturur ve ilk açılışta hazır kalemleri bir kez ekler.
/// </summary>
public class HealthCareDatabase
{
    public SQLiteAsyncConnection Connection { get; }

    private readonly TimeProvider _time;

    public HealthCareDatabase(string databasePath, TimeProvider? time = null)
    {
        Connection = new SQLiteAsyncConnection(databasePath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
        _time = time ?? TimeProvider.System;
    }

    private Task? _init;

    /// <summary>Birden çok kez çağrılabilir; hazırlık yalnızca bir kez yapılır, sonraki çağrılar onu bekler.</summary>
    public Task InitAsync() => _init ??= InitCoreAsync();

    private async Task InitCoreAsync()
    {
        await Connection.CreateTablesAsync<TrackItem, ListOption, Entry>();

        if (await Connection.Table<TrackItem>().CountAsync() == 0)
            await SeedAsync();
        await UpgradeAsync();
    }

    /// <summary>
    /// Eski veri tabanlarını günceller. 2026-10-26: hazır Uyku kalemi Sayı (saat) iken Süre tipine geçti;
    /// kayıtlar zaten saat cinsinden olduğu için değişmez.
    /// </summary>
    private Task UpgradeAsync() =>
        Connection.ExecuteAsync(
            "UPDATE TrackItem SET MeasureType = ?, Unit = NULL WHERE IsBuiltIn = 1 AND Name = ? AND MeasureType = ?",
            (int)MeasureType.Duration, "Uyku", (int)MeasureType.Number);

    private async Task SeedAsync()
    {
        var now = _time.GetLocalNow().DateTime;
        var items = new[]
        {
            BuiltIn("Ruh hali", MeasureType.Emoji, Frequency.Event, null, 0),
            BuiltIn("Enerji", MeasureType.Score, Frequency.Event, null, 1),
            BuiltIn("Uyku", MeasureType.Duration, Frequency.OncePerDay, null, 2),
            BuiltIn(BuiltInNames.Note, MeasureType.Text, Frequency.Event, null, 3),
        };

        await Connection.InsertAllAsync(items);

        TrackItem BuiltIn(string name, MeasureType type, Frequency frequency, string? unit, int order) => new()
        {
            Name = name,
            Area = Area.Daily,
            MeasureType = type,
            Frequency = frequency,
            Unit = unit,
            IsBuiltIn = true,
            SortOrder = order,
            CreatedAt = now,
        };
    }

    public Task CloseAsync() => Connection.CloseAsync();
}

public static class BuiltInNames
{
    /// <summary>Serbest notların bağlandığı hazır kalem.</summary>
    public const string Note = "Not";
}
