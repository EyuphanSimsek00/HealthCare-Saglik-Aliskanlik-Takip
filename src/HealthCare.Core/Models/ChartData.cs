namespace HealthCare.Core.Models;

/// <summary>Bir kalemin grafiğinin biçimi; ölçüm tipinden çıkar.</summary>
public enum ChartKind
{
    None,         // Not/Yazı: grafiği yok
    Line,         // Sayı, Puan, Emoji, Süre; Tansiyonda iki çizgi
    DayStrip,     // Var/Yok ve İlaç: gün gün dolu/boş nokta
    OptionCounts, // Liste: her seçeneğin kaç kez seçildiği
}

/// <summary>
/// Grafikte tek kayıt. Her kayıt ayrı noktadır; ortalama ya da toplam alınmaz.
/// <see cref="Value2"/> yalnızca tansiyonda (küçük) dolu.
/// </summary>
public record ChartPoint(DateTime Timestamp, double Value, double? Value2 = null);

/// <summary>Liste kaleminde bir seçeneğin aralıktaki seçilme sayısı.</summary>
public record OptionCount(int OptionId, string Text, bool IsActive, int Count);

/// <summary>
/// Bir kalemin seçilen aralıktaki grafik verisi. Aralık <see cref="From"/> ile <see cref="To"/>
/// günleri dahil olmak üzere takvim günleridir.
/// </summary>
public record ChartData(
    ChartKind Kind,
    DateTime From,
    DateTime To,
    IReadOnlyList<ChartPoint> Points,
    IReadOnlyList<OptionCount> Options)
{
    /// <summary>Aralıkta çizilecek kayıt yoksa ekranda "Bu aralıkta kayıt yok" yazar.</summary>
    public bool IsEmpty => Kind == ChartKind.OptionCounts ? Options.All(o => o.Count == 0) : Points.Count == 0;
}
