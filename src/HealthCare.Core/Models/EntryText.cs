using System.Globalization;
using HealthCare.Core.Services;

namespace HealthCare.Core.Models;

/// <summary>
/// Bir kaydın değerinin arayüzde gösterilen metni (günün akışı, gün detayı).
/// Yalnızca değeri yazar; değer hakkında yorum, renk ya da yüksek/düşük etiketi yoktur.
/// </summary>
public static class EntryText
{
    private static readonly CultureInfo Turkish = new("tr-TR");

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
