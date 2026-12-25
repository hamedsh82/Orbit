// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2 · original rounded vector icons, in a 24 DIP coordinate system.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace BrimDeck;
internal enum SolarKind { Audio, Usb, Charge, Volume, Light, Caps, Layout, Copy, Mute, Camera, Mic, Sleep, Output, Timer, Stopwatch, Song, Favorite, Paused, Resumed }
internal sealed record SolarCard(SolarKind Kind, string Label,int Level=-1);
internal sealed class SolarGlyph : FrameworkElement
{
    private readonly SolarKind kind;
    private readonly Brush ink;
    private static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(double),typeof(SolarGlyph),
        new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    public SolarGlyph(SolarKind kind,Brush ink,double size=19){
        this.kind=kind;this.ink=ink;Width=Height=size; IsHitTestVisible=false; SnapsToDevicePixels=false;
    }
    public void Set(int n,bool animate){
        double value=Math.Clamp(n,0,100)/100d, from=(double)GetValue(ValueProperty);
        if(kind is SolarKind.Timer or SolarKind.Stopwatch){
            value=Math.Max(0,n);
            if(Math.Abs(value-from)>3)from=value+(kind==SolarKind.Timer?1:-1);
        }
        BeginAnimation(ValueProperty,null);SetValue(ValueProperty,value);
        if(animate)BeginAnimation(ValueProperty,new DoubleAnimation(from,value,TimeSpan.FromMilliseconds(kind is SolarKind.Timer or SolarKind.Stopwatch?680:245))
            {EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
    }
    private static readonly Dictionary<string,Geometry> shapes=new();
    protected override void OnRender(DrawingContext dc){
        dc.PushTransform(new ScaleTransform(ActualWidth/24,ActualHeight/24));
        double t=(double)GetValue(ValueProperty);
        var pen=new Pen(ink,1.75){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        void Draw(string path){
            if(!shapes.TryGetValue(path,out var g)){g=Geometry.Parse(path);g.Freeze();shapes[path]=g;}
            dc.DrawGeometry(null,pen,g);
        }
        void Box(double x,double y,double w,double h,double r)=>dc.DrawRoundedRectangle(null,pen,new Rect(x,y,w,h),r,r);
        void Circle(double x,double y,double r)=>dc.DrawEllipse(null,pen,new Point(x,y),r,r);
        switch(kind){
            case SolarKind.Volume:
                Draw("M 7,8 L 10.6,4.9 Q 13,3 13,6 L 13,18 Q 13,21 10.6,19.1 L 7,16 H 5 Q 2.5,16 2.5,13.5 V 10.5 Q 2.5,8 5,8 Z");
                if(t<.005)Draw("M 17,10 L 21,14 M 21,10 L 17,14");
                else {
                    Draw("M 16,9 Q 18.5,12 16,15");
                    dc.PushOpacity(Math.Clamp((t-.05)*2,0,1));Draw("M 19,6 Q 24,12 19,18");dc.Pop();
                }break;
            case SolarKind.Light:
                Circle(12,12,3.8+t*1.6);
                dc.PushTransform(new RotateTransform(t*45,12,12));
                for(int i=0;i<8;i++){dc.DrawLine(pen,new Point(12,5-t),new Point(12,3-t*1.6));dc.PushTransform(new RotateTransform(45,12,12));}
                for(int i=0;i<9;i++)dc.Pop();break;
            case SolarKind.Charge:
                Box(1.6,5.6,18.1,12.8,3.6);Draw("M 22.2,10.3 V 13.7");
                dc.PushOpacity(.42);dc.DrawRoundedRectangle(ink,null,new Rect(3.6,7.6,14.1*t,8.8),1.6,1.6);dc.Pop();
                Draw("M 11.6,8.3 L 8.6,12 H 12.9 L 10,15.8");break;
            case SolarKind.Audio:Draw("M 3,14 V 11 A 9,9 0 0 1 21,11 V 14");Box(3,12,5,8,2);Box(16,12,5,8,2);break;
            case SolarKind.Usb:Box(5,8,14,13,3.4);Draw("M 8,8 V 3 H 16 V 8 M 10,17 H 14");break;
            case SolarKind.Caps: Draw("M 8,16 H 16 V 11 H 20 L 12,3 L 4,11 H 8 Z M 8,20 H 16");break;
            case SolarKind.Layout:Box(2,5,20,14,4);Draw("M 6,9 H 6.2 M 10,9 H 10.2 M 14,9 H 14.2 M 18,9 H 18.2 M 7,12 H 7.2 M 12,12 H 12.2 M 17,12 H 17.2 M 9,15 H 15");break;
            case SolarKind.Copy:Box(7,7,14,14,4);Draw("M 3,15 V 7 Q 3,3 7,3 H 15 M 10.5,14 L 13,16.5 L 17.5,11.5");break;
            case SolarKind.Camera:Box(2,6,14,12,3.5);Draw("M 16,10 L 21,7 V 17 L 16,14");break;
            case SolarKind.Mute:case SolarKind.Mic:Box(8.5,2,7,13,3.5);Draw("M 5,11 A 7,7 0 0 0 19,11 M 12,18 V 22");
                if(kind==SolarKind.Mute && t==0)Draw("M 3,21 L 21,3");break;
            case SolarKind.Output:Box(2,3,20,14,3);Draw("M 8,21 L 12,15 L 16,21 Z");break;
            case SolarKind.Stopwatch:
            case SolarKind.Timer:{
                bool timer=kind==SolarKind.Timer;
                double cy=timer?12:13.6,r=timer?9:8;
                double angle=(t%60)*Math.PI/30;
                Point At(double theta,double radius)=>new(12+radius*Math.Sin(theta),cy-radius*Math.Cos(theta));
                pen.Thickness=1.6;
                if(timer){
                    dc.PushOpacity(.27);Circle(12,cy,r);dc.Pop();
                    double portion=angle<.0001 && t>0?Math.PI*2-.0001:angle;
                    var arc=new StreamGeometry();
                    using(var g=arc.Open()){
                        g.BeginFigure(At(0,r),false,false);
                        g.ArcTo(At(portion,r),new Size(r,r),0,portion>Math.PI,SweepDirection.Clockwise,true,false);
                    }
                    dc.DrawGeometry(null,pen,arc);
                    dc.DrawEllipse(ink,null,At(portion,r),1.5,1.5);
                    dc.DrawLine(pen,new Point(12,cy),At(angle,4.7));
                }else{
                    Circle(12,cy,r);Draw("M10,2 H14 M12,2 V4.6 M18,7 L19.7,5.3");
                    dc.DrawLine(pen,At(angle,-1.3),At(angle,5.1));
                }
                dc.DrawEllipse(ink,null,new Point(12,cy),1.25,1.25);
                break;
            }
            default: Circle(12,12,9);Draw("M 12,6.6 V 12 L 15.4,14.1");break;
        }
        dc.Pop();
    }
}
