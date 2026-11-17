using Microsoft.Maui.Layouts;

namespace HealthCare.Views;

/// <summary>
/// Çocukları tek satırda, genişliği eşit bölerek dizer (puan 1-5, emojiler, Var/Yok, sabah/öğle/akşam).
/// HorizontalStackLayout'ta çipler kendi genişliğinde kalıp kartın sağında boşluk bırakıyordu; burada satırı doldururlar.
/// Çipler arası boşluk çiplerin sağ Margin'iyle verilir; son çipin boşluğu kartın kenarına taşmasın diye satır sağda
/// aynı kadar negatif Margin alır (bkz. ItemValueInput).
/// </summary>
public class UniformRow : Layout
{
	protected override ILayoutManager CreateLayoutManager() => new UniformRowManager(this);

	private sealed class UniformRowManager(UniformRow layout) : ILayoutManager
	{
		public Size Measure(double widthConstraint, double heightConstraint)
		{
			var padding = layout.Padding;
			var children = Visible();
			if (children.Count == 0)
				return new Size(0, padding.VerticalThickness);

			// Genişlik sınırsızsa (ör. Auto sütun) eşit bölmenin anlamı yok; en geniş çip kadar yer istenir.
			var slot = double.IsFinite(widthConstraint)
				? (widthConstraint - padding.HorizontalThickness) / children.Count
				: double.PositiveInfinity;
			double height = 0, widest = 0;
			foreach (var child in children)
			{
				var size = child.Measure(slot, double.PositiveInfinity);
				height = Math.Max(height, size.Height);
				widest = Math.Max(widest, size.Width);
			}
			var width = double.IsFinite(widthConstraint) ? widthConstraint : widest * children.Count + padding.HorizontalThickness;
			return new Size(width, height + padding.VerticalThickness);
		}

		public Size ArrangeChildren(Rect bounds)
		{
			var padding = layout.Padding;
			var children = Visible();
			if (children.Count == 0)
				return bounds.Size;

			var slot = (bounds.Width - padding.HorizontalThickness) / children.Count;
			var height = children.Max(c => c.DesiredSize.Height);
			for (var i = 0; i < children.Count; i++)
				children[i].Arrange(new Rect(bounds.X + padding.Left + i * slot, bounds.Y + padding.Top, slot, height));
			return bounds.Size;
		}

		private List<IView> Visible() => layout.Where(c => c.Visibility != Visibility.Collapsed).ToList();
	}
}
