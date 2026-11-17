namespace HealthCare.Views;

/// <summary>
/// Sayfa içinde duran kaydırmalı tekerlek (iOS seçicisine benzer). Üç satır görünür; ortadaki satır seçilidir.
/// Ortadaki yumuşak yeşil bant yalnızca "seçili satır"ı gösterir, değer hakkında bir anlam taşımaz.
/// </summary>
public class WheelPicker : ContentView
{
	private const double RowHeight = 44;
	private const int VisibleRows = 3;
	private const int PadRows = VisibleRows / 2; // ilk ve son değer ortaya gelebilsin diye boş satırlar

	public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
		nameof(Items), typeof(IList<string>), typeof(WheelPicker), null,
		propertyChanged: (b, _, _) => ((WheelPicker)b).OnItemsChanged());

	public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
		nameof(SelectedIndex), typeof(int), typeof(WheelPicker), 0, BindingMode.TwoWay,
		propertyChanged: (b, _, _) => ((WheelPicker)b).OnSelectedIndexChanged());

	private readonly CollectionView _list;
	private bool _fromScroll;
	private bool _positioning;
	private bool _userDragging;
	private int _target;
	private int _positionAttempt;

	public WheelPicker()
	{
		_list = new CollectionView
		{
			ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical)
			{
				SnapPointsType = SnapPointsType.MandatorySingle,
				SnapPointsAlignment = SnapPointsAlignment.Center,
			},
			VerticalScrollBarVisibility = ScrollBarVisibility.Never,
			BackgroundColor = Colors.Transparent,
			ItemTemplate = new DataTemplate(() =>
			{
				var label = new Label
				{
					HeightRequest = RowHeight,
					FontSize = 22,
					FontFamily = "MontserratSemibold",
					HorizontalTextAlignment = TextAlignment.Center,
					VerticalTextAlignment = TextAlignment.Center,
					TextColor = (Color)Application.Current!.Resources["TextPrimary"],
				};
				label.SetBinding(Label.TextProperty, ".");
				return label;
			}),
		};
		_list.Scrolled += OnScrolled;
#if ANDROID
		// Değer yalnızca kullanıcı parmağıyla sürüklediğinde değişir; yerleşimden ya da programla konumlamadan gelen
		// kaydırma olayları seçimi etkilemez. Sürükleme sonrası savrulma (settling) bitene kadar seçim izlenir.
		//
		// Dinleyici her dokunuşun başında yeniden bağlanıyor: MAUI listeyi sonradan yeniden ayarlarken eklediğimiz kaydırma
		// dinleyicisini silebiliyor. Kaydı düzelt sayfasında böyle oluyordu; tekerlek dönüyor ama sürükleme fark edilmediği
		// için değer değişmiyor, Onayla hiç çıkmıyordu (2026-11-16, telefonda kayıtla doğrulandı). Dokunma dinleyicisine
		// dokunulmuyor, sürükleme ancak parmak bir miktar kaydıktan sonra başladığı için bağlama zamanında yapılmış oluyor.
		var dragListener = new DragListener(dragging =>
		{
			if (dragging)
				_userDragging = true;
			else
				Dispatcher.Dispatch(() => _userDragging = false);
		});
		_list.HandlerChanged += (_, _) =>
		{
			if (_list.Handler?.PlatformView is AndroidX.RecyclerView.Widget.RecyclerView recycler)
			{
				recycler.AddOnScrollListener(dragListener);
				recycler.AddOnItemTouchListener(new TouchDownListener(() =>
				{
					recycler.RemoveOnScrollListener(dragListener);
					recycler.AddOnScrollListener(dragListener);
				}));
			}
		};
