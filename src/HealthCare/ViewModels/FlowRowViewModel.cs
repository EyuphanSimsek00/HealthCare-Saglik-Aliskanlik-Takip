using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>Günün akışında tek satır: saat, kalem adı (periyotla) ve değer.</summary>
public record FlowRowViewModel(Entry Entry, string Time, string Title, string Value);
