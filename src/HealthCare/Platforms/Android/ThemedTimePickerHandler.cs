using Android.App;
using Android.Content;
using Microsoft.Maui.Handlers;

namespace HealthCare.Platforms.Android;

/// <summary>
/// Saat seçici penceresinin "Cancel/OK" yazıları temanın colorPrimary rengini alıyor; o renk durum çubuğu için
/// açık tutulduğundan yazılar okunmuyordu. Yalnızca bu pencerenin buton yazıları koyu yeşile boyanır.
/// </summary>
public class ThemedTimePickerHandler : TimePickerHandler
{
	private static readonly global::Android.Graphics.Color ButtonText = global::Android.Graphics.Color.ParseColor("#556B2F");

	protected override TimePickerDialog CreateTimePickerDialog(int hour, int minute)
	{
		var dialog = base.CreateTimePickerDialog(hour, minute);
		dialog.ShowEvent += (_, _) =>
		{
			dialog.GetButton((int)DialogButtonType.Positive)?.SetTextColor(ButtonText);
			dialog.GetButton((int)DialogButtonType.Negative)?.SetTextColor(ButtonText);
		};
		return dialog;
	}
}
