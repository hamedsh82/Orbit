// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras — read only OS signals. No screen pixels, audio samples or clipboard payloads.
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using BrimDeck.Core;
using Microsoft.Win32;
using NAudio.CoreAudioApi;

namespace BrimDeck;
internal sealed partial class SolarHub
{
    private long privacyNext,clockNext,endpointNext;
    private SolarCamera? sensor;
    private bool privacyBusy,clockBusy,audioBusy;
    private CancellationTokenSource? brightness;
    private readonly AudioProbe sound=new();
    private void ConfigureSources(SolarOptions o,SolarOptions? old)
    {
        endpointNext=0;
        if(!o.Enabled || !o.Camera){sensor?.Dispose();sensor=null;}
        else if(sensor==null){sensor=new();sensor.Start();}
        if(old==null || old.Enabled!=o.Enabled || old.Brightness!=o.Brightness)
        {
            brightness?.Cancel();brightness?.Dispose();brightness=null;
            if(o.Enabled && o.Brightness)
            {
                brightness=new();
                var token=brightness.Token;
                _=Task.Run(()=>WatchLight(token));
            }
        }
        if(!o.Enabled || (!o.Volume && !o.Mute)) _=Task.Run(sound.Close);
    }
    private void StopWorkers()
    {
        sensor?.Dispose(); sensor=null;
        brightness?.Cancel();brightness?.Dispose();brightness=null;
        _=Task.Run(sound.Close);
    }
    private async Task WatchLight(CancellationToken token)
    {
        try
        {
            using var watcher=new ManagementEventWatcher(new ManagementScope(@"\\.\root\WMI"),
                new WqlEventQuery("SELECT * FROM WmiMonitorBrightnessEvent"));
            watcher.EventArrived+=(_,args)=>{
                if(token.IsCancellationRequested)return;
                try{
                    int level=Convert.ToInt32(args.NewEvent["Brightness"]);
                    app.Dispatcher.BeginInvoke(()=>{if(!token.IsCancellationRequested && Visible && Opt.Brightness) Alert(new(SolarKind.Light,level+"%",level));});
                }catch{}
            };
            watcher.Start();
            if(token.IsCancellationRequested)return;
            var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stop=token.Register(()=>done.TrySetResult());
            await done.Task.ConfigureAwait(false);
            watcher.Stop();
        }catch(Exception) {  }
    }
    private async void DriveArrived(int mask)
    {
        for(int i=0;i<26;i++)
        {
            if((mask&(1<<i))==0)continue;
            var root=(char)('A'+i)+@":\";
            for(int retry=0;retry<5 && Running && Opt.Usb;retry++)
            {
                await Task.Delay(retry==0?250:700);
                var result=await Task.Run(()=>{
                    try{
                        var drive=new DriveInfo(root);
                        if(drive.DriveType!=DriveType.Removable || !drive.IsReady)return null;
                        string name=string.IsNullOrWhiteSpace(drive.VolumeLabel)?root[..2]:Short(drive.VolumeLabel,12);
                        double size=drive.AvailableFreeSpace/1048576d;
                        return name+"  ·  "+(size<1024?$"{size:0} MB":$"{size/1024:0.#} GB")+" free";
                    }catch{return null;}
                });
                if(result!=null){if(Opt.Usb)Alert(new(SolarKind.Usb,result));break;}
            }
        }
    }
    private void SourcesTick(SolarOptions o)
    {
        if ((o.Volume || o.Mute) && !audioBusy)Audio();
        if ((o.Camera || o.Microphone) && !privacyBusy && Now>=privacyNext)Privacy(o);
        if((o.ClockTimer || o.Stopwatch) && !clockBusy && Now>=clockNext)ReadClock();
    }
    // Cache endpoints between samples. Device identity changes establish a new baseline.
    private sealed class AudioProbe
    {
        private MMDeviceEnumerator? list;
        private MMDevice? output,input;
        private int? before;
        private bool? muted;
        private readonly object gate=new();
        public void Close(){lock(gate){try{output?.Dispose();input?.Dispose();list?.Dispose();}catch{}output=input=null;list=null;before=null;muted=null;}}
        public (int? level,bool? muted) Read(bool renew,bool volume,bool mic)
        {
            lock(gate)
            {
                int? level=null;bool? mute=null;
                try
                {
                    list??=new MMDeviceEnumerator();
                    void Sync(ref MMDevice? d,DataFlow flow,bool enabled)
                    {
                        if(!enabled){d?.Dispose();d=null;return;}
                        if(!renew)return;
                        try{
                            var next=list.GetDefaultAudioEndpoint(flow,Role.Multimedia);
                            if(d?.ID==next.ID){next.Dispose();return;}
                            d?.Dispose();d=next;
                            if(flow==DataFlow.Render)before=null;else muted=null;
                        }catch{d?.Dispose();d=null;}
                    }
                    Sync(ref output,DataFlow.Render,volume);
                    Sync(ref input,DataFlow.Capture,mic);
                    if(output!=null)
                    {
                        var v=output.AudioEndpointVolume;
                        int n=v.Mute?0:(int)Math.Round(v.MasterVolumeLevelScalar*100);
                        if(before.HasValue && before!=n)level=n;
                        before=n;
                    }
                    if(input!=null)
                    {
                        bool n=input.AudioEndpointVolume.Mute;
                        if(muted.HasValue && muted!=n)mute=n;
                        muted=n;
                    }
                }catch{Close();}
                return (level,mute);
            }
        }
    }
    private async void Audio()
    {
        audioBusy=true;
        var o=Opt;
        bool renew=Now>=endpointNext;
        if(renew)endpointNext=Now+3000;
        try{
            var result=await Task.Run(()=>sound.Read(renew,o.Volume,o.Mute));
            if(!Running){sound.Close();return;}
            if(result.level is int v && Opt.Volume)Alert(new(SolarKind.Volume,v+"%",v));
            if(result.muted is bool mute && Opt.Mute)Alert(new(SolarKind.Mute,mute?"Mic muted":"Mic live",mute?0:100));
        }finally{audioBusy=false;}
    }
    private static bool InUse(string capability)
    {
        // Windows capability access timestamps only. No app identifiers retained.
        static bool Active(RegistryKey? k)=>k?.GetValue("LastUsedTimeStart") is long started && started>0
            && (k.GetValue("LastUsedTimeStop") is not long stopped || stopped==0 || stopped<started);
        try{
            using var root=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\"+capability);
            if(root==null)return false;
            foreach(string name in root.GetSubKeyNames())
            {
                using var key=root.OpenSubKey(name);
                if(Active(key))return true;
                if(name!="NonPackaged" || key==null)continue;
                foreach(string child in key.GetSubKeyNames()){using var entry=key.OpenSubKey(child);if(Active(entry))return true;}
            }
        }catch{}
        return false;
    }
    private async void Privacy(SolarOptions o)
    {
        privacyBusy=true;privacyNext=Now+750;
        try{
            var camera=sensor?.Active;
            var state=await Task.Run(()=>(o.Camera && (camera ?? InUse("webcam")),o.Microphone && (SolarCamera.MicActive() || InUse("microphone"))));
            if(!Visible)return;
            int prev=SolarOptions.Privacy(cam,mic);
            cam=Opt.Camera && state.Item1;mic=Opt.Microphone && state.Item2;
            int live=SolarOptions.Privacy(cam,mic);
            if(live!=prev){
                idle=false;
                if(live>0) Alert(live==2?new(SolarKind.Camera,"Camera on"):new(SolarKind.Mic,"Mic in use"));
                else if(flash?.Kind is SolarKind.Camera or SolarKind.Mic)flash=null;
            }
        }finally{privacyBusy=false;}
    }
    private SolarCard? clockCard;
    private async void ReadClock(){
        clockBusy=true;clockNext=Now+900;
        try {
            var opt=Opt;
            var result=await Task.Run(()=>SolarClock.Read(opt));
            if(Visible && opt==Opt && result!=clockCard){clockCard=result;idle=false;Render();}
        }finally{clockBusy=false;}
    }
}
