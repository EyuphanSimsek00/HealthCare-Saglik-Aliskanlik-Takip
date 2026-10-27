using System.Globalization;

namespace HealthCare.ViewModels;

/// <summary>
/// Sayfalar arası gün parametresi (<c>?date=2026-10-26</c>) ve gün başlıkları.
/// Parametre yoksa gün bugündür.
/// </summary>
public static class DayRoute
{
	private const string Format = "yyyy-MM-dd";
	private static readonly CultureInfo Turkish = new("tr-TR");

	public static string Query(DateTime day) => $"date={day.ToString(Format, CultureInfo.InvariantCulture)}";

	public static DateTime Parse(IDictionary<string, object> query) =>
		query.TryGetValue("date", out var value)
		&& DateTime.TryParseExact(value?.ToString(), Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
			? day.Date
			: DateTime.Now.Date;

	public static bool IsToday(DateTime day) => day.Date == DateTime.Now.Date;

	/// <summary>"26 Ekim Pazartesi".</summary>
	public static string Title(DateTime day) => day.ToString("d MMMM dddd", Turkish);
}
