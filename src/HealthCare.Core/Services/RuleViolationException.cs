namespace HealthCare.Core.Services;

/// <summary>Bir veri kuralı çiğnendiğinde fırlatılır. Mesaj kullanıcıya gösterilebilecek Türkçe metindir.</summary>
public class RuleViolationException(string message) : Exception(message);

/// <summary>
/// Ekrandaki kart artık güncel değil: kaydı başka yerde silinmiş ya da gün değişmiş. Ekran bunu yakalayınca
/// kullanıcıya söyleyip kartları yeniler; aksi hâlde her denemede aynı uyarı çıkar ya da uygulama çöker.
/// </summary>
public class StaleEntryException(string message) : RuleViolationException(message);
