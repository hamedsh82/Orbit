// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using Windows.Media;
using BrimDeck.Core;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using Windows.Media.Playback;
namespace BrimDeck;
internal sealed partial class LocalPlayer : IMMNotificationClient
{
    bool duck,held,external;
    string? reconnect,endpoint;
    MMDeviceEnumerator? devices;
    bool External()=>app.Media?.Tracks.Any(t=>t.State==MediaState.Playing&&t.Source!="Local Music"&&!t.Source.Contains("Orbit",StringComparison.OrdinalIgnoreCase))==true;
    void Focus(){
        bool any=External();
        if(O.Focus==1&&any&&!external&&Playing){held=true;Pause(true);}
        duck=O.Focus==2&&any;external=any;
        if(held&&(!any||O.Focus!=1)){held=false;if(reconnect==null)Play(true);}
    }
    void Device(){
        if(devices==null){devices=new();devices.RegisterEndpointNotificationCallback(this);}
        using var d=devices.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
        endpoint=d.ID;
    }
    internal bool switchRequested;
    void Changed(string? id,bool removed){
        if(closed||!Selected||removed&&id!=endpoint||!removed&&id==endpoint)return;
        if(removed&&O.Unplug)mix.Running=false;
        app.Dispatcher.InvokeAsync(()=>{
            if(closed||!Selected||removed&&id!=endpoint||!removed&&id==endpoint)return;
            bool resume=Playing;
            bool lost=removed||id==null;
            if(!lost&&devices!=null&&endpoint!=null){
                try{using var before=devices.GetDevice(endpoint);lost=before.State!=DeviceState.Active;}catch{lost=true;}
            }
            if(resume&&O.Unplug&&!switchRequested&&endpoint!=null){
                bool headset=false;
                try{using var old=devices?.GetDevice(endpoint);headset=old!=null&&System.Text.RegularExpressions.Regex.IsMatch(old.FriendlyName,"headphone|headset|earbud|bluetooth|airpod|hands.free",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}catch{}
                if(lost||headset){reconnect=endpoint;resume=false;held=false;}
            }
            switchRequested=false;
            StopOutput();endpoint=removed?null:id;
            if(!removed&&id!=null&&reconnect==id&&O.Reconnect&&!External()){resume=true;reconnect=null;}
            if(resume&&!removed&&id!=null)Play(true);
            else {Save();Notify();}
        });
    }
    public void OnDefaultDeviceChanged(DataFlow flow,Role role,string id){if(flow==DataFlow.Render&&role==Role.Multimedia)Changed(id,false);}
    public void OnDeviceStateChanged(string id,DeviceState state){if(state!=DeviceState.Active)Changed(id,true);}
    public void OnDeviceRemoved(string id)=>Changed(id,true);
    public void OnDeviceAdded(string id){}
    public void OnPropertyValueChanged(string id,PropertyKey key){}
    MediaPlayer? bridge;
    SystemMediaTransportControls? controls;
    string published="";
    void SyncWindows(){
        if(!Selected||Song is not {} song){CloseWindows();return;}
        try{
            if(bridge==null){
                bridge=new MediaPlayer();bridge.CommandManager.IsEnabled=false;
                controls=bridge.SystemMediaTransportControls;
                controls.IsPlayEnabled=controls.IsPauseEnabled=controls.IsPreviousEnabled=controls.IsNextEnabled=controls.IsEnabled=true;
                controls.ButtonPressed+=Button;
                controls.PlaybackPositionChangeRequested+=PositionRequested;
            }
            if(controls==null)return;
            if(published!=song.Id){
                var info=controls.DisplayUpdater;info.Type=MediaPlaybackType.Music;
                info.MusicProperties.Title=song.Title;info.MusicProperties.Artist=song.Artist;info.MusicProperties.AlbumTitle=song.Album;
                info.Update();published=song.Id;
            }
            controls.PlaybackStatus=Playing?MediaPlaybackStatus.Playing:MediaPlaybackStatus.Paused;Timeline();
        }catch{}
    }
    void Timeline(){
        if(controls==null||Song==null)return;
        try{
            var end=TimeSpan.FromSeconds(Song.Seconds);
            controls.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties{StartTime=TimeSpan.Zero,MinSeekTime=TimeSpan.Zero,MaxSeekTime=end,EndTime=end,Position=TimeSpan.FromSeconds(Math.Min(Song.Seconds,Position))});
        }catch{}
    }
    void PositionRequested(SystemMediaTransportControls source, PlaybackPositionChangeRequestedEventArgs args){
        var at=args.RequestedPlaybackPosition.TotalSeconds;app.Dispatcher.InvokeAsync(()=>{if(!closed&&Selected)Seek(at);});
    }
    void Button(SystemMediaTransportControls source,SystemMediaTransportControlsButtonPressedEventArgs args){
        var key=args.Button;
        app.Dispatcher.InvokeAsync(()=>{
            if(closed||!Selected)return;
            switch(key){
                case SystemMediaTransportControlsButton.Play: Play();break;
                case SystemMediaTransportControlsButton.Pause: case SystemMediaTransportControlsButton.Stop:Pause();break;
                case SystemMediaTransportControlsButton.Previous:Command(MediaCommand.Previous);break;
                case SystemMediaTransportControlsButton.Next:Command(MediaCommand.Next);break;
                case SystemMediaTransportControlsButton.FastForward:Seek(Position+10);break;
                case SystemMediaTransportControlsButton.Rewind:Seek(Position-10);break;
            }
        });
    }
    void CloseWindows(){
        try{
            if(controls!=null){controls.IsEnabled=false;controls.ButtonPressed-=Button;controls.PlaybackPositionChangeRequested-=PositionRequested;controls.DisplayUpdater.ClearAll();}
            bridge?.Dispose();
        }catch{}
        bridge=null;controls=null;published="";
    }
}
