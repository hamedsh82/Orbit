// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras — a single transient layer inside the existing island.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using BrimDeck.Core;

namespace BrimDeck;

public partial class MainWindow
{
    private bool _solarReturn, _solarWaiting;
    // A native notice owns the surface until its exit completes. Track transient events
    // per display, not by label ("Copied" may be a genuine new clipboard event).
    internal sealed class FlashGate
    {
        private long _last, _consumed;
        internal void Interrupt() => _consumed = _last;
        internal bool Accept(long id, bool covered)
        {
            if (id > 0) _last = id;
            if (covered) { Interrupt(); return false; }
            return id == 0 || id > _consumed;
        }
    }
    private readonly FlashGate _solarGate = new();
    private void HoldCompactRow()
    {
        CancelCompactFade(restoreContent: false);
        Compact.Visibility = Visibility.Hidden;
        SetImmediate(Compact, OpacityProperty, 0d);
        SetImmediate(CompactRings, OpacityProperty, 0d);
        ClearSolarExit();
    }

    private bool InterruptSolar()
    {
        _solarGate.Interrupt();
        if (_solarCard == null && _solarOutgoing == null) return false;
        _solarWaiting = true;
        HoldCompactRow();
        if (_solarPanel != null) IslandContent.Children.Remove(_solarPanel);
        _solarPanel = null; _solarText = null; _solarFill = null; _solarIcon = null;
        _solarCard = null;
        _solarMeasured = 0;
        CompactRings.ClearValue(OpacityProperty);
        return true;
    }
    // A clipboard change (e.g. Snipping Tool) can coincide with a system toast.
    // Re-read the current card after the notice hands the surface back, never replay stale copies.
    private void ResumeSolar()
    {
        if (!_solarWaiting || NoticeHoldsWidth || _noticeWindow?.Leaving == true) return;
        _solarWaiting = false;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
            () => _app.Extras?.Render());
    }
    private Grid? _solarOutgoing;
    private SolarCard? _solarCard;
    private Border? _solarFill;
    private TextBlock? _solarText;
    private SolarGlyph? _solarIcon;
    private Grid? _solarPanel;
    private Ellipse? _solarDot;
    private int _solarPrivacy;
    private (int Privacy, bool Expanded, CompactStyle Style, double Scale, double Height, bool Motion) _solarDotState;
    private readonly TranslateTransform _solarDotShift = new();
    private bool SolarLift=>!_preview && !HiddenByRules && _solarCard!=null;
    private CompactStyle SolarStyle=>Settings.Style==CompactStyle.Line ? Settings.LineOpens==IndicatorOpens.Notch?CompactStyle.Notch:CompactStyle.Capsule : Settings.Style;
    // The host adds its own insets and shoulders. Supply only the actual content width.
    private double _solarMeasured;
    private const double MeterLength=82, IconSize=18, IconGap=7, MeterGap=7, DotSlot=14;
    private double PrivacySlot => DevicePixels.Up(DotSlot * _scale, _pixelsPerDip > 0 ? _pixelsPerDip : 1);
    private double SolarWidth => _solarMeasured * _scale + (_solarPrivacy == 0 ? 0 : PrivacySlot);
    private static bool MusicCard(SolarKind k)=>k is SolarKind.Song or SolarKind.Paused or SolarKind.Resumed;
    private static bool IsMeter(SolarKind k)=>k is SolarKind.Volume or SolarKind.Light;
    private static TextBlock AlertLabel(SolarCard card){
        bool clock=card.Kind is SolarKind.Timer or SolarKind.Stopwatch or SolarKind.Sleep;
        var label=new TextBlock{Text=card.Label,FontFamily=new FontFamily(clock?"Consolas":"Segoe UI"),
            FontSize=clock?14:12.5,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,
            MaxWidth=208,TextTrimming=TextTrimming.CharacterEllipsis};
        if(IsMeter(card.Kind)){label.Width=34;label.TextAlignment=TextAlignment.Right;}
        return label;
    }
    private static double MeasureAlert(SolarCard card){
        var label=AlertLabel(card);
        label.Measure(new Size(double.PositiveInfinity,24));
        return Math.Ceiling(IconSize+IconGap+label.DesiredSize.Width+(IsMeter(card.Kind)?MeterLength+MeterGap:card.Kind is SolarKind.Paused or SolarKind.Resumed?26:0))+1;
    }
    private static Brush SolarInk(string color){
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); b.Freeze(); return b;
    }
    internal void SolarRefresh(SolarCard? card,int privacy,bool motion,long flashId = 0)
    {
        if (_hwnd==IntPtr.Zero || _retiring || _poweringOff) return;
        bool covered = NoticeHoldsWidth || _noticeWindow?.Leaving == true || _noticeAfterBoot != null || NoticePeeking;
        if (!_solarGate.Accept(flashId, covered))
        {
            if (covered) _solarWaiting = true;
            return;
        }
        bool fromLine = _laidOutIndicator && card != null && !_expanded;
        bool redraw = _solarCard?.Kind!=card?.Kind || (_solarPrivacy==0)!=(privacy==0);
        bool changed=_solarCard!=card;
        if(changed){
            double width=card==null?0:MeasureAlert(card);
            redraw|=width!=_solarMeasured;
            _solarMeasured=width;
        }
        bool wasPlayback = _solarCard is {} before && MusicCard(before.Kind);
        bool leaving=_solarPanel!=null && _solarCard!=null && card==null && motion && Animates &&
            !_preview && !_expanded && !_islandCovered && !NoticeHoldsWidth && !IsSuppressed;
        bool privacyChanged = _solarPrivacy != privacy;
        _solarCard=card; _solarPrivacy=privacy;
        if (changed && card != null)
        {
            if (!_expanded && !_preview) HoldCompactRow();
            RowLayer.Check(this);
        }
        if(redraw && !_preview && !(_expanded && !privacyChanged && (card?.Kind is SolarKind.Favorite or SolarKind.Song or SolarKind.Paused or SolarKind.Resumed || card==null && (_solarPanel==null || wasPlayback)))){
            _solarReturn=leaving;
            try{ApplySettings(!_expanded,keepRow:EffectiveStyle==Collapsed.Style);}
            finally{_solarReturn=false;}
        }
        bool show=card!=null && !_preview && !_expanded && !_islandCovered && !IsSuppressed && !NoticeHoldsWidth;
        if(show && _solarPanel==null){
            CompactRings.BeginAnimation(OpacityProperty,null);
            ClearSolarExit();
        }
        if(show && (changed || _solarPanel==null))SolarPaint(card!,motion && Animates,fromLine);
        if(show && _solarPanel!=null){
            double pad=(EffectiveStyle==CompactStyle.Notch?CollapsedLimits.NotchShoulder+8:8)*_scale;
            _solarPanel.Margin=new Thickness(pad,1,pad+(privacy==0?0:PrivacySlot),1);
            _solarPanel.MaxHeight=24*_scale;
        }
        if(!show && _solarPanel!=null){
            if(leaving && EffectiveStyle!=CompactStyle.Line)FadeSolarExit(_solarPanel);
            else IslandContent.Children.Remove(_solarPanel);
            _solarPanel=null;_solarText=null;_solarFill=null;_solarIcon=null;
            CompactRings.ClearValue(OpacityProperty);
        }
        if(show && CompactRings.Opacity!=0){
            CompactRings.BeginAnimation(OpacityProperty,null);
            CompactRings.Opacity=0;
        }
        // A sensor switch can change ink without triggering a layout.
        if (privacyChanged)
        {
            PlaceSolarMarker(Collapsed, _expanded, 0, motion);
            UpdateLineDot();
        }
    }

    private void PlaceSolarMarker(CollapsedShape shape, bool expanded, int duration, bool motion)
    {
        if (_solarDot == null && _solarPrivacy == 0) return;
        bool onLine = !expanded && shape.Style == CompactStyle.Line;
        bool animate = motion && Animates && !_preview;
        double height = _frame.Across ? shape.Surface.Width : shape.Surface.Height;
        var state = (_solarPrivacy, expanded, shape.Style, _scale, height, animate);
        if (_solarDotState == state) return;
        _solarDotState = state;
        if (_solarDot == null)
        {
            _solarDot = new Ellipse
            {
                Opacity = 0, IsHitTestVisible = false, RenderTransform = _solarDotShift,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top
            };
            Panel.SetZIndex(_solarDot, 1000);
            IslandContent.Children.Add(_solarDot);
        }
        var dot = _solarDot;
        bool visible = dot.Visibility == Visibility.Visible && dot.Opacity > 0;
        double previousTop = dot.Margin.Top + _solarDotShift.Y;
        double previousRight = dot.Margin.Right - _solarDotShift.X;
        double size = 5.2 * _scale;
        // Both positions are relative to the same corner. Centring in the
        // live island would carry the marker down while the panel grows.
        double top = expanded ? 7 * _scale : Math.Max(0, (height - size) / 2);
        double right = (expanded ? 18 : shape.Style == CompactStyle.Notch ? 10 + CollapsedLimits.NotchShoulder : 10) * _scale;
        dot.Width = dot.Height = size;
        dot.Margin = new Thickness(0, top, right, 0);
        dot.Visibility = onLine ? Visibility.Collapsed : Visibility.Visible;
        if (_solarPrivacy != 0) dot.Fill = SolarInk(_solarPrivacy == 2 ? "#35DC7C" : "#FF494F");
        double target = _solarPrivacy == 0 || onLine ? 0 : 1;
        if (animate && visible && target > 0 && duration > 0)
        {
            // On a reversal start at the current rendered offset, even mid-flight.
            var time = TimeSpan.FromMilliseconds(Math.Min(280, duration));
            DoubleAnimation Glide(double distance) => new(distance, 0, time)
                { EasingFunction = Soft.Out, FillBehavior = FillBehavior.Stop };
            _solarDotShift.BeginAnimation(TranslateTransform.XProperty, Glide(right - previousRight));
            _solarDotShift.BeginAnimation(TranslateTransform.YProperty, Glide(previousTop - top));
        }
        else if (!animate || onLine || !visible)
        {
            _solarDotShift.BeginAnimation(TranslateTransform.XProperty, null);
            _solarDotShift.BeginAnimation(TranslateTransform.YProperty, null);
        }
        double opacity = dot.Opacity;
        SetImmediate(dot, OpacityProperty, target);
        if (animate && !onLine && opacity != target)
            dot.BeginAnimation(OpacityProperty, new DoubleAnimation(opacity, target, TimeSpan.FromMilliseconds(185))
                { EasingFunction = Soft.Out, FillBehavior = FillBehavior.Stop });
    }
    private void ClearSolarExit(){
        if(_solarOutgoing is not {} old)return;
        _solarOutgoing=null;IslandContent.Children.Remove(old);
    }
    private void FadeSolarExit(Grid outgoing){
        ClearSolarExit();
        _solarOutgoing=outgoing;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        double ms=Math.Clamp(Settings.AnimationDuration*.34,115,185);
        var fade=new DoubleAnimation(outgoing.Opacity,0,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease};
        fade.Completed+=(_,_)=>{if(ReferenceEquals(outgoing,_solarOutgoing))ClearSolarExit();};
        outgoing.BeginAnimation(OpacityProperty,fade);
        var shrink=new ScaleTransform();
        outgoing.RenderTransformOrigin=new Point(.5,.5);outgoing.RenderTransform=shrink;
        var shrinkAnim=new DoubleAnimation(1,.93,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease};
        shrink.BeginAnimation(ScaleTransform.ScaleXProperty,shrinkAnim);
        shrink.BeginAnimation(ScaleTransform.ScaleYProperty,shrinkAnim);
        CompactRings.BeginAnimation(OpacityProperty,new DoubleAnimationUsingKeyFrames{
            FillBehavior=FillBehavior.Stop,
            KeyFrames={
                new DiscreteDoubleKeyFrame(0,TimeSpan.Zero),
                new DiscreteDoubleKeyFrame(0,TimeSpan.FromMilliseconds(ms)),
                new EasingDoubleKeyFrame(1,TimeSpan.FromMilliseconds(ms*1.95),ease)
            }
        });
    }
    private void SolarPaint(SolarCard card,bool animate,bool fromLine = false)
    {
        var k=card.Kind;
        bool meter=k is SolarKind.Volume or SolarKind.Light;
        if (_solarPanel?.Tag is SolarKind prev && prev==k && (meter || k is SolarKind.Sleep or SolarKind.Timer or SolarKind.Stopwatch))
        {
            _solarText!.Text=card.Label;
            if(k is SolarKind.Timer or SolarKind.Stopwatch)_solarIcon!.Set(card.Level,animate);
            if(meter){SolarLevel(card.Level,animate);_solarIcon!.Set(card.Level,animate);}
            return;
        }
        if (_solarPanel!=null) IslandContent.Children.Remove(_solarPanel);
        _solarPanel=new Grid { Tag=k,IsHitTestVisible=false };
        var row=new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center, Height=24 };
        var accent=SolarInk(k switch {
            SolarKind.Charge or SolarKind.Copy or SolarKind.Camera => "#39E78C",
            SolarKind.Mic => "#FF4557", SolarKind.Mute => card.Label=="Mic muted"?"#FF4557":"#39E78C",
            SolarKind.Light or SolarKind.Timer=> "#FFCD50", SolarKind.Sleep or SolarKind.Audio => "#BDADFF", _=>"#8BC7FF" });
        var ink=UI.Brush(Look.Primary);
        FrameworkElement icon;
        if(MusicCard(k))icon=MusicVisuals.Cover(_app.Local?.Cover,IconSize,5,look:Look);
        else if(k==SolarKind.Favorite)icon=MusicVisuals.Icon("liked",IconSize,SolarInk("#FF4966"),Look);
        else {var glyph=_solarIcon=new SolarGlyph(k,accent,IconSize);icon=glyph;
        glyph.Set(k==SolarKind.Charge && card.Level<0?100:card.Level,animate);
        }
        icon.VerticalAlignment=VerticalAlignment.Center; icon.Margin=new Thickness(0,0,IconGap,0);
        if(animate)
        {
            var scale=new ScaleTransform(); icon.RenderTransformOrigin=new Point(.5,.5);icon.RenderTransform=scale;
            var pop=new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(310)){EasingFunction=new BackEase{Amplitude=.48,EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,pop);scale.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
        }
        row.Children.Add(icon);
        if(meter)
        {
            _solarFill=new Border {Width=0, Background=k==SolarKind.Light ? accent:ink, HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(1.05)};
            row.Children.Add(new Border {Background=SolarInk("#407E8493"),Height=3.65,Width=MeterLength,CornerRadius=new CornerRadius(1.05),Margin=new Thickness(0,0,MeterGap,0),Child=_solarFill});
            SolarLevel(card.Level,animate);
        }
        _solarText=AlertLabel(card);_solarText.Foreground=ink;
        row.Children.Add(_solarText);
        if(k is SolarKind.Paused or SolarKind.Resumed){
            FrameworkElement tail=k==SolarKind.Paused ? MusicVisuals.Icon("pause",14,ink,Look)
                : LiveBars(13,16);
            row.Children.Add(new Grid{Width=18,Height=20,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0),Children={tail}});
        }
        _solarPanel.Children.Add(new Viewbox{Stretch=Stretch.Uniform,Child=row});
        if(animate && k==SolarKind.Charge)
            icon.BeginAnimation(OpacityProperty,new DoubleAnimation(.4,1,TimeSpan.FromMilliseconds(380)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(2),FillBehavior=FillBehavior.Stop});
        if(animate)
        {
            // Keep the content transparent even before the first clock tick.
            int delay = fromLine ? (int)(PanelMotion.Length(Settings.AnimationDuration, closing:false, keyboard:false)
                * (EffectiveStyle == CompactStyle.Notch ? .67 : .37)) : 0;
            _solarPanel.Opacity=0;
            _solarPanel.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){
                BeginTime=TimeSpan.FromMilliseconds(delay), EasingFunction=Soft.Out });
        }
        Panel.SetZIndex(_solarPanel,900);IslandContent.Children.Add(_solarPanel);
    }
    private void SolarLevel(int percent,bool motion)
    {
        if(_solarFill==null)return;
        double to=MeterLength*Math.Clamp(percent,0,100)/100d,from=_solarFill.Width;
        _solarFill.BeginAnimation(WidthProperty,null); _solarFill.Width=to;
        if(motion) _solarFill.BeginAnimation(WidthProperty,new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(255))
            {EasingFunction=new QuarticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
    }
}
