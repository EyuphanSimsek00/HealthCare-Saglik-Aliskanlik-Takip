using System.Globalization;
using HealthCare.Core.Models;

namespace HealthCare.Views;

/// <summary>
/// Kalem geçmişindeki grafiği çizer (MAUI GraphicsView). Her şey tek nötr renkle çizilir:
/// normal aralık çizgisi, iyi/kötü rengi ya da etiket yok; uygulama değer hakkında yorum yapmaz.
/// Veri değişince yeni bir örnek oluşturulup GraphicsView'a verilir, o da yeniden çizer.
/// </summary>
public class ChartDrawable(ChartData data, MeasureType type) : IDrawable
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    // Uygulamanın kendi renkleri (Colors.xaml): koyu zeytin çizgi, soluk yeşil-gri ızgara.
    private static readonly Color LineColor = Color.FromArgb("#556B2F");
    private static readonly Color GridColor = Color.FromArgb("#DCE3D0");
    private static readonly Color LabelColor = Color.FromArgb("#6B7262");
    private static readonly Color Background = Colors.White;

    private const float LeftAxis = 44;   // dikey eksen yazıları
    private const float BottomAxis = 22; // gün yazıları
    private const float Top = 8;
    private const float Right = 8;
    private const float PointRadius = 3.5f;
    private const float VerticalInset = 12; // eksenin uç çizgileriyle kart kenarı arası

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (data.Kind != ChartKind.Line || data.IsEmpty)
            return;

        var plot = new RectF(LeftAxis, Top, dirtyRect.Width - LeftAxis - Right, dirtyRect.Height - Top - BottomAxis);
        if (plot.Width <= 0 || plot.Height <= 0)
            return;

        var scale = ChartAxis.ForValues(type, data.Points);
        // Yatay eksen: ilk günün 00:00'ı ile son günün ertesi 00:00'ı; aynı gündeki kayıtlar saatlerine göre dizilir.
        var start = data.From.Date;
        var totalHours = (data.To.Date.AddDays(1) - start).TotalHours;

        float X(DateTime t) => plot.Left + (float)((t - start).TotalHours / totalHours) * plot.Width;
        // Eksenin en üst ve en alt çizgisi grafiğin kenarından biraz içeride; 1-5 gibi sabit eksende de nokta kenara yapışmaz.
        var valueTop = plot.Top + VerticalInset;
        var valueHeight = plot.Height - 2 * VerticalInset;
        float Y(double v) => valueTop + valueHeight - (float)((v - scale.Min) / (scale.Max - scale.Min)) * valueHeight;

        DrawValueAxis(canvas, plot, scale, Y);
        DrawDayAxis(canvas, plot, X);

        var points = data.Points;
        DrawSeries(canvas, points, p => new PointF(X(p.Timestamp), Y(p.Value)), dashed: false);
        // Tansiyonda küçük değer kesikli çizgi ve içi boş noktayla ayrılır; renk aynı kalır.
        if (type == MeasureType.BloodPressure)
            DrawSeries(canvas, points.Where(p => p.Value2 is not null).ToList(),
                p => new PointF(X(p.Timestamp), Y(p.Value2!.Value)), dashed: true);
    }

    private void DrawValueAxis(ICanvas canvas, RectF plot, ChartScale scale, Func<double, float> y)
    {
        canvas.StrokeColor = GridColor;
        canvas.StrokeSize = 1;
        canvas.FontColor = LabelColor;
        canvas.FontSize = type == MeasureType.Emoji ? 14 : 11;
        foreach (var tick in scale.Ticks)
        {
            var ty = y(tick);
            canvas.DrawLine(plot.Left, ty, plot.Right, ty);
            canvas.DrawString(ValueLabel(tick), 0, ty - 10, LeftAxis - 6, 20,
                HorizontalAlignment.Right, VerticalAlignment.Center);
        }
    }

    private void DrawDayAxis(ICanvas canvas, RectF plot, Func<DateTime, float> x)
    {
        canvas.FontColor = LabelColor;
        canvas.FontSize = 11;
        canvas.StrokeColor = GridColor;
        canvas.StrokeSize = 1;
        foreach (var day in ChartAxis.DayLabels(data.From, data.To))
        {
            // Etiket günün ortasında; gün sütununun başına ince bir çizgi.
            var left = x(day);
            var center = x(day.AddHours(12));
            canvas.DrawLine(left, plot.Top, left, plot.Bottom);
            canvas.DrawString(day.ToString("dd.MM", Turkish), center - 24, plot.Bottom + 4, 48, BottomAxis - 4,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }

    private static void DrawSeries(ICanvas canvas, IReadOnlyList<ChartPoint> series, Func<ChartPoint, PointF> position, bool dashed)
    {
        var points = series.Select(position).ToList();
        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = 2;
        canvas.StrokeDashPattern = dashed ? [4, 3] : null;
        for (var i = 1; i < points.Count; i++)
        {
            // Arada kayıtsız gün varsa çizgi kopar; noktalar yine görünür.
            if (ChartAxis.ShouldConnect(series[i - 1], series[i]))
                canvas.DrawLine(points[i - 1], points[i]);
        }
        canvas.StrokeDashPattern = null;

        canvas.FillColor = dashed ? Background : LineColor;
        foreach (var p in points)
        {
            canvas.FillCircle(p, PointRadius);
            if (dashed)
                canvas.DrawCircle(p, PointRadius);
        }
    }

    private string ValueLabel(double value) => type switch
    {
        MeasureType.Emoji => EmojiSet.ForValue((int)value),
        MeasureType.Duration => $"{value.ToString("0.#", Turkish)} sa",
        _ => value.ToString("0.##", Turkish),
    };
}
