namespace HealthCare.Core.Models;

/// <summary>Periyotlu kalemde saate göre önerilen periyot. Kullanıcı öneriyi değiştirebilir.</summary>
public static class DayPeriods
{
    /// <summary>05:00-11:59 sabah, 12:00-16:59 öğle, 17:00-04:59 akşam.</summary>
    public static DayPeriod ForTime(DateTime time) => time.Hour switch
    {
        >= 5 and < 12 => DayPeriod.Morning,
        >= 12 and < 17 => DayPeriod.Noon,
        _ => DayPeriod.Evening,
    };
}
