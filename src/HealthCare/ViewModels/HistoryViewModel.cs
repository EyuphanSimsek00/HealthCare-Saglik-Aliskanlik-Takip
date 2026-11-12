using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Services;
using HealthCare.Pages;

namespace HealthCare.ViewModels;

/// <summary>Geçmiş: kaydı olan geçmiş günler (bugün hariç), en yeni üstte. Güne dokununca gün detayı açılır.</summary>
public partial class HistoryViewModel(HealthCareDatabase database, EntryService entries) : ObservableObject
{
	public ObservableCollection<HistoryDayViewModel> Days { get; } = [];

	[ObservableProperty]
	public partial bool IsEmpty { get; set; } = true;

	public async Task LoadAsync()
	{
		await database.InitAsync();
		Days.Clear();
		// Bir günün kayıt sayısı iki alanın toplamıdır; gün detayı da iki alanı birlikte gösterir.
		foreach (var day in await entries.GetDaySummariesAsync(null, DateTime.Now))
			Days.Add(new HistoryDayViewModel(day.Date, DayRoute.Title(day.Date), $"{day.EntryCount} kayıt"));
		IsEmpty = Days.Count == 0;
	}

	[RelayCommand]
	private Task OpenDayAsync(HistoryDayViewModel day) =>
		Shell.Current.GoToAsync($"{nameof(DayFlowPage)}?{DayRoute.Query(day.Date)}");
}

/// <summary>Geçmiş listesinde bir gün.</summary>
public record HistoryDayViewModel(DateTime Date, string Title, string Detail);
