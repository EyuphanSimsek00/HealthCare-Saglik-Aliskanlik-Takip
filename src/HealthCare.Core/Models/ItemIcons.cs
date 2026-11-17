using System.Globalization;

namespace HealthCare.Core.Models;

/// <summary>
/// Kalem simgeleri (2026-11-17, arayüz yenileme adım C). Simge kalemin kimliğidir; değer hakkında bir şey söylemez.
/// Hazır kalemlerin simgesi sabittir, kendi oluşturulan kalemde kullanıcı listeden seçer.
/// </summary>
public static class ItemIcons
{
    private static CultureInfo Turkish => EntryText.Turkish;

    // Hazır kalemlerin (baştan gelenler ve Kalem ekle'deki hazır kalemler) simgeleri. Ad büyük/küçük harf duyarsız eşlenir.
    private static readonly Dictionary<string, string> ByName = new(StringComparer.Create(Turkish, ignoreCase: true))
    {
        ["Ruh hali"] = "🙂",
        ["Enerji"] = "⚡",
        ["Uyku"] = "🌙",
        [Data.BuiltInNames.Note] = "📝",
        ["Su"] = "💧",
        ["Egzersiz"] = "🏃",
        ["Kitap okuma"] = "📖",
        ["Stres"] = "🌀",
        ["Tansiyon"] = "❤️",
        ["Kan şekeri"] = "🩸",
        ["Kilo"] = "⚖️",
        ["İlaç"] = "💊",
        ["Nabız"] = "💓",
        ["Baş ağrısı"] = "🤕",
        ["Sigara"] = "🚬",
        ["Alkol"] = "🍷",
    };

    /// <summary>İlaç kalemlerinin adı ilacın adıdır (ör. "Kas gevşetici"); adından simge bulunamayacağı için hepsi aynı simgeyi alır.</summary>
    public const string Medicine = "💊";

    /// <summary>Kalem ekle ve Kalemi düzenle'de seçilebilen simgeler: hazır kalemlerinkiler ve sık takip edilen birkaç şey.</summary>
    public static IReadOnlyList<string> Choices { get; } =
    [
        "🙂", "⚡", "🌙", "📝", "💧", "🏃", "📖", "🌀",
        "❤️", "🩸", "⚖️", "💊", "💓", "🤕", "🚬", "🍷",
        "🍎", "☕", "🧘", "🚶", "🌡️", "🤧", "🦷", "🎯",
    ];

    // Türkçe karşılaştırmada "KITAP" (İngilizce klavyedeki noktasız büyük I) "kitap" ile eşleşmez; ikinci deneme bunun için.
    private static readonly Dictionary<string, string> ByNameInvariant = new(ByName, StringComparer.InvariantCultureIgnoreCase);

    /// <summary>Hazır kalem adının simgesi; hazır değilse boş.</summary>
    public static string? ForName(string name)
    {
        name = name.Trim();
        return ByName.GetValueOrDefault(name) ?? ByNameInvariant.GetValueOrDefault(name);
    }

    /// <summary>
    /// Önerilen simge: hazır ad ya da ilaç; ikisi de değilse boş. Yalnızca iki yerde kullanılır: Kalem ekle'de hazır kalem
    /// seçilince seçiciyi doldurmak ve eski kalemlere bir kez simge yazmak. Ekran öneriye bakmaz (bkz. <see cref="Display"/>).
    /// </summary>
    public static string? Suggest(string name, MeasureType type) =>
        ForName(name) ?? (type == MeasureType.Medicine ? Medicine : null);

    /// <summary>
    /// Ekranda gösterilecek simge: kayıtlı simge, yoksa adın baş harfi. Simgeye yalnızca kayıt karar verir; ad bir hazır
    /// adla eşleşse de simgesiz kalem simge almaz. Böylece seçicide görünen, kaydedilen ve ekranda görünen hep aynıdır.
    /// </summary>
    public static string Display(TrackItem item) =>
        !string.IsNullOrWhiteSpace(item.Icon) ? item.Icon : Initial(item.Name);

    private static string Initial(string name)
    {
        name = name.Trim();
        // İlk "harf" bir emoji gibi birden çok karakterden oluşabilir; yarım karakter göstermemek için metin öğesi alınır.
        return name.Length == 0 ? "•" : StringInfo.GetNextTextElement(name).ToUpper(Turkish);
    }
}
