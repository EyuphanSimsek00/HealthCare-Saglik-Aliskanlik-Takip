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

    private long _version;

    /// <summary>
    /// Veri her değiştiğinde artan sayaç. Ana ekran başka sayfadan dönünce buna bakar: değişmediyse kartları yeniden
    /// kurmaz, kaydedilmemiş seçimler olduğu gibi kalır. Yalnızca uygulama açıkken anlamlıdır, kalıcı değildir.
    /// Sayaç sqlite-net'in TableChanged olayından artar: nesneyle yapılan ekleme, güncelleme ve silme (Insert, Update,
    /// Delete ve toplu hâlleri) sayılır; elle yazılmış SQL (Execute) ve sorguyla toplu silme sayılmaz. Servislerde böyle
    /// bir yazma eklenirse sayaç ayrıca artırılmalı (<see cref="MarkChanged"/>).
    /// </summary>
    public long Version => Interlocked.Read(ref _version);

    /// <summary>TableChanged'ın görmediği bir yazmadan sonra çağrılır.</summary>
    public void MarkChanged() => Interlocked.Increment(ref _version);

    private Task? _init;

    /// <summary>Birden çok kez çağrılabilir; hazırlık yalnızca bir kez yapılır, sonraki çağrılar onu bekler.</summary>
    public Task InitAsync() => _init ??= InitCoreAsync();

    private async Task InitCoreAsync()
    {
        await Connection.CreateTablesAsync<TrackItem, ListOption, Entry>();
        // Bağlantı burada zaten açık; kurucuda açmak uygulama açılışında ana iş parçacığını bekletirdi.
        Connection.GetConnection().TableChanged += (_, _) => MarkChanged();

        if (await Connection.Table<TrackItem>().CountAsync() == 0)
            await SeedAsync();
        await UpgradeAsync();
    }

    /// <summary>
    /// Eski veri tabanlarını günceller.
    /// 2026-10-26: hazır Uyku kalemi Sayı (saat) iken Süre tipine geçti; kayıtlar zaten saat cinsinden olduğu için değişmez.
    /// 2026-11-17: kalem simgesi geldi. O güne kadarki simgesiz kalemlere bir kez hazır addan (ya da ilaçsa 💊) simge
    /// yazılır; böylece kullanıcı adı sonradan değiştirse de simge kalır. Eşleşmeyen kalem boş kalır, ekranda baş harfi
    /// görünür. "Bir kez"i veri tabanının sürüm numarası (PRAGMA user_version) tutar; yoksa sonradan eklenen simgesiz bir
    /// kalem, adı bir gün hazır bir adla eşleşince sessizce simge alırdı.
    /// </summary>
    private async Task UpgradeAsync()
    {
        await Connection.ExecuteAsync(
            "UPDATE TrackItem SET MeasureType = ?, Unit = NULL WHERE IsBuiltIn = 1 AND Name = ? AND MeasureType = ?",
            (int)MeasureType.Duration, "Uyku", (int)MeasureType.Number);

        if (await Connection.ExecuteScalarAsync<int>("PRAGMA user_version") >= IconsVersion)
            return;
        var withoutIcon = await Connection.Table<TrackItem>().Where(i => i.Icon == null).ToListAsync();
        await Connection.RunInTransactionAsync(conn =>
        {
            foreach (var item in withoutIcon)
            {
                if (ItemIcons.Suggest(item.Name, item.MeasureType) is { } icon)
                    conn.Execute("UPDATE TrackItem SET Icon = ? WHERE Id = ?", icon, item.Id);
            }
            conn.Execute($"PRAGMA user_version = {IconsVersion}");
        });
    }

    /// <summary>Veri tabanı sürümü 1: kalem simgeleri atandı.</summary>
    private const int IconsVersion = 1;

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
            Icon = ItemIcons.ForName(name),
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
