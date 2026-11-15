using HealthCare.Core.Models;

namespace HealthCare.Core.Data;

/// <summary>
/// Günlük alanında Kalem ekle sayfasında sunulan hazır kalemler (2026-11-16, kullanıcı seçti). Sağlık'takilerle aynı
/// düzen: seçilince form dolar, eklemeden önce değiştirilebilir. Kilo, tansiyon gibi ölçümler bilerek burada değil;
/// iki alan ayrı kalsın, Günlük'te alışkanlık kalemleri olsun diye. Otomatik eklenmezler: Günlük'te 4 kalem baştan
/// geldiği için 7 kalem sınırında yalnızca 3 boş yer var.
/// </summary>
public static class DailyTemplates
{
    public static IReadOnlyList<ItemTemplate> All { get; } =
    [
        // Gün içinde içilen toplam su; içtikçe "Değiştir" ile artırılır. Bardak boyu kişiden kişiye değiştiği için
        // kullanıcı litreyi seçti (ör. 1,5 litre).
        new("Su", MeasureType.Number, "litre", Frequency.OncePerDay),
        new("Egzersiz", MeasureType.Duration, null, Frequency.OncePerDay),
        new("Kitap okuma", MeasureType.Duration, null, Frequency.OncePerDay),
        // Gün içinde birkaç kez değişebileceği için her giriş ayrı kayıt.
        new("Stres", MeasureType.Score, null, Frequency.Event),
    ];
}
