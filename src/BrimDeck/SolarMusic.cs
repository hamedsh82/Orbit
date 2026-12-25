// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2 · Media utilities.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using BrimDeck.Core;
using NAudio.CoreAudioApi;

namespace BrimDeck;
internal sealed partial class SolarHub
{
    private DateTimeOffset? sleepUntil;
    private string? sleepTarget;
    internal string? SleepLeft=>sleepUntil is {} end?SolarOptions.Remaining(end-DateTimeOffset.UtcNow):null;
    internal int SleepMinutes {get;private set;}
    public void StartSleep(string id,int minutes){
        if(!Running || !Opt.SleepTimer)return;
        SleepMinutes=minutes;sleepTarget=id;sleepUntil=DateTimeOffset.UtcNow.AddMinutes(minutes);idle=false;Render();
    }
    public void CancelSleep(){SleepMinutes=0;sleepUntil=null;sleepTarget=null;idle=false;}
    private async void CheckSleep(){
        if(sleepUntil is not {} until || DateTimeOffset.UtcNow<until || sleepTarget is not {} id)return;
        CancelSleep();
        bool ok=false;
        try{ok=app.Media is {} player && await player.SolarPause(id);}catch{}
        if(!ok && sleepUntil==null && Opt.SleepTimer)Alert(new(SolarKind.Sleep,"Can’t pause"));
    }
}
public partial class MainWindow
{
    private Button? _solarSleep,_solarOutput;
    private string? _sleepText;
    private TextBlock? _cancelSleepLabel;
    // Iconsax Linear uses the same 24-unit view box for both toolbar buttons.
    internal static Viewbox MusicToolGlyph(SolarKind kind, Brush ink)
    {
        var outline = new System.Windows.Shapes.Path {
            Data = Geometry.Parse(kind == SolarKind.Sleep ? OrbitMusicIcons.Timer : OrbitMusicIcons.Speaker),
            Stroke = kind == SolarKind.Sleep ? ink : null, Fill = kind == SolarKind.Sleep ? null : ink,
            StrokeThickness = kind == SolarKind.Sleep ? 1.5 : 0, StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
        return new Viewbox { Width = 18, Height = 18, IsHitTestVisible = false,
            Child = new Canvas { Width = 24, Height = 24, Children = { outline } } };
    }

    private void SolarMusicButtons(){
        if(MediaSourceButton.Parent is not StackPanel strip)return;
        Button Make(SolarKind kind,string title){
            var b=new Button{Style=(Style)FindResource("PanelGlyphButton"),Width=27,Height=26,Padding=new Thickness(0),ToolTip=title,
                Content=MusicToolGlyph(kind,UI.Brush(Look.Primary))};
            AutomationProperties.SetName(b,title);
            b.Click+=(_,_)=>SolarMenu(b);
            strip.Children.Insert(strip.Children.IndexOf(MediaSourceButton),b);
            return b;
        }
        var o=Settings.SolarExtras;
        _solarSleep??=Make(SolarKind.Sleep,"Sleep timer");
        _solarOutput??=Make(SolarKind.Output,"Audio output");
        _solarSleep.Visibility=IsMusicPage && o.Enabled && o.SleepTimer ? Visibility.Visible:Visibility.Collapsed;
        _solarOutput.Visibility=IsMusicPage && o.Enabled && o.Outputs ? Visibility.Visible:Visibility.Collapsed;
        MediaSourceButton.MaxWidth=150-(_solarSleep.Visibility==Visibility.Visible?27:0)-(_solarOutput.Visibility==Visibility.Visible?27:0);
        UpdateSleepLabel(_app.Extras?.SleepLeft);
    }
    internal void UpdateSleepLabel(string? left){
        if(LocalActive)left=Library.SleepLeft;
        if(_solarSleep==null || left==_sleepText)return;
        var toggled=(left==null)!=(_sleepText==null);
        _sleepText=left;
        if(_cancelSleepLabel!=null)_cancelSleepLabel.Text=left??"Finished";
        _solarSleep.ToolTip=left==null?"Sleep timer":"Sleep timer  ·  "+left;
        if(toggled)_solarSleep.Content=MusicToolGlyph(SolarKind.Sleep,left==null?UI.Brush(Look.Primary):SolarInk("#B19AFF"));
    }
    private void SolarMenu(Button anchor){
        if(_app.Extras is not {} hub)return;
        if(anchor.ContextMenu?.IsOpen==true){CloseSourceMenu();return;}
        var menu=new ContextMenu{Style=(Style)FindResource("MediaSourceMenu")};
        menu.SetValue(SuppressToolTipsProperty,true);
        MenuItem Row(string title,string detail,string status,Action? action,bool selected=false){
            var item=MusicChoice(title,detail,status,selected,string.Join(" · ",new[]{title,detail,status}.Where(s=>s.Length>0)));
            item.IsEnabled=action!=null;
            if(action!=null)item.Click+=(_,_)=>action();
            menu.Items.Add(item);
            return item;
        }
        if(anchor==_solarSleep){
            if(LocalActive){
                if(Library.SleepLeft is {} remaining){
                    var reset=Row("Cancel timer","",remaining,()=>Library.Sleep(""));
                    _cancelSleepLabel=(TextBlock)((Grid)reset.Header).Children[2];menu.Closed+=(_,_)=>_cancelSleepLabel=null;
                }
                foreach(int mins in new[]{1,5,10,15,20,30,45,60,90,120})Row(mins+" min","",DateTime.Now.AddMinutes(mins).ToString("HH:mm"),()=>Library.Sleep("Time",mins));
                foreach(string mode in new[]{"Track","Album","Queue"})Row("End of "+mode.ToLowerInvariant(),"","",()=>Library.Sleep(mode),Library.SleepMode==mode);
                ShowToolbarMenu(anchor,menu);return;
            }
            if(hub.SleepLeft is {} left){
                var cancel=Row("Cancel timer","",left,hub.CancelSleep);
                _cancelSleepLabel=(TextBlock)((Grid)cancel.Header).Children[2];
                menu.Closed+=(_,_)=>_cancelSleepLabel=null;
            }
            if(_mediaTrack is {} song){
                var now=DateTime.Now;
                foreach(int m in new[]{1,5,10,15,20,30,45,60,90,120}){
                    bool active=hub.SleepMinutes==m;
                    Row(m+" min","",active?"Active":now.AddMinutes(m).ToString("HH:mm"),()=>hub.StartSleep(song.Id,m),active);
                }
            }else Row("Select a player","","",null);
        }else{
            foreach(var (id,name,current) in SolarOutputs.List()){
                int split=name.IndexOf(" (",StringComparison.Ordinal);
                string device=split>0?name[..split]:name;
                string detail=split>0?name[(split+2)..].TrimEnd(')'):"";
                Row(device,detail,current?"Active":"",async ()=>{
                    if(LocalActive)Library.switchRequested=true;
                    if(!await Task.Run(()=>SolarOutputs.Select(id))) ShowMusicError("Could not switch. Check Windows sound settings.");
                    await Task.Delay(1500);if(LocalActive)Library.switchRequested=false;
                },current);
            }
            Row("Sound settings","","↗",()=>{try{Process.Start(new ProcessStartInfo("ms-settings:sound"){UseShellExecute=true});}catch{}});
        }
        ShowToolbarMenu(anchor,menu);
    }
}
internal static class SolarOutputs
{
    internal static List<(string Id,string Name,bool Active)> List(){
        List<(string,string,bool)> items=new();
        try{
            using var api=new MMDeviceEnumerator();
            using var current=api.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            var devices=api.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active);
            for(int i=0;i<devices.Count;i++){
                using var d=devices[i];
                items.Add((d.ID,d.FriendlyName,d.ID==current.ID));
            }
        }catch{}
        return items;
    }
    [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicy {
        void Mix();void Format();void Reset();void Write();void Period();void SetPeriod();void Share();void SetShare();void Property();void SetProperty();
        [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id,Role role);
    }
    internal static bool Select(string id){
        IPolicy? policy=null;
        try{
            if(!List().Any(x=>x.Id==id))return false;
            using var api=new MMDeviceEnumerator();
            using var console=api.GetDefaultAudioEndpoint(DataFlow.Render,Role.Console);
            using var media=api.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            string beforeConsole=console.ID,beforeMedia=media.ID;
            policy=(IPolicy)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"),true)!)!;
            bool changed=false,verified=false;
            try{
                if(policy.SetDefaultEndpoint(id,Role.Console)<0)return false;
                changed=true;
                if(policy.SetDefaultEndpoint(id,Role.Multimedia)<0)return false;
                using var result=api.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
                return verified=result.ID==id;
            }finally{
                if(changed && !verified){policy.SetDefaultEndpoint(beforeConsole,Role.Console);policy.SetDefaultEndpoint(beforeMedia,Role.Multimedia);}
            }
        }catch{return false;}
        finally{if(policy!=null)Marshal.ReleaseComObject(policy);}
    }
}
