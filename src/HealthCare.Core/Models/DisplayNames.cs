namespace HealthCare.Core.Models;

/// <summary>Enum değerlerinin arayüzde gösterilen Türkçe adları.</summary>
public static class DisplayNames
{
    public static string Of(Area area) => area switch
    {
        Area.Daily => "Günlük",
        Area.Health => "Sağlık",
        _ => throw new ArgumentOutOfRangeException(nameof(area)),
    };

    public static string Of(MeasureType type) => type switch
    {
        MeasureType.Score => "Puan",
        MeasureType.Emoji => "Emoji",
        MeasureType.YesNo => "Var/Yok",
        MeasureType.Number => "Sayı",
        MeasureType.List => "Liste",
        MeasureType.Text => "Yazı",
        MeasureType.BloodPressure => "Tansiyon",
        MeasureType.Medicine => "İlaç",
        MeasureType.Duration => "Süre",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    public static string Of(Frequency frequency) => frequency switch
    {
        Frequency.OncePerDay => "Günde bir",
        Frequency.Periodic => "Periyotlu (sabah/öğle/akşam)",
        Frequency.Event => "Olay",
        _ => throw new ArgumentOutOfRangeException(nameof(frequency)),
    };

    /// <summary>
    /// Kart başındaki kısa sıklık ipucu (2026-11-17, kullanıcı kararı: yalnızca "Günde bir" kalsın). Olay kalemlerde boş:
    /// "Olay", "Sayı", "Puan" gibi iç terimler kartta görünmez; birim zaten giriş kutusunun yanında yazıyor.
    /// Periyotlu kalemde sabah/öğle/akşam çipleri kendini anlattığı için o da boş.
    /// </summary>
    public static string Hint(Frequency frequency) => frequency == Frequency.OncePerDay ? "Günde bir" : "";

    public static string Of(DayPeriod period) => period switch
    {
        DayPeriod.Morning => "Sabah",
        DayPeriod.Noon => "Öğle",
        DayPeriod.Evening => "Akşam",
        _ => throw new ArgumentOutOfRangeException(nameof(period)),
    };
}
