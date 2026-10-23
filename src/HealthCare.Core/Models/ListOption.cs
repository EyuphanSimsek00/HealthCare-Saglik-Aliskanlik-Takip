using SQLite;

namespace HealthCare.Core.Models;

/// <summary>
/// Liste kaleminin bir seçeneği. Kayıtlarda yazısıyla değil Id'siyle saklanır;
/// böylece adı değişse ya da pasife çekilse de eski kayıtlar bozulmaz.
/// </summary>
public class ListOption
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TrackItemId { get; set; }

    [NotNull]
    public string Text { get; set; } = "";

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
