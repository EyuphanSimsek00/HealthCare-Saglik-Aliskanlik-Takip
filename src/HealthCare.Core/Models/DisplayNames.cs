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

    /// <summary>Kart başlığının altındaki satır: yalnızca ilaçta doz (ilacın adı başlık, doz hangi ilaç olduğunu netleştirir).</summary>
    public static string CardSubtitle(TrackItem item) =>
        item.MeasureType == MeasureType.Medicine ? item.Dose ?? "" : "";

    /// <summary>
    /// Ayarlar satırının alt yazısı: ölçüm tipi ve sıklık, ilaçta doz da. Ana ekran kartında bu iç terimler yok; Ayarlar
    /// kalemleri yönetme ekranı olduğu için (özellikle pasif kalemi yeniden aktif ederken) neyin ne olduğu burada görünür.
    /// </summary>
    public static string SettingsSubtitle(TrackItem item)
    {
        var text = $"{Of(item.MeasureType)} · {Of(item.Frequency)}";
        var dose = CardSubtitle(item);
        return dose.Length > 0 ? $"{text} · {dose}" : text;
    }

    public static string Of(DayPeriod period) => period switch
    {
        DayPeriod.Morning => "Sabah",
        DayPeriod.Noon => "Öğle",
        DayPeriod.Evening => "Akşam",
        _ => throw new ArgumentOutOfRangeException(nameof(period)),
    };
}
