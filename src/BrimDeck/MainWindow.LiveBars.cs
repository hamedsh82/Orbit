using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using BrimDeck.Core;

namespace BrimDeck;
public partial class MainWindow
{
    internal MusicEqualizer LiveBars(double width, double height, Brush? color = null, double? barWidth = null)
    {
        var bars = new MusicEqualizer { InlineOnly = true, Bars = 3, BarWidth = barWidth ?? width * 3 / 13, Width = width,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            Height = height, Color = color ?? EqualizerColor, IsHitTestVisible = false };
        if (_compactEqualizer is { } source) bars.ContinueFrom(source);
        var timer = new DispatcherTimer(DispatcherPriority.Background, bars.Dispatcher) { Interval = TimeSpan.FromMilliseconds(33) };
        void Paint()
        {
            if (!bars.IsVisible || !Animates)
            {
                bars.Tick(0, false);
                timer.Stop();
                return;
            }
            bool playing = LocalActive ? Library.Playing : _mediaTrack?.State == MediaState.Playing;
            bars.Tick(playing ? LocalActive ? Library.Peak : _media?.Peak() ?? 0 : 0, playing);
            timer.Interval = TimeSpan.FromMilliseconds(playing ? 33 : 200);
            if (!timer.IsEnabled) timer.Start();
        }
        timer.Tick += (_, _) => Paint();
        bars.Loaded += (_, _) => Paint();
        bars.IsVisibleChanged += (_, _) => Paint();
        bars.Unloaded += (_, _) => timer.Stop();
        return bars;
    }
}
