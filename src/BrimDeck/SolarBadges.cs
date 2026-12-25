// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras · Calendar labels stay together when the day pane is resized.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BrimDeck.Core;

namespace BrimDeck;
internal sealed class SolarBadges:ScrollViewer
{
    private readonly WrapPanel chips=new(){FlowDirection=FlowDirection.LeftToRight,HorizontalAlignment=HorizontalAlignment.Left};
    private (DateOnly,DateOnly,SolarOptions,bool,bool,bool)? state;
    internal static string Countdown(int days, string title)
    {
        var digits = days.ToString(CultureInfo.InvariantCulture).ToCharArray();
        for (int i = 0; i < digits.Length; i++)
            if (char.IsAsciiDigit(digits[i])) digits[i] = (char)('۰' + digits[i] - '0');
        return $"{new string(digits)} روز تا {title}";
    }

    internal SolarBadges(){
        FlowDirection=FlowDirection.LeftToRight;
        Content=chips;
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        MaxHeight=46; Margin=new Thickness(0,2,0,0);
        Focusable=false;
    }
    internal void Show(DateOnly day,DateOnly today,SolarOptions opt,Brush primary){
        bool dark=primary is not SolidColorBrush solid || solid.Color.R*299+solid.Color.G*587+solid.Color.B*114>=135000;
        var key=(day,today,opt,dark,Solar.Enabled,SystemParameters.HighContrast);
        if(state==key)return;
        state=key;chips.Children.Clear();
        ScrollToTop();
        if(!opt.Enabled || !Solar.Supported(day)){Visibility=Visibility.Collapsed;return;}
        void Badge(string label,string hint,string night,string light){
            if(label.Length==0)return;
            var color=(Color)ColorConverter.ConvertFromString(dark?night:light);
            bool hc=SystemParameters.HighContrast;
            var text=new TextBlock{Text=label,FontFamily=PlannerType.Face,FontSize=11,FlowDirection=label.Any(c=>c>=0x600&&c<=0x6ff)?FlowDirection.RightToLeft:FlowDirection.LeftToRight,
                Foreground=hc?SystemColors.WindowTextBrush:new SolidColorBrush(color),FontWeight=FontWeights.Medium,
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
            PlannerType.Smooth(text);
            if(text.FlowDirection==FlowDirection.RightToLeft)text.FontSize=11.75;
            var pill=new SolarBorder{Child=text,Height=19,MaxWidth=220,Padding=new Thickness(7,0,7,0),
                CornerRadius=new CornerRadius(10),Margin=new Thickness(0,3,5,1),ToolTip=new TextBlock{Text=hint,FontFamily=PlannerType.Face,FlowDirection=text.FlowDirection,TextWrapping=TextWrapping.Wrap,MaxWidth=340},
                Background=hc?SystemColors.WindowBrush:new SolidColorBrush(Color.FromArgb(dark?(byte)32:(byte)24,color.R,color.G,color.B))};
            System.Windows.Automation.AutomationProperties.SetName(pill,hint);
            chips.Children.Add(pill);
        }
        if(opt.DualDate)Badge(day.ToString("d MMM yyyy",CultureInfo.InvariantCulture),day.ToString("D",CultureInfo.InvariantCulture),"#A5C9FF","#1859A2");
        var (holiday,occasion)=IranDates.For(day);
        if(opt.Holidays)Badge(holiday,holiday+" · تعطیل رسمی","#FF9096","#AF253A");
        if(opt.Events)Badge(occasion,occasion,"#D1B4FF","#6B3AB3");
        if(opt.Nowruz){
            int days=IranDates.UntilNowruz(today);
            var label=Countdown(days,"نوروز");
            Badge(label,label,"#72E3B2","#07694F");
        }
        if(opt.NextHoliday && IranDates.Next(today) is {} next){
            var label=Countdown(next.Days,next.Title);
            Badge(label,$"تعطیلی بعدی · {label}","#F6C471","#874E07");
        }
        Visibility=chips.Children.Count>0?Visibility.Visible:Visibility.Collapsed;
    }
}
