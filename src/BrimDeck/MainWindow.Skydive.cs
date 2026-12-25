using BrimDeck.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using BrimDeck.Native;

namespace BrimDeck;

public partial class MainWindow
{
    private readonly TranslateTransform _skydiveSlide = new();
    private readonly ScaleTransform _skydiveScale = new();
    private bool _yieldingToSkydive;
    private long _lastSkydiveOverlap;

    private void WatchSkydive()
    {
        if (_preview) return;
        SkydiveSlideHost.RenderTransform = new TransformGroup { Children = { _skydiveScale, _skydiveSlide } };
        // A short timer also catches an overlay that moves or resizes while open.
        var timer = new DispatcherTimer(DispatcherPriority.Input, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };
        timer.Tick += (_, _) => UpdateSkydiveOverlap();
        Closed += (_, _) => timer.Stop();
        timer.Start();
        UpdateSkydiveOverlap();
    }

    private void UpdateSkydiveOverlap()
    {
        if (_app.Exiting || _poweringOff || _retiring || !IsVisible || IsSuppressed) return;
        long now = Environment.TickCount64;
        if (!Island.IsVisible || Island.ActualWidth <= 0 || Island.ActualHeight <= 0) return;
        // Exclude the yield transform. Stage still supplies edge rotation and DPI.
        var rect = Island.TransformToAncestor(SkydiveSlideHost).TransformBounds(new Rect(Island.RenderSize));
        var bounds = new Rect(Stage.PointToScreen(rect.TopLeft), Stage.PointToScreen(rect.BottomRight));
        bool overlaps = SkydiveOverlay.Overlaps(bounds);
        if (overlaps) _lastSkydiveOverlap = now;
        bool yield = overlaps || (_yieldingToSkydive && now - _lastSkydiveOverlap < 360);
        if (yield == _yieldingToSkydive) return;

        _yieldingToSkydive = yield;
        bool capsule = !_expanded && Collapsed.Style == CompactStyle.Capsule;
        double x = _skydiveScale.ScaleX, y = _skydiveScale.ScaleY, offset = _skydiveSlide.Y;
        double opacity = Stage.Opacity;
        int generation = ++_yieldMotion;
        if (yield)
        {
            Stage.IsHitTestVisible = false;
            _hover.Stop();
            _leave.Stop();
        }
        else
        {
            // Resolve the live rule and measure the final surface before uncovering it.
            SetImmediate(Stage, OpacityProperty, 0d);
            ApplySettings();
            UpdateLayout();
            if (_compactFitPosted) FitCompactToContent();
            SetExpanded(_expanded, instant: true);
            UpdateLayout();
            rect = Island.TransformToAncestor(SkydiveSlideHost).TransformBounds(new Rect(Island.RenderSize));
            capsule = !_expanded && Collapsed.Style == CompactStyle.Capsule;
            Stage.IsHitTestVisible = true;
        }

        SetImmediate(_skydiveScale, ScaleTransform.ScaleXProperty, 1d);
        SetImmediate(_skydiveScale, ScaleTransform.ScaleYProperty, 1d);
        SetImmediate(_skydiveSlide, TranslateTransform.YProperty, 0d);
        SetImmediate(Stage, OpacityProperty, yield ? 0d : 1d);
        SkydiveSlideHost.ClipToBounds = yield;
        if (!Animates || Settings.AnimationDuration <= 0) return;

        // Start immediately. Spend the animation on the visible distance only.
        int duration = yield ? 340 : 420;
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        if (capsule)
        {
            _skydiveScale.CenterX = rect.Left + rect.Width / 2;
            _skydiveScale.CenterY = rect.Top + rect.Height / 2;
            void Fold(DependencyProperty property, double current, double size)
            {
                double dot = Math.Min(1, 12 / Math.Max(1, size));
                var track = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                track.KeyFrames.Add(new LinearDoubleKeyFrame(yield ? current : 0, TimeSpan.Zero));
                track.KeyFrames.Add(new EasingDoubleKeyFrame(yield ? Math.Min(current, dot) : dot,
                    TimeSpan.FromMilliseconds(duration * (yield ? .74 : .24)), ease));
                track.KeyFrames.Add(new EasingDoubleKeyFrame(yield ? 0 : 1, TimeSpan.FromMilliseconds(duration), ease));
                _skydiveScale.BeginAnimation(property, track);
            }
            Fold(ScaleTransform.ScaleXProperty, x, rect.Width);
            Fold(ScaleTransform.ScaleYProperty, y, rect.Height);
            var alpha = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            alpha.KeyFrames.Add(new LinearDoubleKeyFrame(yield ? opacity : 0, TimeSpan.Zero));
            if (yield) alpha.KeyFrames.Add(new LinearDoubleKeyFrame(opacity, TimeSpan.FromMilliseconds(duration * .68)));
            alpha.KeyFrames.Add(new EasingDoubleKeyFrame(yield ? 0 : 1,
                TimeSpan.FromMilliseconds(duration * (yield ? 1 : .28)), ease));
            Stage.BeginAnimation(OpacityProperty, alpha);
            return;
        }

        // A notch stays opaque and attached to its configured edge in both directions.
        double outside = -Math.Max(1, rect.Bottom + 1);
        SetImmediate(Stage, OpacityProperty, 1d);
        var slide = new DoubleAnimation(yield ? offset : outside, yield ? outside : 0,
            TimeSpan.FromMilliseconds(duration)) { EasingFunction = ease };
        slide.Completed += (_, _) =>
        {
            if (generation != _yieldMotion) return;
            if (yield) SetImmediate(Stage, OpacityProperty, 0d);
            SetImmediate(_skydiveSlide, TranslateTransform.YProperty, 0d);
        };
        _skydiveSlide.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private int _yieldMotion;
}
