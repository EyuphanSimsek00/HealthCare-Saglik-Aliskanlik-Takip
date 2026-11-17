using System.Globalization;
using HealthCare.Core.Services;

namespace HealthCare.Core.Models;

/// <summary>
/// Bir kaydın değerinin arayüzde gösterilen metni (günün akışı, gün detayı).
/// Yalnızca değeri yazar; değer hakkında yorum, renk ya da yüksek/düşük etiketi yoktur.
/// </summary>
public static class EntryText
{
    /// <summary>Core içinde ortak Türkçe kültür (sayı biçimi, büyük harf, ad karşılaştırma).</summary>
    internal static readonly CultureInfo Turkish = new("tr-TR");

    /// <param name="options">Liste kaleminin seçenekleri (pasifler dahil); diğer tiplerde boş olabilir.</param>
    public static string Value(TrackItem item, Entry entry, IReadOnlyCollection<ListOption> options) => item.MeasureType switch
    {
        MeasureType.Emoji => entry.NumberValue is { } e ? EmojiSet.ForValue((int)e) : "",
        MeasureType.Score => entry.NumberValue is { } s ? $"{s:0}/5" : "",
        MeasureType.YesNo => entry.NumberValue == 1 ? "Var" : "Yok",
        MeasureType.Medicine => entry.NumberValue == 1 ? "Alındı" : "Alınmadı",
        MeasureType.Number => WithUnit(entry.NumberValue?.ToString(Turkish) ?? "", item.Unit),
        MeasureType.BloodPressure => WithUnit($"{entry.NumberValue?.ToString(Turkish)}/{entry.Number2Value?.ToString(Turkish)}", item.Unit),
        MeasureType.Duration => entry.NumberValue is { } hours ? Duration(hours) : "",
        MeasureType.Text => entry.TextValue ?? "",
        MeasureType.List => string.Join(", ", EntryService.ParseListValue(entry.TextValue)
            .Select(id => options.FirstOrDefault(o => o.Id == id)?.Text)
            .OfType<string>()),
        _ => "",
    };

    /// <summary>Kalemin adı; periyotlu kayıtta periyot da eklenir (ör. "Kahve · Öğle").</summary>
    public static string Title(TrackItem item, Entry entry) =>
        entry.Period is { } period ? $"{item.Name} · {DisplayNames.Of(period)}" : item.Name;

    /// <summary>Kaydın saati; ana ekrandan güncellenmişse yanında "güncellendi" yazar (ör. "22:35 · güncellendi").</summary>
    public static string Time(Entry entry) =>
        entry.IsUpdated ? $"{entry.Timestamp:HH:mm} · güncellendi" : $"{entry.Timestamp:HH:mm}";

    /// <summary>
    /// Ana ekran kartındaki "Bugün" satırı: bugünkü kayıtlar saat sırasıyla, ör. "Bugün: 3 (09:10) · 4 (14:20)".
    /// Kullanıcı girdiği değerleri Günün akışı'na gitmeden kartta görsün diye var. Satır uzamasın diye son
    /// <paramref name="max"/> kayıt yazılır, öncesi "…" ile belirtilir; tamamı Günün akışı'nda. Kayıt yoksa boş döner.
    /// </summary>
    public static string TodayLine(TrackItem item, IEnumerable<Entry> todayEntries, IReadOnlyCollection<ListOption> options, int max = 3)
    {
        var ordered = todayEntries.OrderBy(e => e.Timestamp).ToList();
        if (ordered.Count == 0)
            return "";

        var parts = ordered.TakeLast(max).Select(entry =>
        {
            var value = Shorten(Value(item, entry, options), 30);
            if (entry.Period is { } period)
                value = $"{DisplayNames.Of(period)} {value}";
            return $"{value} ({Time(entry)})";
        });
        var line = string.Join(" · ", parts);
        return ordered.Count > max ? $"Bugün: … {line}" : $"Bugün: {line}";
    }

    /// <summary>
    /// Ekranda görünen karakter sayısına göre kısaltır. Düz sayıyla kesince bir emoji ortadan bölünüp bozuk karakter
    /// görünebiliyordu; emoji tek karakter sayılır ve bölünmez.
    /// </summary>
    private static string Shorten(string text, int length)
    {
        var info = new StringInfo(text);
        return info.LengthInTextElements <= length ? text : info.SubstringByTextElements(0, length - 1).TrimEnd() + "…";
    }

    /// <summary>Saat cinsinden süre: "7 sa 30 dk", "8 sa", "45 dk", "0 dk".</summary>
    public static string Duration(double hours)
    {
        var total = (int)Math.Round(hours * 60);
        var (h, m) = (total / 60, total % 60);
        return (h, m) switch
        {
            (0, _) => $"{m} dk",
            (_, 0) => $"{h} sa",
            _ => $"{h} sa {m} dk",
        };
    }

    private static string WithUnit(string value, string? unit) =>
        string.IsNullOrEmpty(unit) ? value : $"{value} {unit}";
}
