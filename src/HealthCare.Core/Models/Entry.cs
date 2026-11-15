using SQLite;

namespace HealthCare.Core.Models;

/// <summary>
/// Bir kaleme girilen tek kayıt. Hangi değer alanının dolu olacağı kalemin
/// ölçüm tipine bağlıdır (bkz. <see cref="MeasureType"/>).
/// </summary>
public class Entry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TrackItemId { get; set; }

    /// <summary>Kaydın sayıldığı takvim günü (saat kısmı 00:00). Timestamp'ten çıkarılır.</summary>
    [Indexed]
    public DateTime Date { get; set; }

    /// <summary>Kaydın girildiği an.</summary>
    public DateTime Timestamp { get; set; }

    public double? NumberValue { get; set; }

    public double? Number2Value { get; set; }

    public string? TextValue { get; set; }

    /// <summary>Yalnızca periyotlu kalemlerde dolu.</summary>
    public DayPeriod? Period { get; set; }

    /// <summary>
    /// Ana ekrandan değeri değiştirildiyse o an; hiç değiştirilmediyse boş. Arayüz buna bakıp saatin yanına
    /// "güncellendi" yazar. Boş bırakılabilir olması bilerek: eski veri tabanına sütun eklenince eski kayıtlar
    /// boş gelir ve "güncellenmedi" sayılır, ayrıca bir taşıma adımı gerekmez.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    [Ignore]
    public bool IsUpdated => UpdatedAt is not null;
}
