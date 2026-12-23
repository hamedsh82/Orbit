// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2. Iranian civil calendar, Institute of Geophysics, University of Tehran, 1405 and 1406.
// Solar month/day keys are MMDD. Never extrapolate lunar events by adding a fixed number of days.
using System.Globalization;
namespace BrimDeck.Core;
public static class IranDates
{
    private static readonly Dictionary<int,string> Fixed=new(){
        [101]="Nowruz",[102]="Nowruz",[103]="Nowruz",[104]="Nowruz",[112]="Islamic Republic Day",[113]="Nature Day · Sizdah Bedar",
        [314]="Imam Khomeini memorial",[315]="15 Khordad uprising",[1122]="Islamic Revolution Day",[1229]="Oil nationalization"
    };
    private static readonly Dictionary<int,string> Events=new(){
        [106]="Zoroaster’s birthday",[107]="Art of performance",[118]="Health Day",[120]="Nuclear Technology Day",[125]="Attar Day",
        [129]="Army Day",[201]="Saadi Day",[203]="Sheikh Bahai Day",[209]="Councils Day",[210]="Persian Gulf Day",
        [211]="Workers’ Day",[212]="Teachers’ Day",[215]="Shiraz Day",[225]="Ferdowsi Day",[228]="Khayyam Day",
        [301]="Mulla Sadra Day",[303]="Liberation of Khorramshahr",[304]="Resistance Day",[320]="Handicrafts Day",[325]="Flowers Day",
        [401]="Guilds Day",[407]="Judiciary Day",[410]="Industry Day",[413]="Tirgan",[414]="Pen Day",[422]="Information Technology Day",
        [509]="Blood Donation Day",[514]="Constitutional Revolution",[517]="Journalists’ Day",[601]="Doctors’ Day",[605]="Pharmacists’ Day",
        [613]="Al-Biruni Day",[621]="Iranian Cinema Day",[627]="Persian Poetry Day",[631]="Defence Week",
        [701]="First day of school",[707]="Firefighters’ Day",[708]="Rumi Day",[716]="Mehregan",[720]="Hafez Day",
        [726]="Sports Day",[801]="Statistics Day",[813]="School Students’ Day",[814]="Public Culture Day",[824]="Book Day",
        [916]="University Students’ Day",[925]="Research Day",[930]="Yalda Night",[1004]="Christmas",[1005]="Earthquake Safety Day",
        [1029]="Clean Air Day",[1112]="Start of the Ten Days of Dawn",[1119]="Air Force Day",[1205]="Engineers’ Day",[1215]="Tree Planting Day"
    };
    private static readonly Dictionary<int,string> Lunar=new(), Observed=new();
    static IranDates()
    {
        void Pair(int a,int b,string label,bool holiday=true){
            var map=holiday?Lunar:Observed;
            if(a>0)map.Add(14050000+a,label);
            if(b>0)map.Add(14060000+b,label);
        }
        Pair(101,0,"Eid al-Fitr holiday");
        Pair(125,114,"Imam Sadeq memorial");Pair(306,227,"Eid al-Adha");Pair(314,304,"Eid al-Ghadir");
        Pair(403,324,"Tasua");Pair(404,325,"Ashura");Pair(513,503,"Arbaeen");
        Pair(521,511,"Prophet Muhammad & Imam Hasan memorial");Pair(522,512,"Imam Reza memorial");
        Pair(530,520,"Imam Hasan Askari memorial");Pair(608,529,"Birth of Muhammad & Imam Sadeq");
        Pair(822,811,"Fatimah memorial");Pair(1002,921,"Birth of Imam Ali · Father’s Day");
        Pair(1016,1005,"Mab'ath");Pair(1104,1023,"Mid-Sha'ban");
        Pair(1209,1128,"Imam Ali memorial");Pair(1219,1208,"Eid al-Fitr");Pair(1220,1209,"Eid al-Fitr holiday");
        Pair(130,119,"Birth of Fatimah Masumah",false);Pair(209,130,"Birth of Imam Reza",false);
        Pair(305,226,"Day of Arafah",false);Pair(326,316,"Islamic New Year",false);
        Pair(909,828,"Mother’s Day",false);Pair(1022,1011,"Birth of Imam Hussein",false);
        Pair(1023,1012,"Birth of Abbas",false);Pair(1024,1013,"Birth of Imam Sajjad",false);
        Pair(1119,1108,"Ramadan begins",false);Pair(1206,1125,"Night of Qadr",false);
        Pair(1208,1127,"Night of Qadr",false);Pair(1210,1129,"Night of Qadr",false);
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
        if(opt.Nowruz)parts.Add($"Nowruz in {UntilNowruz(today)}d");
        if(opt.NextHoliday && Next(today) is {} next)parts.Add($"{next.Title} in {next.Days}d");
        return string.Join("   ·   ",parts);
    }
}
