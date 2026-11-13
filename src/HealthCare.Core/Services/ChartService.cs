using HealthCare.Core.Data;
using HealthCare.Core.Models;

namespace HealthCare.Core.Services;

/// <summary>
/// Kalem geçmişindeki grafiğin verisini hazırlar. Değerler olduğu gibi verilir;
/// uygulama değerler hakkında yorum yapmadığı için burada ortalama, toplam ya da eşik yok.
/// </summary>
public class ChartService(HealthCareDatabase db, TimeProvider? time = null)
{
    /// <summary>Grafik açılınca seçili gelen aralık (gün). Seçenekler 7 ve 30.</summary>
    public const int DefaultDays = 30;

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public static ChartKind KindFor(MeasureType type) => type switch
    {
        MeasureType.Number or MeasureType.Score or MeasureType.Emoji
            or MeasureType.Duration or MeasureType.BloodPressure => ChartKind.Line,
        MeasureType.YesNo or MeasureType.Medicine => ChartKind.DayStrip,
        MeasureType.List => ChartKind.OptionCounts,
        _ => ChartKind.None,
    };

    /// <summary>
    /// Kalemin bugün dahil son <paramref name="days"/> gündeki grafik verisi. Pasif kalemlerde de çalışır,
    /// çünkü kalem geçmişi pasif kalemlerin eski kayıtlarını da gösteriyor.
    /// </summary>
    public async Task<ChartData> GetChartAsync(int itemId, int days = DefaultDays)
    {
        if (days < 1)
            throw new ArgumentOutOfRangeException(nameof(days), "Aralık en az bir gün olmalıdır.");

        var item = await db.Connection.GetAsync<TrackItem>(itemId);
        var kind = KindFor(item.MeasureType);
        var to = _time.GetLocalNow().DateTime.Date;
        var from = to.AddDays(-(days - 1));

        if (kind == ChartKind.None)
            return new ChartData(kind, from, to, [], []);

        var entries = (await db.Connection.Table<Entry>()
                .Where(e => e.TrackItemId == itemId && e.Date >= from && e.Date <= to)
                .ToListAsync())
            .OrderBy(e => e.Timestamp)
            .ToList();

        if (kind == ChartKind.OptionCounts)
            return new ChartData(kind, from, to, [], await CountOptionsAsync(itemId, entries));

        // Bozuk ya da yarım bir kayıt (değeri boş) grafiği düşürmesin; o kayıt atlanır.
        var points = entries
            .Where(e => e.NumberValue is not null)
            .Where(e => item.MeasureType != MeasureType.BloodPressure || e.Number2Value is not null)
            .Select(e => new ChartPoint(e.Timestamp, e.NumberValue!.Value,
                item.MeasureType == MeasureType.BloodPressure ? e.Number2Value : null))
            .ToList();
        return new ChartData(kind, from, to, points, []);
    }

    /// <summary>
    /// Aktif seçeneklerin hepsi (seçilmemiş olsa da 0 ile) ve aralıkta seçilmiş pasif seçenekler,
    /// seçenek sırasıyla. Pasif seçenek eski kayıtlarda geçtiği için gizlenmez.
    /// </summary>
    private async Task<List<OptionCount>> CountOptionsAsync(int itemId, List<Entry> entries)
    {
        var counts = new Dictionary<int, int>();
        foreach (var id in entries.SelectMany(e => EntryService.ParseListValue(e.TextValue)))
            counts[id] = counts.GetValueOrDefault(id) + 1;

        var options = await db.Connection.Table<ListOption>().Where(o => o.TrackItemId == itemId).ToListAsync();
        return options
            .Where(o => o.IsActive || counts.ContainsKey(o.Id))
            .OrderBy(o => o.SortOrder)
            .Select(o => new OptionCount(o.Id, o.Text, o.IsActive, counts.GetValueOrDefault(o.Id)))
            .ToList();
    }
}
