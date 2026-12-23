// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.Windows.Media.Animation;
namespace BrimDeck;

// Critically damped alert exit. Snap both edges from the same clock, so a change
// of width parity cannot leave a one-pixel correction for the last frame.
internal sealed class SolarSpring(double left, double width, double targetLeft, double targetWidth, double dpi) : IEasingFunction
{
    public double Ease(double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        double tail = (1 + 8.8*t) * Math.Exp(-8.8*t);
        double u = Math.Clamp((t - .72) / .28, 0, 1);
        return 1 - tail * (1 - u*u*(3 - 2*u));
    }

    internal (double Left, double Width) Frame(double progress)
    {
        if (progress <= 0) return (left, width);
        if (progress >= 1) return (targetLeft, targetWidth);
        double t = Ease(progress);
        double x = Math.Round(left*dpi), end = Math.Round(targetLeft*dpi);
        double r = x + Math.Round(width*dpi), endR = end + Math.Round(targetWidth*dpi);
        double start = Math.Round(x + (end-x)*t);
        return (start/dpi, (Math.Round(r + (endR-r)*t)-start)/dpi);
    }
}
