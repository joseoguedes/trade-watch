using Tradewatch.Mobile.Services;

namespace Tradewatch.Mobile.Controls;

// The desktop's TimelineBar: an exchange's trading day drawn across the viewer's own day
// (green = regular session, blue = pre-market/after-hours), with ticks every 6 hours and a
// line at "now". Drawn by hand so a long list of them stays cheap; redrawn once a minute.
public class TimelineView : GraphicsView, IDrawable
{
    private static readonly Color OpenColor = Colors.LimeGreen;
    private static readonly Color ExtendedColor = Color.FromRgba(0x64, 0x95, 0xED, 0xB0);
    private static readonly List<WeakReference<TimelineView>> Live = new();
    private static double _now = -1;

    public static readonly BindableProperty SegmentsProperty = BindableProperty.Create(
        nameof(Segments), typeof(IReadOnlyList<TimelineSegment>), typeof(TimelineView),
        propertyChanged: (b, _, _) => ((TimelineView)b).Invalidate());

    public IReadOnlyList<TimelineSegment>? Segments
    {
        get => (IReadOnlyList<TimelineSegment>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    public TimelineView()
    {
        Drawable = this;
        HeightRequest = 10;
        lock (Live) Live.Add(new WeakReference<TimelineView>(this));
    }

    // Where "now" is in the viewer's day (0..1); every bar on screen is redrawn.
    public static void SetNow(double fraction)
    {
        _now = fraction;
        RedrawAll();
    }

    public static void ThemeChanged() => RedrawAll();

    private static void RedrawAll()
    {
        lock (Live)
        {
            Live.RemoveAll(w => !w.TryGetTarget(out _));
            foreach (var w in Live)
                if (w.TryGetTarget(out var v) && v.Handler != null) v.Invalidate();
        }
    }

    public void Draw(ICanvas canvas, RectF r)
    {
        float barH = Math.Min(8, r.Height), y = r.Center.Y - barH / 2;
        canvas.FillColor = Theme.Get("TwTrack");
        canvas.FillRectangle(r.X, y, r.Width, barH);

        canvas.StrokeColor = Theme.Get("TwTick");
        canvas.StrokeSize = 1;
        for (int h = 6; h < 24; h += 6)
        {
            float x = r.X + r.Width * h / 24f;
            canvas.DrawLine(x, y, x, y + barH);
        }

        if (Segments != null)
            foreach (var s in Segments)
            {
                float x0 = r.X + (float)s.Start * r.Width, x1 = r.X + (float)s.End * r.Width;
                float inset = s.Extended ? barH * 0.25f : 0;   // extended hours drawn thinner
                canvas.FillColor = s.Extended ? ExtendedColor : OpenColor;
                canvas.FillRectangle(x0, y + inset, Math.Max(1, x1 - x0), barH - 2 * inset);
            }

        if (_now is >= 0 and <= 1)
        {
            float x = r.X + (float)_now * r.Width;
            canvas.StrokeColor = Theme.Get("TwNow");
            canvas.StrokeSize = 2;
            canvas.DrawLine(x, r.Top, x, r.Bottom);
        }
    }
}
