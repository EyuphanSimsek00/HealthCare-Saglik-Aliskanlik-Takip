using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HealthCare.Core.Data;
using HealthCare.Core.Models;
using HealthCare.Core.Services;

namespace HealthCare.ViewModels;

public partial class AddItemViewModel : ObservableObject
{
	private readonly HealthCareDatabase _database;
	private readonly TrackItemService _items;

	public AddItemViewModel(HealthCareDatabase database, TrackItemService items)
	{
		_database = database;
		_items = items;
		SelectedArea = Areas[0];
		SelectedFrequency = Frequencies[0];
	}

	public IReadOnlyList<Choice<Area>> Areas { get; } =
		Enum.GetValues<Area>().Select(a => new Choice<Area>(a, DisplayNames.Of(a))).ToList();

	public IReadOnlyList<Choice<Frequency>> Frequencies { get; } =
		Enum.GetValues<Frequency>().Select(f => new Choice<Frequency>(f, DisplayNames.Of(f))).ToList();

	/// <summary>Seçili alana göre süzülür (tansiyon ve ilaç yalnızca sağlıkta).</summary>
	public ObservableCollection<Choice<MeasureType>> MeasureTypes { get; } = [];

	[ObservableProperty]
	public partial string Name { get; set; } = "";

	[ObservableProperty]
	public partial Choice<Area>? SelectedArea { get; set; }

	[ObservableProperty]
	public partial Choice<MeasureType>? SelectedMeasureType { get; set; }

	[ObservableProperty]
	public partial Choice<Frequency>? SelectedFrequency { get; set; }

	partial void OnSelectedAreaChanged(Choice<Area>? value)
	{
		if (value is null)
			return;

		var previous = SelectedMeasureType?.Value;
		MeasureTypes.Clear();
		foreach (var type in TrackItemService.AllowedTypes(value.Value))
			MeasureTypes.Add(new Choice<MeasureType>(type, DisplayNames.Of(type)));

		SelectedMeasureType = MeasureTypes.FirstOrDefault(c => c.Value == previous) ?? MeasureTypes[0];
	}

	[RelayCommand]
	private async Task SaveAsync()
	{
		if (SelectedArea is null || SelectedMeasureType is null || SelectedFrequency is null)
			return;

		var item = new TrackItem
		{
			Name = Name,
			Area = SelectedArea.Value,
			MeasureType = SelectedMeasureType.Value,
			Frequency = SelectedFrequency.Value,
		};

		try
		{
			await _database.InitAsync();
			await _items.AddItemAsync(item);
		}
		catch (RuleViolationException ex)
		{
			await Shell.Current.DisplayAlertAsync("Kalem eklenemedi", ex.Message, "Tamam");
			return;
		}

		await Shell.Current.GoToAsync("..");
	}
}

/// <summary>Seçim kutusunda gösterilen değer; kutu metin olarak <see cref="Label"/>'ı gösterir.</summary>
public record Choice<T>(T Value, string Label)
{
	public override string ToString() => Label;
}
