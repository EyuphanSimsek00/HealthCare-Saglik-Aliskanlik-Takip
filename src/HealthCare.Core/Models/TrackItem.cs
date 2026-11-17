using SQLite;

namespace HealthCare.Core.Models;

/// <summary>Takip kalemi tanımı. Silinmez, pasife çekilir (IsActive = false).</summary>
public class TrackItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Name { get; set; } = "";

    public Area Area { get; set; }

    public MeasureType MeasureType { get; set; }

    public Frequency Frequency { get; set; }

    /// <summary>Sayı ve tansiyon için birim (ör. "saat", "mmHg").</summary>
    public string? Unit { get; set; }

    /// <summary>Yalnızca ilaç kalemlerinde doz.</summary>
    public string? Dose { get; set; }

    /// <summary>Yalnızca liste kalemlerinde: birden fazla seçenek seçilebilir mi.</summary>
    public bool MultiSelect { get; set; }

    /// <summary>
    /// Kalemin simgesi (emoji). Eski veri tabanlarında boş olabilir; ekranda <see cref="ItemIcons.Display"/> kullanılır.
    /// </summary>
    public string? Icon { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Uygulamayla hazır gelen kalem (ruh hali, enerji, uyku, not).</summary>
    public bool IsBuiltIn { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }
}
