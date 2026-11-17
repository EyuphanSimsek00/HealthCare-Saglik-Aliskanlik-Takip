namespace HealthCare.Views;

public partial class ItemValueInput : ContentView
{
	public ItemValueInput()
	{
		InitializeComponent();
	}

	// Büyük değeri yazıp klavyede "İleri"ye basınca imleç Küçük kutusuna geçsin; telefonda kendiliğinden geçmiyordu.
	private void OnBpHighCompleted(object? sender, EventArgs e) => BpLowEntry.Focus();

	// Çipe dokununca kısa animasyon; seçim işini çipin komutu yapar.
	private void OnChipTapped(object? sender, TappedEventArgs e)
	{
		if (sender is VisualElement chip)
			_ = Pop.RunAsync(chip);
	}
}
