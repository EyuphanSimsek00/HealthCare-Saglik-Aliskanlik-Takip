namespace HealthCare.Views;

public partial class ItemValueInput : ContentView
{
	public ItemValueInput()
	{
		InitializeComponent();
	}

	// Büyük değeri yazıp klavyede "İleri"ye basınca imleç Küçük kutusuna geçsin; telefonda kendiliğinden geçmiyordu.
	private void OnBpHighCompleted(object? sender, EventArgs e) => BpLowEntry.Focus();
}
