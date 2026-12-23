// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2.2. Shared, cached outline for fills and one-pixel strokes.
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace BrimDeck;

public class SolarBorder:Border
{
    private (Size,CornerRadius,double) key;
    private Geometry? outline;
    protected override void OnRender(DrawingContext dc){
        var r=CornerRadius;
        double stroke=BorderBrush==null?0:BorderThickness.Left;
        if(r==default || ActualWidth<=4 || ActualHeight<=4 || (ActualWidth==ActualHeight && r.TopLeft>=ActualWidth/2) ||
           (stroke>0 && (BorderThickness.Right!=stroke || BorderThickness.Top!=stroke || BorderThickness.Bottom!=stroke))){
            base.OnRender(dc);return;
        }
        var state=(RenderSize,r,stroke);
        if(outline==null || state!=key){
            key=state;
            double R(double radius)=>Math.Min(Math.Min(ActualHeight,ActualWidth)/2, radius*1.35);
            var corners=new CornerRadius(R(r.TopLeft),R(r.TopRight),R(r.BottomRight),R(r.BottomLeft));
            outline=IslandBorder.BuildOutline(ActualWidth,ActualHeight,0,corners,stroke/2,bend:.5);
        }
        dc.DrawGeometry(Background,stroke>0?new Pen(BorderBrush,stroke):null,outline);
    }
}
