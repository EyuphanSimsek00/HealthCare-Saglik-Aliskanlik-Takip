using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.Core.Data;

/// <summary>
/// Kalem ekle sayfasında sunulan hazır kalem (Sağlık: <see cref="HealthTemplates"/>, Günlük: <see cref="DailyTemplates"/>). Seçilince form bu bilgilerle dolar;
/// kullanıcı eklemeden önce adı, birimi ve sıklığı değiştirebilir.
/// </summary>
/// <param name="NameFromUser">İlaçta kalemin adı ilacın adıdır; şablon adı yalnızca etikettir, ad kutusu boş gelir.</param>
public record ItemTemplate(string Name, MeasureType MeasureType, string? Unit, Frequency Frequency, bool NameFromUser = false);

public static class HealthTemplates
{
    /// <summary>
    /// Kullanıcının seçtiği hazır sağlık kalemleri: ilk 7'si 2026-11-13'te (araştırma: context/arastirma-saglik-kalemleri.md),
    /// Alkol 2026-11-16'da. Otomatik eklenmezler; 7 kalem sınırı yüzünden hepsi birden gelseydi alan ilk açılışta dolardı.
    /// </summary>
    public static IReadOnlyList<ItemTemplate> All { get; } =
    [
        new("Tansiyon", MeasureType.BloodPressure, TrackItemService.BloodPressureUnit, Frequency.Event),
        new("Kan şekeri", MeasureType.Number, "mg/dL", Frequency.Event),
        new("Kilo", MeasureType.Number, "kg", Frequency.OncePerDay),
        new("İlaç", MeasureType.Medicine, null, Frequency.OncePerDay, NameFromUser: true),
        new("Nabız", MeasureType.Number, "atım/dk", Frequency.Event),
        new("Baş ağrısı", MeasureType.Score, null, Frequency.Event),
        // Gün içinde kaç paket içildiği; günde bir kayıt, gün içinde düzeltilebilir.
        new("Sigara", MeasureType.Number, "paket", Frequency.OncePerDay),
        // 2026-11-16'da kullanıcı ekledi; Sigara gibi gün içindeki toplam.
        new("Alkol", MeasureType.Number, "kadeh", Frequency.OncePerDay),
    ];

    /// <summary>
    /// Sağlık'ta "Kendi kalemini oluştur" ile seçilebilen tipler. Form sade kalsın diye kısıtlı;
    /// tansiyon yalnızca hazır kalem olarak eklenir. Bu yalnızca arayüz kısıtıdır: veri katmanı
    /// (TrackItemService.AllowedTypes) eski sağlık kalemleri bozulmasın diye bütün tipleri kabul etmeye devam eder.
    /// </summary>
    public static IReadOnlyList<MeasureType> CustomTypes { get; } =
        [MeasureType.Number, MeasureType.YesNo, MeasureType.Score, MeasureType.List, MeasureType.Medicine];
}
