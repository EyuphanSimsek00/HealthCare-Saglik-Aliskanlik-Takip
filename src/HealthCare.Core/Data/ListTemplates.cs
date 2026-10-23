namespace HealthCare.Core.Data;

/// <summary>Liste kalemi eklerken sunulan hazır şablon. Kullanıcı seçenekleri değiştirebilir.</summary>
public record ListTemplate(string Name, IReadOnlyList<string> Options, bool MultiSelect);

public static class ListTemplates
{
    public static IReadOnlyList<ListTemplate> All { get; } =
    [
        new("Hava durumu", ["Güneşli", "Bulutlu", "Yağmurlu", "Karlı"], MultiSelect: false),
        new("Semptom", ["Baş ağrısı", "Bulantı", "Halsizlik", "Baş dönmesi"], MultiSelect: true),
    ];
}
