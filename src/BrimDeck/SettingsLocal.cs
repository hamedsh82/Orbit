// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BrimDeck;
public sealed partial class SettingsWindow
{
    void LocalSettings(){
        if(_app.Local is not {} p)return;
        var o=p.O;
        SectionTitle("Local Library");
        var paths=new StackPanel{Margin=new Thickness(14,8,14,8)};
        Button Btn(string label,Action action){
            var b=new Button{Content=label,MinWidth=60,Padding=new Thickness(10,4,10,4),Margin=new Thickness(3)};
            b.Click+=(_,_)=>action();return b;
        }
        void Refresh(){
            paths.Children.Clear();
            foreach(string folder in o.Folders.ToArray()){
                var row=new DockPanel();
                var remove=Btn("Remove",()=>{o.Folders.Remove(folder);p.OptionsChanged(true);Refresh();});
                DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
                row.Children.Add(new TextBlock{Text=folder,ToolTip=folder,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
                paths.Children.Add(row);
            }
            var add=new StackPanel{Orientation=Orientation.Horizontal};
            add.Children.Add(Btn("+ Add folders",()=>{
                var picker=new OpenFolderDialog{Multiselect=true,Title="Choose music folders"};
                if(picker.ShowDialog(this)!=true)return;
                foreach(var f in picker.FolderNames)if(!o.Folders.Contains(f,StringComparer.OrdinalIgnoreCase))o.Folders.Add(f);
                p.OptionsChanged(true);Refresh();
            }));
            add.Children.Add(Btn("Rescan",p.Scan));
            var status=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)};
            var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
            void Update()=>status.Text=p.Songs.Count+" songs   "+p.Status;
            timer.Tick+=(_,_)=>Update();status.Loaded+=(_,_)=>timer.Start();status.Unloaded+=(_,_)=>timer.Stop();Update();
            add.Children.Add(status);paths.Children.Add(add);
        }
        Refresh();
        FrameworkElement Flag(string title,bool initial,Action<bool> apply,bool scan=false)=>Toggle(title,initial,v=>{apply(v);p.OptionsChanged(scan);});
        Group(Flag("Enable Local Music",o.Enabled,v=>o.Enabled=v,true),paths,
            Flag("Include subfolders",o.Recursive,v=>o.Recursive=v,true),
            Flag("Detect changes automatically",o.Watch,v=>o.Watch=v),
            Flag("Check for changes at startup",o.ScanStartup,v=>o.ScanStartup=v),
            Flag("Hide identical audio files",o.Dedupe,v=>o.Dedupe=v,true),
            Flag("Ignore clips under 30 seconds",o.SkipShort,v=>o.SkipShort=v,true));
        SectionTitle("Local playback");
        Group(Flag("Remember playback source",o.RememberSource,v=>o.RememberSource=v),
            Flag("Remember last song",o.RememberSong,v=>o.RememberSong=v),
            Flag("Remember position",o.RememberPosition,v=>o.RememberPosition=v),
            Flag("Remember queue",o.RememberQueue,v=>o.RememberQueue=v),
            Flag("Play automatically at startup",o.AutoPlay,v=>o.AutoPlay=v),
            Flag("Smart shuffle",o.Smart,v=>o.Smart=v),
            Flag("Gapless playback",o.Gapless,v=>o.Gapless=v),
            SliderRow("Crossfade",o.Fade,0,12,1,"s",v=>{o.Fade=(int)v;p.OptionsChanged();}),
            Flag("Normalize loudness",o.Normalize,v=>o.Normalize=v),
            Flag("Fade out before sleep",o.SleepFade,v=>o.SleepFade=v),
            Flag("Pause on headphone disconnect",o.Unplug,v=>o.Unplug=v),
            Flag("Resume when headphones reconnect",o.Reconnect,v=>o.Reconnect=v),
            MusicChoice("When another player starts",o.Focus,[(1,"Pause"),(2,"Lower to 20%"),(0,"Keep playing")],v=>{o.Focus=v;p.OptionsChanged();}));
        SectionTitle("Local Music & island");
        Group(Flag("Track, play/pause and favorite alerts",o.Announce,v=>o.Announce=v),
            Flag("Show synced lyrics when collapsed",o.CompactLyrics,v=>o.CompactLyrics=v),
            Flag("Double-click cover to play or pause",o.CoverPlay,v=>o.CoverPlay=v),
            Flag("Middle-click cover to favorite",o.CoverHeart,v=>o.CoverHeart=v),
            Flag("Right-click cover for song menu",o.CoverMenu,v=>o.CoverMenu=v),
            Flag("Scroll equalizer to skip",o.Quick,v=>o.Quick=v),
            Flag("Keep local listening statistics",o.Stats,v=>o.Stats=v));
    }
}
