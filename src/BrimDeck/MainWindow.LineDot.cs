// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using BrimDeck.Core;

namespace BrimDeck;

// One marker follows the indicator. A sensor in use takes priority over
// unread notices, even when notification dots are switched off.
public partial class MainWindow
{
    private const double LineDotGap = 4;
    private Ellipse? _lineDot;

    // Match both edges of the line on the device pixel grid.
    private (double Top, double Size) LineDotBox(double top, double thickness, double dpi)
    {
        int first = (int)Math.Round(top * dpi, MidpointRounding.AwayFromZero), last = (int)Math.Round((top + thickness) * dpi, MidpointRounding.AwayFromZero);
        return (first / dpi, Math.Max(1, last - first) / dpi);
    }

    // How far the dot reaches past the indicator's end while it shows; 0 while it does not.
    private double LineDotReach => _lineDot is { Visibility: Visibility.Visible } dot && Collapsed.Style == CompactStyle.Line
        ? System.Windows.Controls.Canvas.GetLeft(dot) - Island.ActualWidth + dot.Width : 0;

    private bool _linePlaced;
    private long _lineSettledAt, _dotReadyAt;
    private const int FillDelay = 300, FillDuration = 380, DotAfterFill = 75;
    private readonly ScaleTransform _lineFill = new();
    private void StageLineFill(bool indicator, int duration)
    {
        bool animate = indicator && duration > 0 && Animates && Settings.SolarExtras.Motion && !_preview;
        if (indicator && _linePlaced && !_edgeCleared && Animates && Settings.SolarExtras.Motion && !_preview) return;
        MusicIndicator.RenderTransform = _lineFill;
        MusicIndicator.RenderTransformOrigin = new Point(0, 0);
        SetImmediate(_lineFill, ScaleTransform.ScaleXProperty, 1d);
        SetImmediate(_lineFill, ScaleTransform.ScaleYProperty, 1d);
        var axis = _frame.Across ? ScaleTransform.ScaleYProperty : ScaleTransform.ScaleXProperty;
        if (!indicator || animate) SetImmediate(_lineFill, axis, 0d);
        _dotReadyAt = 0;
        if (!animate) return;
        bool timeline = Settings.MusicIndicatorProgress && (LocalActive
            ? Library.Song?.Seconds > 0
            : _mediaTrack is { HasTimeline: true, State: not MediaState.Stopped });
        _dotReadyAt = Environment.TickCount64 + duration + FillDelay + (timeline ? FillDuration + DotAfterFill : 0);
        _lineFill.BeginAnimation(axis, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(FillDuration)) {
            BeginTime = TimeSpan.FromMilliseconds(duration + FillDelay),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        });
    }
    private readonly TranslateTransform _lineDrift = new();
    private readonly ScaleTransform _lineGrow = new();

    // The marker is a sibling of the island, so the lifecycle transforms cannot hide it.
    private void ResetLifecycleMarker()
    {
        _linePlaced = false;
        _lineSettledAt = _dotReadyAt = 0;
        UpdateLineDot();
    }

    private bool LineDotWanted => _linePlaced && !_expanded && !_bootWaiting && !_bootDot && !_booting &&
        !_poweringOff && !_retiring && !_app.Exiting && Collapsed.Style == CompactStyle.Line &&
        (_solarPrivacy != 0 || Settings.NoticeLineDot && Settings.NoticesOn &&
         _app.Notices is { } center && UnreadCount(center.Hub) > 0);

    private void PlaceLineDot(bool indicator, double width, double height, double top, int duration)
    {
        if (indicator && !_linePlaced)
            _lineSettledAt = Environment.TickCount64 + Math.Max(0, duration);
        _linePlaced = indicator;
        if (_lineDot is null)
        {
            if (!indicator) return;
            var move = new TransformGroup();
            move.Children.Add(_lineGrow);
            move.Children.Add(_lineDrift);
            _lineDot = new Ellipse { IsHitTestVisible = false, Opacity = 0, Visibility = Visibility.Collapsed,
                RenderTransform = move, RenderTransformOrigin = new Point(.5,.5) };
            // On a canvas of no size: HoverZone's grid is as large as what it holds, and a dot laid out in it was cut off where it
            // passed the grid's edge.
            var holder = new System.Windows.Controls.Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
            holder.Children.Add(_lineDot);
            HoverZone.Children.Add(holder);
        }
        if (indicator)
        {
            double dpi = _pixelsPerDip > 0 ? _pixelsPerDip : VisualTreeHelper.GetDpi(this).DpiScaleX, s = CompactMusicLayout.SafeScale(_scale);
            var (y, size) = LineDotBox(top, height, dpi);
            _lineDot.Width = _lineDot.Height = size;
            _lineDot.StrokeThickness = 0;
            System.Windows.Controls.Canvas.SetLeft(_lineDot, DevicePixels.Up(width + LineDotGap * s, dpi));
            System.Windows.Controls.Canvas.SetTop(_lineDot, y);
        }
        UpdateLineDot();
    }

    private void PaintLineDot()
    {
        if (_lineDot is null) return;
        _lineDot.Fill = _solarPrivacy switch
        {
            2 => SolarInk("#35DC7C"),
            1 => SolarInk("#FF494F"),
            _ => new SolidColorBrush(Look.ColorOf("indicator")) { Opacity = CollapsedSurfaceOpacity }
        };
        _lineDot.Stroke = null;
    }

    // Keep the marker at the line tip until the last tint frame. Moving the
    // transform leaves its final hover bounds stable throughout the reveal.
    private void UpdateLineDot()
    {
        if (_lineDot is not { } dot) return;
        if (!LineDotWanted)
        {
            if (dot.Visibility == Visibility.Collapsed) return;
            dot.Visibility = Visibility.Collapsed;
            SetImmediate(dot, OpacityProperty, 0d);
            SetImmediate(_lineDrift, TranslateTransform.XProperty, 0d);
            SetImmediate(_lineGrow, ScaleTransform.ScaleXProperty, 1d);
            SetImmediate(_lineGrow, ScaleTransform.ScaleYProperty, 1d);
            return;
        }
        PaintLineDot();
        if (dot.Visibility == Visibility.Visible) return;
        dot.Visibility = Visibility.Visible;
        if (!Animates || !Settings.SolarExtras.Motion || _preview)
        {
            dot.Opacity = 1;
            return;
        }
        // An interrupted reveal must also wait at zero on the next visit.
        SetImmediate(dot, OpacityProperty, 0d);
        var delay = TimeSpan.FromMilliseconds(Math.Max(0, Math.Max(_lineSettledAt + FillDelay, _dotReadyAt) - Environment.TickCount64));
        DoubleAnimation Reveal(double from, double to, int ms) => new(from, to, TimeSpan.FromMilliseconds(ms))
        {
            BeginTime = delay,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        double start = -(LineDotGap * CompactMusicLayout.SafeScale(_scale) + dot.Width / 2);
        _lineDrift.BeginAnimation(TranslateTransform.XProperty, Reveal(start, 0, 315));
        _lineGrow.BeginAnimation(ScaleTransform.ScaleXProperty, Reveal(.45, 1, 260));
        _lineGrow.BeginAnimation(ScaleTransform.ScaleYProperty, Reveal(.45, 1, 260));
        dot.BeginAnimation(OpacityProperty, Reveal(0, 1, 215));
    }
}
