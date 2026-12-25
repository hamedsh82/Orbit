// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras — dispatcher-owned state. Workers return only transient display values.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using BrimDeck.Core;
using BrimDeck.Core.Notices;
using BrimDeck.Native;

namespace BrimDeck;

public partial class App
{
    internal SolarHub? Extras { get; private set; }
}

internal sealed partial class SolarHub : IDisposable
{
    private readonly App app;
    private readonly DispatcherTimer pulse;

    private readonly HwndSource? host;
    private readonly IntPtr handle;
    private bool disposed,cam,mic;
    private SolarCard? flash;
    private long flashSequence;
    private long expires;
    private SolarOptions Opt=>app.Settings.SolarExtras;
    private long Now=>Environment.TickCount64;
    private bool Running=>!disposed && !app.Exiting && Opt.Enabled;
    private bool Visible=>Running && !DisplayPower.Unseen;
    private uint sequence;
    private int? caps,layout;
    private byte? ac;
    private SolarOptions? last;
    private readonly Queue<SolarCard> queue=new();
    public static readonly (string Name,SolarCard Card)[] Samples=[
        ("Headphones",new(SolarKind.Audio,"Studio Buds  ·  82%")),("USB drive",new(SolarKind.Usb,"Travel  ·  24 GB free")),
        ("Charging",new(SolarKind.Charge,"Charging  ·  63%",63)),("Volume",new(SolarKind.Volume,"68%",68)),
        ("Brightness",new(SolarKind.Light,"74%",74)),("Caps Lock",new(SolarKind.Caps,"Caps Lock on")),
        ("Language",new(SolarKind.Layout,"FA")),
        ("Timer",new(SolarKind.Timer,"00:04:32",272)),("Stopwatch",new(SolarKind.Stopwatch,"01:21.35",81)),
        ("Copy",new(SolarKind.Copy,"Copied")),("Mute",new(SolarKind.Mute,"Mic muted")),
        ("Camera",new(SolarKind.Camera,"Camera on")),("Microphone",new(SolarKind.Mic,"Mic in use"))];
    internal SolarHub(App owner)
    {
        app=owner; handle=owner.Deck.Handle; host=HwndSource.FromHwnd(handle); host?.AddHook(Messages);
        pulse=new DispatcherTimer(DispatcherPriority.Background,app.Dispatcher){Interval=TimeSpan.FromMilliseconds(125)};
        pulse.Tick+=(_,_)=>Tick();
        Apply();
    }
    public void Apply()
    {
        var o=Opt;
        if(last==o || disposed)return;
        var old=last; last=o;
        if(!o.Enabled || !o.SleepTimer)CancelSleep();
        if(!o.Enabled || !o.ClockTimer && !o.Stopwatch) clockCard=null;
        if(!o.Enabled || !o.Camera)cam=false;
        if(!o.Enabled || !o.Microphone)mic=false;
        sequence=GetClipboardSequenceNumber(); layout=caps=null; ac=null;
        flash=null; queue.Clear();previewCamera=previewMic=false;
        ConfigureSources(o,old);
        if(o.Enabled)pulse.Start();else pulse.Stop();
        Render();
    }
    internal void Preview(int index)
    {
        if(index<0 || index>=Samples.Length || !Visible)return;
        queue.Clear();previewCamera=Samples[index].Card.Kind==SolarKind.Camera;previewMic=Samples[index].Card.Kind==SolarKind.Mic;
        previewEnd=Now+Opt.Duration+2600;SetCard(Samples[index].Card);
    }
    internal void DismissPlayback()
    {
        if (flash?.Kind is not (SolarKind.Song or SolarKind.Paused or SolarKind.Resumed)) return;
        flash = null;
        Render();
    }
    internal void LocalNotice(string label,bool heart,SolarKind kind=SolarKind.Song){
        if(!Opt.Enabled||!Visible||app.Notices.Paused||app.Notices.Quiet)return;
        if(!heart && app.Decks.Any(d=>d.ViewingPlayer))return;
        SetCard(new(heart?SolarKind.Favorite:kind,Short(label,48)));
        expires=Now+(heart||kind!=SolarKind.Song?1400:2500);
    }
    private void Alert(SolarCard card)
    {
        if(!Visible || app.Notices.Paused || app.Notices.Quiet)return;
        if(flash is { } shown && Now<expires && shown.Kind!=card.Kind && card.Kind is SolarKind.Audio or SolarKind.Usb or SolarKind.Charge)
        {
            if(queue.Count<4 && !queue.Contains(card))queue.Enqueue(card);
            return;
        }
        SetCard(card);
    }
    private void SetCard(SolarCard card)
    {
        idle=false;flash=card;flashSequence++;
        expires=Now+Math.Clamp(Opt.Duration,800,4000)+(card.Kind==SolarKind.Charge?1400:0);
        Render();
    }
    internal void Render()
    {
        SolarCard? card=Visible?flash??clockCard:null;
        bool intro=card?.Kind is SolarKind.Camera or SolarKind.Mic;
        int dot=Visible && !intro?SolarOptions.Privacy(cam||previewCamera,mic||previewMic):0;
        foreach(var d in app.Decks.ToArray()){
            d.SolarRefresh(card,dot,Opt.Motion,flash != null ? flashSequence : 0);
            d.UpdateSleepLabel(SleepLeft);
        }
    }
    private bool previewCamera,previewMic;
    private long previewEnd;
    public void Headphones(string name,int? percent)
    {
        if(Opt.Headset)Alert(new(SolarKind.Audio,Short(name,17)+(percent.HasValue?$"  ·  {percent}%":"  ·  Connected")));
    }
    private static string Short(string text,int n)=>text.Length<=n?text:text[..(n-1)]+"…";
    private bool idle;
    private string? lastSleepLabel;
    private void Tick()
    {
        CheckSleep();
        if(Now>=previewEnd)previewCamera=previewMic=false;
        if(!Visible){flash=null;queue.Clear();layout=caps=null;ac=null;sequence=GetClipboardSequenceNumber();return;}
        if(flash!=null && Now>=expires)
        {
            flash=null;
            if(queue.TryDequeue(out var card))SetCard(card);
        }
        var o=Opt;
        if(o.Caps)
        {
            int value=GetKeyState(0x14)&1;
            if(caps is {} before && before!=value)Alert(new(SolarKind.Caps,value==1?"Caps Lock on":"Caps Lock off"));
            caps=value;
        }
        if(o.Layout)
        {
            uint thread=GetWindowThreadProcessId(GetForegroundWindow(),out _);
            int next=thread==0 ? 0 : (int)(GetKeyboardLayout(thread).ToInt64()&0xffff);
            if(next>0 && layout!=next)
            {
                if(layout.HasValue)
                {
                    try{var code=CultureInfo.GetCultureInfo(next).TwoLetterISOLanguageName.ToUpperInvariant();Alert(new(SolarKind.Layout,code));}
                    catch(CultureNotFoundException){}
                }
                layout=next;
            }
        }
        if(o.Charger && GetSystemPowerStatus(out var power) && power.Line<=1)
        {
            if(ac==0 && power.Line==1)Alert(new(SolarKind.Charge,(power.Flags!=255 && (power.Flags&8)!=0 ? "Charging":"Plugged in")+(power.Percent<=100?$"  ·  {power.Percent}%":""),power.Percent));
            ac=power.Line;
        }
        if(o.Copy)ClipboardTick();
        SourcesTick(o);
        bool settled=flash==null && clockCard==null && !mic && !cam && !previewCamera && !previewMic;
        if(!settled || !idle)Render();
        else if(sleepUntil!=null && SleepLeft!=lastSleepLabel){
            lastSleepLabel=SleepLeft;
            foreach(var d in app.Decks.ToArray())d.UpdateSleepLabel(lastSleepLabel);
        }
        idle=settled;
    }
    private void ClipboardTick()
    {
        var next=GetClipboardSequenceNumber();
        if(next==sequence || next==0 || CountClipboardFormats()==0)return;
        sequence=next;
        if(Opt.Copy)Alert(new(SolarKind.Copy,"Copied"));
    }
    private IntPtr Messages(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled)
    {
        if(message==0x219 && wp.ToInt64()==0x8000 && Running && Opt.Usb && lp!=IntPtr.Zero && Marshal.ReadInt32(lp,4)==2)
            DriveArrived(Marshal.ReadInt32(lp,12));
        return IntPtr.Zero;
    }
    public void Dispose()
    {
        disposed=true;pulse.Stop();host?.RemoveHook(Messages);
        StopWorkers();
    }
    [StructLayout(LayoutKind.Sequential)] private struct Power { public byte Line,Flags,Percent,Saver;public uint Remaining,Full; }
    [DllImport("kernel32")] private static extern bool GetSystemPowerStatus(out Power state);
    [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32")] private static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32")] private static extern short GetKeyState(int key);
    [DllImport("user32")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32")] private static extern int CountClipboardFormats();
}
