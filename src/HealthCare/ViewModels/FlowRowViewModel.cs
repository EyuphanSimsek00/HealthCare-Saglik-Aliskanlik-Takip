using Entry = HealthCare.Core.Models.Entry;

namespace HealthCare.ViewModels;

/// <summary>
/// Günün akışında tek satır: saat, kalemin simgesi, kalem adı (periyotla) ve değer. Simge kaydın değil kalemindir;
/// eski kayıtlar da kalemin bugünkü simgesiyle görünür. Notlar sayfası simgeyi göstermez (hepsi aynı kalem).
/// </summary>
public record FlowRowViewModel(Entry Entry, string Time, string Title, string Value, string Icon = "");
