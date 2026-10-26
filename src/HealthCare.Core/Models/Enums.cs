namespace HealthCare.Core.Models;

// Değerler veri tabanında sayı olarak saklanır; sıralarını değiştirmeyin, yalnızca sona ekleyin.

/// <summary>Kalemin ait olduğu alan. 7 kalem sınırı her alan için ayrı uygulanır.</summary>
public enum Area
{
    Daily = 0,  // Günlük
    Health = 1, // Sağlık
}

/// <summary>Ölçüm tipi: değerin nasıl girileceği ve Entry'nin hangi alanında saklanacağı.</summary>
public enum MeasureType
{
    Score = 0,         // Puan 1-5            -> NumberValue
    Emoji = 1,         // Emoji 1-5           -> NumberValue
    YesNo = 2,         // Var/Yok 1/0         -> NumberValue
    Number = 3,        // Sayı                -> NumberValue
    List = 4,          // Liste               -> TextValue ("3;5" gibi seçenek numaraları)
    Text = 5,          // Yazı (Not dahil)    -> TextValue
    BloodPressure = 6, // Tansiyon            -> NumberValue (büyük), Number2Value (küçük)
    Medicine = 7,      // İlaç alındı 1/0     -> NumberValue (ad ve doz kalemde)
    Duration = 8,      // Süre (saat cinsinden, ör. 7,5) -> NumberValue
}

/// <summary>Kaydın ne sıklıkla girildiği.</summary>
public enum Frequency
{
    OncePerDay = 0, // Günde bir
    Periodic = 1,   // Periyotlu (sabah/öğle/akşam)
    Event = 2,      // Olay
}

/// <summary>Periyotlu kalemlerde kaydın ait olduğu periyot.</summary>
public enum DayPeriod
{
    Morning = 0, // Sabah
    Noon = 1,    // Öğle
    Evening = 2, // Akşam
}
