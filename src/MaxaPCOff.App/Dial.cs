using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MaxaPCOff.App;

/// <summary>The big red button with the countdown. Redrawn only when something changes, so it costs nothing while hidden.</summary>
public sealed class Dial : FrameworkElement
{
    private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Typeface Normal = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private string _big = "", _small = ""; private double _part; private Color _ring; private bool _dim;

    public void Set(string big, string small, double part, Color ring, bool dim)
    {
        if ((big, small, part, ring, dim) == (_big, _small, _part, _ring, _dim)) return;
        (_big, _small, _part, _ring, _dim) = (big, small, part, ring, dim); InvalidateVisual();
    }

    protected override void OnRender(DrawingContext d)
    {
        var r = Math.Min(ActualWidth, ActualHeight) / 2; if (r < 40) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        var glow = new RadialGradientBrush(Color.FromArgb(_dim ? (byte)20 : (byte)95, _ring.R, _ring.G, _ring.B), Colors.Transparent) { RadiusX = .5, RadiusY = .5 };
        glow.GradientStops.Insert(1, new GradientStop(glow.GradientStops[0].Color, .72));
        d.DrawEllipse(glow, null, c, r, r);
        var rr = r * .86; var w = r * .055;
        d.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromRgb(0x2C, 0x2F, 0x3A)), w), c, rr, rr);
        if (_part > .002)
        {
            var pen = new Pen(new SolidColorBrush(_ring), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (_part >= .999) d.DrawEllipse(null, pen, c, rr, rr);
            else
            {
                var a = _part * 2 * Math.PI; var g = new StreamGeometry();
                using (var x = g.Open()) { x.BeginFigure(new Point(c.X, c.Y - rr), false, false); x.ArcTo(new Point(c.X + rr * Math.Sin(a), c.Y - rr * Math.Cos(a)), new Size(rr, rr), 0, _part > .5, SweepDirection.Clockwise, true, false); }
                d.DrawGeometry(null, pen, g);
            }
        }
        var rim = new LinearGradientBrush(Color.FromRgb(0x8A, 0x0F, 0x18), Color.FromRgb(0x4A, 0, 8), 90);
        var face = _dim ? new LinearGradientBrush(Color.FromRgb(0x5A, 0x5E, 0x6B), Color.FromRgb(0x38, 0x3B, 0x46), 90) : new LinearGradientBrush(Color.FromRgb(0xF0, 0x40, 0x3C), Color.FromRgb(0xB8, 0x0C, 0x1A), 90);
        d.DrawEllipse(_dim ? Brushes.Black : rim, null, c, r * .77, r * .77); d.DrawEllipse(face, null, c, r * .71, r * .71);
        // The same sign as in the icon: a power symbol with "M" inside.
        double k = r / 330, x0 = c.X, y0 = c.Y - r * .41;
        Pen White(double w0) => new(Brushes.White, w0 * k) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var sign = new StreamGeometry(); double q = 28 * Math.PI / 180, z = 64 * k;
        using (var x = sign.Open())
        {
            x.BeginFigure(new Point(x0 + z * Math.Sin(q), y0 - z * Math.Cos(q)), false, false); x.ArcTo(new Point(x0 - z * Math.Sin(q), y0 - z * Math.Cos(q)), new Size(z, z), 0, true, SweepDirection.Clockwise, true, true);
            x.BeginFigure(new Point(x0, y0 - 76 * k), false, false); x.LineTo(new Point(x0, y0 - 40 * k), true, true);
            x.BeginFigure(new Point(x0 - 26 * k, y0 + 26 * k), false, false); x.PolyLineTo([new(x0 - 26 * k, y0 - 16 * k), new(x0, y0 + 8 * k), new(x0 + 26 * k, y0 - 16 * k), new(x0 + 26 * k, y0 + 26 * k)], true, true);
        }
        d.DrawGeometry(null, White(13), sign);
        Text(d, _big, Bold, r * .31, c.X, c.Y + r * .06, r * 1.28); Text(d, _small, Normal, r * .082, c.X, c.Y + r * .33, r * 1.08);
    }

    private void Text(DrawingContext d, string s, Typeface f, double size, double x, double y, double max)
    {
        FormattedText Make(double z) => new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, f, z, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip) { TextAlignment = TextAlignment.Center };
        var t = Make(size); if (t.Width > max) t = Make(size * max / t.Width);
        d.DrawText(t, new Point(x, y - t.Height / 2));
    }
}
