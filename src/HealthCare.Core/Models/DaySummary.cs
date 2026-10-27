namespace HealthCare.Core.Models;

/// <summary>Geçmiş listesinde bir gün: tarih ve o günkü kayıt sayısı.</summary>
public record DaySummary(DateTime Date, int EntryCount);
