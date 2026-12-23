// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2 · only read the Windows Clock application accessibility tree.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using BrimDeck.Core;
namespace BrimDeck;
internal static class SolarClock
{
    private delegate bool Visitor(IntPtr handle,IntPtr data);
    [DllImport("user32")] private static extern bool EnumWindows(Visitor callback,IntPtr data);
    [DllImport("user32")] private static extern bool EnumChildWindows(IntPtr parent,Visitor callback,IntPtr data);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr handle,out int pid);
    [DllImport("user32")] private static extern bool IsWindowVisible(IntPtr handle);
    private static HashSet<IntPtr> Windows(int pid){
        var hosts=new HashSet<int>();
        foreach(var frame in Process.GetProcessesByName("ApplicationFrameHost"))using(frame)hosts.Add(frame.Id);
        HashSet<IntPtr> matches=new();
        EnumWindows((h,_)=>{
            if(!IsWindowVisible(h))return true;
            GetWindowThreadProcessId(h,out int owner);
            if(owner==pid)matches.Add(h);
            if(hosts.Contains(owner))
                EnumChildWindows(h,(child,_)=>{
                    GetWindowThreadProcessId(child,out int inner);
                    if(inner==pid){matches.Add(h);return false;}
                    return true;
                },0);
            return true;
        },0);
        return matches;
    }
    internal static void Open(){
        try{Process.Start(new ProcessStartInfo("ms-clock:"){UseShellExecute=true});}catch{}
    }
    private static readonly Regex digits=new(@"(?<![\d:])(?:(\d{1,3}):)?([0-5]?\d):([0-5]\d)(?:[.,](\d{1,3}))?(?![\d:])",RegexOptions.CultureInvariant);
    internal static double? Parse(string name){
        if(name.Length>220)return null;
        name=string.Concat(name.Select(c=>char.IsDigit(c)?(char)('0'+CharUnicodeInfo.GetDecimalDigitValue(c)):c)).Replace(" : ",":");
        var m=digits.Match(name);
        if(!m.Success){
            var units=Regex.Matches(name,@"(\d+)\s*(hours?|minutes?|seconds?|centiseconds?|milliseconds?)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(units.Count==0)return null;
            double sum=0;
            foreach(Match unit in units){
                if(!int.TryParse(unit.Groups[1].Value,out int n))return null;
                sum+=n*(unit.Groups[2].Value.ToLowerInvariant() switch { "hour" or "hours"=>3600d,"minute" or "minutes"=>60d,"millisecond" or "milliseconds"=>.001,"centisecond" or "centiseconds"=>.01,_=>1d });
            }
            return sum;
        }
        int Val(int n)=>int.TryParse(m.Groups[n].Value,out int a)?a:0;
        return Val(1)*3600d+Val(2)*60d+Val(3)+(m.Groups[4].Success?Val(4)/Math.Pow(10,m.Groups[4].Length):0);
    }
    private record Sample(double Value,long At,long Moved,int Direction);
    private static Dictionary<string,Sample> samples=new();
    internal static SolarCard? Read(SolarOptions opt)
    {
        var next=new Dictionary<string,Sample>();
        double? timer=null,watch=null;
        long now=Environment.TickCount64;
        void Observe(string key,double value){
            int dir=0;long moved=0;
            if(samples.TryGetValue(key,out var old)){
                var delta=value-old.Value;
                if(delta==0){moved=old.Moved;dir=old.Direction;}
                else if(Math.Abs(delta)<=(now-old.At)/1000d+1.35){dir=Math.Sign(delta);moved=now;}
            }
            next[key]=new(value,now,moved,dir);
            if(value<=0 || now-moved>2000)return;
            if(dir<0 && opt.ClockTimer && (!timer.HasValue || timer>value))timer=value;
            if(dir>0 && opt.Stopwatch && (!watch.HasValue || watch<value))watch=value;
        }
        try{
            foreach(var p in Process.GetProcessesByName("Time")){
                using(p)try{
                    if(p.MainModule?.FileName.Contains(@"\Microsoft.WindowsAlarms_",StringComparison.OrdinalIgnoreCase)!=true)continue;
                    foreach(var hwnd in Windows(p.Id)){

                    var root=AutomationElement.FromHandle(hwnd);
                    var request=new CacheRequest{TreeFilter=System.Windows.Automation.Automation.RawViewCondition};
                    request.Add(AutomationElement.NameProperty);
                    request.Add(AutomationElement.AutomationIdProperty);
                    request.Add(AutomationElement.ControlTypeProperty);
                    request.Add(AutomationElement.ClassNameProperty);
                    using(request.Activate()){
                        int index=0;
                        List<string> parts=new();
                        var nodes=root.FindAll(TreeScope.Descendants,System.Windows.Automation.Condition.TrueCondition);
                        foreach(AutomationElement a in nodes){
                            var c=a.Cached;
                            string name=c.Name.Trim(),id=c.AutomationId;
                            if(c.ControlType==ControlType.Edit || name.Length==0)continue;
                            if(c.ClassName!="TimeTextBlock" && !id.Contains("Timer",StringComparison.OrdinalIgnoreCase) && !id.Contains("Stopwatch",StringComparison.OrdinalIgnoreCase) && c.ControlType!=ControlType.Text)continue;
                            if(Parse(name) is double value)Observe($"{hwnd}:{id}:{index++}",value);
                            if(c.ControlType==ControlType.Text && Regex.IsMatch(name,@"^\d{1,2}$|^[:.,]$"))parts.Add(name);
                        }
                        if(index==0 && parts.Count>=3){
                            var raw=string.Concat(parts);
                            if(!raw.Contains(':') && parts.Count is 3 or 4)raw=string.Join(":",parts.Take(3))+(parts.Count==4?"."+parts[3]:"");
                            if(Parse(raw) is double value)Observe($"{hwnd}:split",value);
                        }
                    }
                    }
                }catch{}
            }
        }catch{}
        samples=next;
        if(timer.HasValue)return new(SolarKind.Timer,SolarOptions.Remaining(TimeSpan.FromSeconds(timer.Value)),(int)Math.Ceiling(timer.Value));
        if(watch.HasValue)return new(SolarKind.Stopwatch,SolarOptions.Remaining(TimeSpan.FromSeconds(Math.Floor(watch.Value))),(int)Math.Floor(watch.Value));
        return null;
    }
}
