// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2. Iranian civil calendar, Institute of Geophysics, University of Tehran, 1405 and 1406.
// Solar month/day keys are MMDD. Never extrapolate lunar events by adding a fixed number of days.
using System.Globalization;
namespace BrimDeck.Core;
public static class IranDates
{
    private static readonly Dictionary<int,string> Fixed=new(){
        [101]="نوروز",[102]="نوروز",[103]="نوروز",[104]="نوروز",[112]="روز جمهوری اسلامی ایران",[113]="روز طبیعت · سیزده‌به‌در",
        [314]="رحلت امام خمینی",[315]="قیام ۱۵ خرداد",[1122]="پیروزی انقلاب اسلامی",[1229]="ملی شدن صنعت نفت"
    };
    private static readonly Dictionary<int,string> Events=new(){
        [106]="زادروز زرتشت",[107]="روز هنرهای نمایشی",[118]="روز سلامتی",[120]="روز ملی فناوری هسته‌ای",[125]="بزرگداشت عطار",
        [129]="روز ارتش",[201]="بزرگداشت سعدی",[203]="بزرگداشت شیخ بهایی",[209]="روز شوراها",[210]="روز ملی خلیج فارس",
        [211]="روز کارگر",[212]="روز معلم",[215]="روز شیراز",[225]="بزرگداشت فردوسی",[228]="بزرگداشت خیام",
        [301]="بزرگداشت ملاصدرا",[303]="آزادسازی خرمشهر",[304]="روز مقاومت و پایداری",[320]="روز صنایع دستی",[325]="روز گل و گیاه",
        [401]="روز اصناف",[407]="روز قوهٔ قضاییه",[410]="روز صنعت و معدن",[413]="جشن تیرگان",[414]="روز قلم",[422]="روز فناوری اطلاعات",
        [509]="روز اهدای خون",[514]="صدور فرمان مشروطیت",[517]="روز خبرنگار",[601]="روز پزشک",[605]="روز داروساز",
        [613]="بزرگداشت ابوریحان بیرونی",[621]="روز ملی سینما",[627]="روز شعر و ادب فارسی",[631]="آغاز هفتهٔ دفاع مقدس",
        [701]="آغاز سال تحصیلی",[707]="روز آتش‌نشانی و ایمنی",[708]="بزرگداشت مولانا",[716]="جشن مهرگان",[720]="بزرگداشت حافظ",
        [726]="روز تربیت بدنی و ورزش",[801]="روز آمار و برنامه‌ریزی",[813]="روز دانش‌آموز",[814]="روز فرهنگ عمومی",[824]="روز کتاب و کتاب‌خوانی",
        [916]="روز دانشجو",[925]="روز پژوهش",[930]="شب یلدا",[1004]="میلاد حضرت مسیح",[1005]="روز ایمنی در برابر زلزله",
        [1029]="روز هوای پاک",[1112]="آغاز دههٔ فجر",[1119]="روز نیروی هوایی",[1205]="روز مهندس",[1215]="روز درختکاری"
    };
    private static readonly Dictionary<int,string> Lunar=new(), Observed=new();
    static IranDates()
    {
        void Pair(int a,int b,string label,bool holiday=true){
            var map=holiday?Lunar:Observed;
            if(a>0)map.Add(14050000+a,label);
            if(b>0)map.Add(14060000+b,label);
        }
        Pair(101,0,"تعطیل عید فطر");
        Pair(125,114,"شهادت امام صادق");Pair(306,227,"عید قربان");Pair(314,304,"عید غدیر خم");
        Pair(403,324,"تاسوعای حسینی");Pair(404,325,"عاشورای حسینی");Pair(513,503,"اربعین حسینی");
        Pair(521,511,"رحلت پیامبر اکرم و شهادت امام حسن مجتبی");Pair(522,512,"شهادت امام رضا");
        Pair(530,520,"شهادت امام حسن عسکری");Pair(608,529,"میلاد پیامبر اکرم و امام صادق");
        Pair(822,811,"شهادت حضرت فاطمه زهرا");Pair(1002,921,"میلاد امام علی · روز پدر");
        Pair(1016,1005,"مبعث پیامبر اکرم");Pair(1104,1023,"نیمهٔ شعبان");
        Pair(1209,1128,"شهادت امام علی");Pair(1219,1208,"عید فطر");Pair(1220,1209,"تعطیل عید فطر");
        Pair(130,119,"میلاد حضرت معصومه",false);Pair(209,130,"میلاد امام رضا",false);
        Pair(305,226,"روز عرفه",false);Pair(326,316,"آغاز سال هجری قمری",false);
        Pair(909,828,"روز مادر",false);Pair(1022,1011,"میلاد امام حسین",false);
        Pair(1023,1012,"میلاد حضرت عباس",false);Pair(1024,1013,"میلاد امام سجاد",false);
        Pair(1119,1108,"آغاز ماه رمضان",false);Pair(1206,1125,"شب قدر",false);
        Pair(1208,1127,"شب قدر",false);Pair(1210,1129,"شب قدر",false);
    }
    public static (string Holiday,string Occasion) For(DateOnly day)
    {
        if(!Solar.Supported(day))return ("","");
        var p=Solar.Read(day);int k=p.Month*100+p.Day, full=p.Year*10000+k;
        static string Both(string? a,string? b)=>a==null?b??"":b==null?a:a+" · "+b;
        return (Both(Fixed.GetValueOrDefault(k),Lunar.GetValueOrDefault(full)),Both(Events.GetValueOrDefault(k),Observed.GetValueOrDefault(full)));
    }
    public static int UntilNowruz(DateOnly today){
        var y=Solar.Read(today).Year;
        return DateOnly.FromDateTime(new PersianCalendar().ToDateTime(y+1,1,1,0,0,0,0)).DayNumber-today.DayNumber;
    }
    public static (int Days,string Title)? Next(DateOnly today){
        for(int i=1;i<=366 && today.DayNumber<=DateOnly.MaxValue.DayNumber-i;i++){
            var d=today.AddDays(i);
            if(d.DayOfWeek is DayOfWeek.Thursday or DayOfWeek.Friday)continue;
            var holiday=For(d).Holiday;
            if(holiday.Length>0)return(i,holiday);
        }
        return null;
    }
    public static string Describe(DateOnly day,DateOnly today,SolarOptions opt)
    {
        if(!Solar.Supported(day)||!opt.Enabled)return "";
        var parts=new List<string>();
        var (holiday,eventName)=For(day);
        if(opt.DualDate)parts.Add(day.ToString("dd MMM yyyy",CultureInfo.InvariantCulture));
        if(opt.Holidays && holiday!="")parts.Add(holiday);
        if(opt.Events && eventName!="")parts.Add(eventName);
        if(opt.Nowruz)parts.Add($"{UntilNowruz(today)} روز تا نوروز");
        if(opt.NextHoliday && Next(today) is {} next)parts.Add($"{next.Days} روز تا {next.Title}");
        return string.Join("   ·   ",parts);
    }
}