#endif
		_list.Loaded += (_, _) => PositionAtSelected();
		// Gizli kurulup sonradan açılan tekerlekte (ör. "Değiştir") yerleşim sırasında gelen kaydırma olayları seçim sayılmasın:
		// görünür boyuta gelince yeniden konumlanır.
		_list.SizeChanged += (_, _) =>
		{
			if (_list.Height > 0)
				PositionAtSelected();
		};

		var band = new Border
		{
			HeightRequest = RowHeight,
			VerticalOptions = LayoutOptions.Center,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
		};
		// Zemin bulunduğu sayfanın alanından gelir (AreaTheme): Sağlık'ta mercan.
		band.SetDynamicResource(BackgroundColorProperty, "AreaSoft");

		Content = new Grid
		{
			HeightRequest = RowHeight * VisibleRows,
			Children = { band, _list },
		};
	}

	public IList<string>? Items
	{
		get => (IList<string>?)GetValue(ItemsProperty);
		set => SetValue(ItemsProperty, value);
	}

	public int SelectedIndex
	{
		get => (int)GetValue(SelectedIndexProperty);
		set => SetValue(SelectedIndexProperty, value);
	}

	private void OnItemsChanged()
	{
		var padded = new List<string>();
		padded.AddRange(Enumerable.Repeat("", PadRows));
		padded.AddRange(Items ?? []);
		padded.AddRange(Enumerable.Repeat("", PadRows));
		_list.ItemsSource = padded;
		PositionAtSelected();
	}

	private void OnSelectedIndexChanged()
	{
		if (!_fromScroll)
			PositionAtSelected();
	}

	/// <summary>
	/// Seçili değeri ortaya getirir; bu sırada gelen kaydırma olayları seçimi değiştirmez.
	/// Liste yeni değiştiyse Android onu henüz yerleştirmemiş olabilir; bu yüzden kaydırma bir sonraki tura
	/// ertelenir ve o andaki SelectedIndex kullanılır (art arda gelen istekler tek kaydırmaya iner).
	/// </summary>
	private void PositionAtSelected()
	{
		if (Items is not { Count: > 0 } || !_list.IsLoaded)
			return;
		_positioning = true;
		var attempt = ++_positionAttempt;
		Dispatcher.Dispatch(() =>
		{
			if (attempt != _positionAttempt || Items is not { Count: > 0 } items)
				return;
			_target = Math.Clamp(SelectedIndex, 0, items.Count - 1);
			_list.ScrollTo(_target + PadRows, position: ScrollToPosition.Center, animate: false);
		});
		// Hedefe ulaşıldığını bildiren kaydırma olayı gelmezse (zaten oradaysa) bir süre sonra serbest bırakılır.
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () =>
		{
			if (attempt == _positionAttempt)
				_positioning = false;
		});
	}

	private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
	{
		if (Items is not { Count: > 0 } items)
			return;
#if ANDROID
		if (!_userDragging)
			return;
#endif
		if (_positioning)
		{
			// Programla konumlanırken (eski konumlara ait olanlar dahil) gelen olaylar seçimi değiştirmez.
			if (e.CenterItemIndex - PadRows == _target)
				_positioning = false;
			return;
		}
		var index = Math.Clamp(e.CenterItemIndex - PadRows, 0, items.Count - 1);
		if (index == SelectedIndex)
			return;
		_fromScroll = true;
		SelectedIndex = index;
		_fromScroll = false;
	}

#if ANDROID
	/// <summary>Kullanıcı sürüklemeye başlayınca true, kaydırma tamamen durunca false bildirir.</summary>
	private sealed class DragListener(Action<bool> onChanged) : AndroidX.RecyclerView.Widget.RecyclerView.OnScrollListener
	{
		public override void OnScrollStateChanged(AndroidX.RecyclerView.Widget.RecyclerView recyclerView, int newState)
		{
			if (newState == AndroidX.RecyclerView.Widget.RecyclerView.ScrollStateDragging)
				onChanged(true);
			else if (newState == AndroidX.RecyclerView.Widget.RecyclerView.ScrollStateIdle)
				onChanged(false);
		}
	}

	/// <summary>Parmak listeye ilk değdiğinde haber verir; dokunuşu tüketmez, kaydırma normal devam eder.</summary>
	private sealed class TouchDownListener(Action onDown) : AndroidX.RecyclerView.Widget.RecyclerView.SimpleOnItemTouchListener
	{
		public override bool OnInterceptTouchEvent(AndroidX.RecyclerView.Widget.RecyclerView recyclerView, Android.Views.MotionEvent e)
		{
			if (e.ActionMasked == Android.Views.MotionEventActions.Down)
				onDown();
			return false;
		}
	}
#endif
}
