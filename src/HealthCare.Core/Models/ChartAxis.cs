namespace HealthCare.Core.Models;

/// <summary>Dikey eksenin alt ve üst sınırı ile çizgi değerleri.</summary>
public record ChartScale(double Min, double Max, IReadOnlyList<double> Ticks);

/// <summary>
/// Grafiğin eksen hesapları. Arayüzden ayrı tutuldu ki testle denetlenebilsin.
/// Eksen yalnızca değerlerin sığacağı aralığı verir; "normal aralık" gibi bir eşik yoktur.
/// </summary>
public static class ChartAxis
{
    /// <summary>Kalemin tipine ve noktalara göre dikey eksen.</summary>
    public static ChartScale ForValues(MeasureType type, IEnumerable<ChartPoint> points)
    {
        // Puan ve emoji ölçeği sabit 1-5; böylece iki gün arası grafikler aynı ölçekte okunur.
        if (type is MeasureType.Score or MeasureType.Emoji)
            return new ChartScale(1, 5, [1, 2, 3, 4, 5]);

        var values = points.SelectMany(p => p.Value2 is { } v2 ? [p.Value, v2] : new[] { p.Value }).ToList();
        if (values.Count == 0)
            return Nice(0, 1);

        var min = values.Min();
        var max = values.Max();
        // Süre 0'dan başlar; uyku 7 ile 8 saat arasında gidip geliyorsa fark abartılı görünmesin.
        if (type == MeasureType.Duration)
            return Nice(0, max, padLow: false);
        return Nice(min, max);
    }

    /// <summary>
    /// İki ardışık kayıt çizgiyle birleştirilsin mi? Yalnızca aynı ya da komşu günlerdekiler birleşir.
    /// Arada kayıtsız gün varsa çizgi kopar; aksi hâlde o günlerde de değer varmış gibi okunurdu.
    /// </summary>
    public static bool ShouldConnect(ChartPoint previous, ChartPoint next) =>
        (next.Timestamp.Date - previous.Timestamp.Date).Days <= 1;

    /// <summary>
    /// Değerleri kapsayan, yuvarlak sayılarla biten eksen (ör. 70,3-74,8 için 69-76).
    /// En küçük ya da en büyük değer eksenin kenarına çok yakınsa bir adım pay eklenir ki nokta kenara yapışmasın.
    /// <paramref name="padLow"/> kapalıysa alt sınıra pay eklenmez (süre 0'ın altına inmesin diye).
    /// </summary>
    public static ChartScale Nice(double min, double max, bool padLow = true)
    {
        if (max < min)
            (min, max) = (max, min);
        if (max == min)
        {
            // Tek değer ya da hep aynı değer: nokta eksenin ortasında dursun.
            var pad = Math.Abs(min) >= 1 ? Math.Abs(min) * 0.1 : 1;
            min -= pad;
            max += pad;
        }

        var step = NiceStep((max - min) / 5);
        var low = Math.Floor(min / step) * step;
        var high = Math.Ceiling(max / step) * step;
        // Değerler pozitifken eksen 0'ın altına inmesin; 0 zaten anlamlı bir alt sınır.
        if (padLow && min - low < step * 0.25 && !(min >= 0 && low <= 0))
            low -= step;
        if (high - max < step * 0.25)
            high += step;
        var ticks = new List<double>();
        // Kayan nokta birikimi olmasın diye her çizgi baştan hesaplanır.
        for (var i = 0; low + i * step <= high + step / 1000; i++)
            ticks.Add(Math.Round(low + i * step, 10));
        return new ChartScale(low, high, ticks);
    }

    /// <summary>Kaba adımı 1, 2, 2,5, 5 × 10^n biçimine yuvarlar.</summary>
    private static double NiceStep(double rough)
    {
        var power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var fraction = rough / power;
        var nice = fraction switch
        {
            <= 1 => 1,
            <= 2 => 2,
            <= 2.5 => 2.5,
            <= 5 => 5,
            _ => 10,
        };
        return nice * power;
    }

    /// <summary>
    /// Yatay eksende etiket konacak günler. 7 günde her gün; daha uzun aralıkta bugünden geriye haftada bir.
    /// </summary>
    public static IReadOnlyList<DateTime> DayLabels(DateTime from, DateTime to)
    {
        var days = (to.Date - from.Date).Days + 1;
        var every = days <= 7 ? 1 : 7;
        var labels = new List<DateTime>();
        for (var d = to.Date; d >= from.Date; d = d.AddDays(-every))
            labels.Add(d);
        labels.Reverse();
        return labels;
    }
}
