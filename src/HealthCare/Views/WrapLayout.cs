using Microsoft.Maui.Layouts;

namespace HealthCare.Views;

/// <summary>
/// Çipleri soldan sağa dizer, satır dolunca alt satıra geçer.
/// FlexLayout (Wrap) da bunu yapıyordu ama Android'de yüksekliğini fazla hesaplayıp kartın altında
/// satır sayısıyla büyüyen bir boşluk bırakıyordu. Burada yükseklik tam olarak satırların toplamıdır.
/// Çipler arası boşluk çiplerin kendi Margin'iyle verilir (ölçü ve yerleşim Margin'i hesaba katar).
/// </summary>
public class WrapLayout : Layout
{
	protected override ILayoutManager CreateLayoutManager() => new WrapLayoutManager(this);

	private sealed class WrapLayoutManager(WrapLayout layout) : ILayoutManager
	{
		public Size Measure(double widthConstraint, double heightConstraint)
		{
			var padding = layout.Padding;
			var available = widthConstraint - padding.HorizontalThickness;
			var (width, height) = Place(available, measure: true, origin: Point.Zero);
			// Satırlar bütün genişliği kullanır; genişlik sınırsızsa en geniş satır kadar yer istenir.
			var finalWidth = double.IsFinite(widthConstraint) ? widthConstraint : width + padding.HorizontalThickness;
			return new Size(finalWidth, height + padding.VerticalThickness);
		}

		public Size ArrangeChildren(Rect bounds)
		{
			var padding = layout.Padding;
			var origin = new Point(bounds.X + padding.Left, bounds.Y + padding.Top);
			Place(bounds.Width - padding.HorizontalThickness, measure: false, origin);
			return bounds.Size;
		}

		/// <summary>Ölçerken ve yerleştirirken aynı satır hesabı kullanılır ki ikisi birbirini tutsun.</summary>
		private (double Width, double Height) Place(double available, bool measure, Point origin)
		{
			double x = 0, y = 0, rowHeight = 0, widest = 0;
			foreach (var child in layout)
			{
				if (child.Visibility == Visibility.Collapsed)
					continue;

				var size = measure ? child.Measure(available, double.PositiveInfinity) : child.DesiredSize;
				// Satırın ilk çipi değilse ve sığmıyorsa alt satıra geç.
				if (x > 0 && x + size.Width > available)
				{
					y += rowHeight;
					x = 0;
					rowHeight = 0;
				}

				if (!measure)
					child.Arrange(new Rect(origin.X + x, origin.Y + y, size.Width, size.Height));

				x += size.Width;
				rowHeight = Math.Max(rowHeight, size.Height);
				widest = Math.Max(widest, x);
			}
			return (widest, y + rowHeight);
		}
	}
}
