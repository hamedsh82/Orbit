using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BrimDeck;

internal static class PlannerType
{
    internal static readonly FontFamily Face = new(new System.Uri("pack://application:,,,/"), "/Orbit;component/Fonts/#Estedad");
    // Keep contextual Persian joins at fractional advances, even on a transparent window.
    internal static void Smooth(DependencyObject target)
    {
        TextOptions.SetTextFormattingMode(target, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(target, TextRenderingMode.Grayscale);
        TextOptions.SetTextHintingMode(target, TextHintingMode.Animated);
    }

    // WPF mirrors the text surface for RTL. Logical Left is the physical right edge.
    internal static void Edit(TextBox box)
    {
        Smooth(box);
        box.FontFamily = Face;
        box.FontWeight = FontWeights.Medium;
        box.FlowDirection = FlowDirection.RightToLeft;
        box.TextAlignment = TextAlignment.Left;
    }
    internal static TextBlock Words(string text, double size, double line, string color, FontWeight? weight = null, bool wrap = false)
    {
        var label = new TextBlock {
            Text = text, FontSize = size + .5, LineHeight = line, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Foreground = UI.Brush(color),
            FontWeight = weight ?? FontWeights.Medium,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis
        };
        Smooth(label);
        label.FontFamily = Face;
        label.FlowDirection = FlowDirection.RightToLeft;
        label.TextAlignment = TextAlignment.Left;
        return label;
    }
}
