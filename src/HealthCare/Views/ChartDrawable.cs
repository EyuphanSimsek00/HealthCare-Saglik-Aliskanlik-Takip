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
    private const float StripRadius = 6;    // şeritte nokta (30 günde sütun ~24 nokta geniş)
    private const float OptionRowHeight = 32; // liste grafiğinde bir seçenek satırı
    private static readonly Color TextColor = Color.FromArgb("#1F2618");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (data.IsEmpty || data.Kind == ChartKind.None)
            return;

        if (data.Kind == ChartKind.OptionCounts)
        {
            DrawOptionCounts(canvas, dirtyRect);
            return;
        }

        var plot = new RectF(LeftAxis, Top, dirtyRect.Width - LeftAxis - Right, dirtyRect.Height - Top - BottomAxis);
        if (plot.Width <= 0 || plot.Height <= 0)
            return;

        // Yatay eksen: ilk günün 00:00'ı ile son günün ertesi 00:00'ı; aynı gündeki kayıtlar saatlerine göre dizilir.
        var start = data.From.Date;
        var totalHours = (data.To.Date.AddDays(1) - start).TotalHours;

        float X(DateTime t) => plot.Left + (float)((t - start).TotalHours / totalHours) * plot.Width;

        if (data.Kind == ChartKind.DayStrip)
        {
            DrawDayAxis(canvas, plot, X);
            DrawDayStrip(canvas, plot, X);
            return;
        }

        var scale = ChartAxis.ForValues(type, data.Points);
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

    /// <summary>
    /// Var/Yok ve İlaç: her gün bir sütun, o günün kayıtları saat sırasıyla yukarıdan aşağı dizilir.
    /// Var/Alındı dolu, Yok/Alınmadı içi boş nokta. Kaydı olmayan gün boş kalır ("kayıt yok"; "almadın" değil).
    /// </summary>
    private void DrawDayStrip(ICanvas canvas, RectF plot, Func<DateTime, float> x)
    {
        var days = data.Points.GroupBy(p => p.Timestamp.Date).ToList();
        var mostInADay = days.Max(d => d.Count());
        // Çok kayıtlı günde noktalar sığsın diye aralık daralır; tek kayıtta nokta şeridin ortasında durur.
        var gap = Math.Min(StripRadius * 3, (plot.Height - 2 * VerticalInset) / mostInADay);
        // Nokta gün sütunundan taşmasın; 30 günde sütun dar olduğu için komşu günler üst üste binmesin.
        var columnWidth = plot.Width / ((data.To.Date - data.From.Date).Days + 1);
        var radius = Math.Min(StripRadius, Math.Min(gap / 2.5f, columnWidth / 2 - 1.5f));
        var firstY = plot.Center.Y - gap * (mostInADay - 1) / 2;

        // Şeridin yeri belli olsun diye ince bir taban çizgisi.
        canvas.StrokeColor = GridColor;
        canvas.StrokeSize = 1;
        canvas.DrawLine(plot.Left, plot.Center.Y, plot.Right, plot.Center.Y);

        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = radius < 4 ? 1.5f : 2;
        foreach (var day in days)
        {
            var cx = x(day.Key.AddHours(12));
            var i = 0;
            foreach (var p in day)
            {
                var center = new PointF(cx, firstY + gap * i++);
                canvas.FillColor = p.Value == 1 ? LineColor : Background;
                canvas.FillCircle(center, radius);
                canvas.DrawCircle(center, radius);
            }
        }
    }

    /// <summary>Grafiğin yüksekliği: liste çubuklarında seçenek sayısına göre büyür.</summary>
    public static double HeightFor(ChartData data) => data.Kind switch
    {
        ChartKind.OptionCounts => Math.Max(1, data.Options.Count) * OptionRowHeight,
        ChartKind.DayStrip => 110,
        _ => 200,
    };

    /// <summary>
    /// Liste: her seçenek bir satır; solda adı, sağda seçilme sayısı kadar uzun bir çubuk ve sayı.
    /// En çok seçilen çubuk en uzundur; çubuklar aynı renktedir, hiçbir seçenek öne çıkarılmaz.
    /// </summary>
    private void DrawOptionCounts(ICanvas canvas, RectF rect)
    {
        var labelWidth = rect.Width * 0.38f;
        const float countWidth = 32;
        var barLeft = labelWidth + 8;
        var barMaxWidth = rect.Width - barLeft - countWidth;
        var most = Math.Max(1, data.Options.Max(o => o.Count));

        canvas.FontSize = 13;
        for (var i = 0; i < data.Options.Count; i++)
        {
            var option = data.Options[i];
            var top = i * OptionRowHeight;
            var label = option.IsActive ? option.Text : $"{option.Text} (pasif)";

            canvas.FontColor = LabelColor;
            canvas.DrawString(label, 0, top, labelWidth, OptionRowHeight,
                HorizontalAlignment.Left, VerticalAlignment.Center, TextFlow.ClipBounds);

            // Seçilmemiş seçenekte çubuk yok, yalnızca 0 yazar.
            var barWidth = barMaxWidth * option.Count / most;
            if (barWidth > 0)
            {
                canvas.FillColor = LineColor;
                canvas.FillRoundedRectangle(barLeft, top + 8, barWidth, OptionRowHeight - 16, 3);
            }

            canvas.FontColor = TextColor;
            canvas.DrawString(option.Count.ToString(Turkish), barLeft + barWidth + 6, top, countWidth, OptionRowHeight,
                HorizontalAlignment.Left, VerticalAlignment.Center);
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
