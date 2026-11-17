using System.Windows.Input;
using HealthCare.Core.Models;

namespace HealthCare.Views;

/// <summary>
/// Günlük/Sağlık seçici. Seçili alanı ve dokununca çalışacak komutu dışarıdan alır (komut parametresi seçilen alan);
/// alanı kendisi değiştirmez, böylece her sayfa alan değişince kendi işini (yükleme, hatırlama) yapar.
/// </summary>
public partial class AreaSelector : ContentView
{
	public static readonly BindableProperty SelectedAreaProperty = BindableProperty.Create(
		nameof(SelectedArea), typeof(Area), typeof(AreaSelector), Area.Daily,
		propertyChanged: (bindable, _, _) => ((AreaSelector)bindable).OnSelectedAreaChanged());

	public static readonly BindableProperty CommandProperty = BindableProperty.Create(
		nameof(Command), typeof(ICommand), typeof(AreaSelector));

	public AreaSelector()
	{
		InitializeComponent();
	}

	public Area SelectedArea
	{
		get => (Area)GetValue(SelectedAreaProperty);
		set => SetValue(SelectedAreaProperty, value);
	}

	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public bool IsDaily => SelectedArea == Area.Daily;

	public bool IsHealth => SelectedArea == Area.Health;

	private void OnSelectedAreaChanged()
	{
		OnPropertyChanged(nameof(IsDaily));
		OnPropertyChanged(nameof(IsHealth));
	}

	private void OnDailyTapped(object? sender, TappedEventArgs e) => Select(Area.Daily);

	private void OnHealthTapped(object? sender, TappedEventArgs e) => Select(Area.Health);

	private void Select(Area area)
	{
		if (Command?.CanExecute(area) == true)
			Command.Execute(area);
	}
}
