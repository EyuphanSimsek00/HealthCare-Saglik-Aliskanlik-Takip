namespace HealthCare.Core.Services;

/// <summary>Bir veri kuralı çiğnendiğinde fırlatılır. Mesaj kullanıcıya gösterilebilecek Türkçe metindir.</summary>
public class RuleViolationException(string message) : Exception(message);
