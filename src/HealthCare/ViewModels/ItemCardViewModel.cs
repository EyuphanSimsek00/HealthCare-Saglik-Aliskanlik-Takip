using CommunityToolkit.Mvvm.ComponentModel;
using HealthCare.Core.Models;

namespace HealthCare.ViewModels;

/// <summary>Ana ekrandaki bir kalem kartı.</summary>
public partial class ItemCardViewModel(TrackItem item) : ObservableObject
{
	public TrackItem Item { get; } = item;

	public string Name => Item.Name;

	public string Details
	{
		get
		{
			var details = $"{DisplayNames.Of(Item.MeasureType)} · {DisplayNames.Of(Item.Frequency)}";
			if (!string.IsNullOrEmpty(Item.Unit))
				details += $" · {Item.Unit}";
			return details;
		}
	}
}
