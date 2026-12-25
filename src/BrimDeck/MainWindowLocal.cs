// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Threading;
using BrimDeck.Core;
using System.IO;
using Microsoft.Win32;

namespace BrimDeck;
public partial class MainWindow
{
    bool LocalActive=>_app.Local?.Selected==true;
    LocalPlayer Library=>_app.Local!;
    MusicMemory LM=>Library.M;
    string _localPage="Playing",_localKey="",_priorArt="",_localQuery="",_infoId="";
    bool _holdingSeek,_localLyrics,_localSearch,_naming;
    int _lastLine=-2;
    Action? _localTick,_localUpdate;
    List<LocalLine>? _visibleLyrics;
    string _visibleStatus="";
    bool _lastFavorite;
    int _lastQueueVersion;
    System.Windows.Media.Imaging.BitmapSource? _priorImage;
    // Reserve room for words without changing the album, title or transport geometry.
    double PlayerHeight=>Math.Clamp(DeckPages.Size(Settings,DeckPage.Music).Height,245,275);
    (double Width,double Height) MusicAwareSize(){
        var size=DeckPages.Size(Settings,CurrentPage);
        if(!IsMusicPage||!LocalActive)return size;
        return _localPage!="Playing"?(Math.Max(690,size.Width),400):
            (Math.Max(540,size.Width),_localLyrics?400:PlayerHeight+(Library.Song==null?0:DrawerHeight));
    }
    void SwitchLocal(bool enabled){
        _localPage="Playing";_localLyrics=_showNext=_showAlbums=false;
        Library.Select(enabled);
        if(IsMusicPage&&_expanded)ShowPage(DeckPage.Music,true);
    }
    internal void LocalChanged(){
        if(_holdingSeek && LocalActive){_mediaTrack=Library.Track;TickLocalUI();return;}
        if(!_musicStarted)return;
        _musicRenderKey="";
        if(LocalActive){
            var p=Library;
            bool resizeDrawers=DrawerHeight>0 && IsMusicPage && _expanded && _localPage=="Playing" &&
                Math.Abs(ContentCanvas.Height-MusicAwareSize().Height)>.5;
            bool shrink=_localLyrics&&!p.ReadingTags&&!p.HasLyrics;
            if(shrink)_localLyrics=false;
            var track=p.Track;
            if(!ReferenceEquals(_visibleLyrics,p.Lines)||p.Status!=_visibleStatus||
                (_localPage!="Playing"&&(_lastFavorite!=p.Favorite||_lastQueueVersion!=p.Revision)))_localKey="";
            if((shrink||resizeDrawers)&&IsMusicPage&&_localPage=="Playing"&&_expanded)ShowPage(DeckPage.Music,true);
            if(track!=null&&_mediaTrack?.Id=="orbit-cli-local"&&_mediaTrack.SongId==track.SongId&&_mediaTrack.State==track.State&&ReferenceEquals(_mediaCover,p.Cover)){
                _mediaTrack=track;
                if(IsMusicPage&&_expanded)RenderLocal();
                TickLocalUI();
            }else ApplyMediaUpdate(track,_media?.Tracks??[],p.Cover,false);
        }
        else if(_media!=null)MediaChanged();else ApplyMediaUpdate(null,[],null,false);
        UpdateSleepLabel(_app.Extras?.SleepLeft);
    }
    internal void TickLocalUI(){
        if(!LocalActive||!_musicStarted)return;
        if(_expanded&&IsMusicPage){
            _localTick?.Invoke();UpdateSleepLabel(null);
        }
        var s=Library.Song;
        if(!_expanded&&Library.O.CompactLyrics&&_lastLine!=Library.Index){
            _lastLine=Library.Index;
            RenderCompact();
        }
        bool show=!_expanded&&EffectiveStyle==CompactStyle.Line&&Settings.MusicIndicatorProgress&&s?.Seconds>0;
        MusicIndicator.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        if(show&&double.IsFinite(Collapsed.Surface.Width)){
            double length=Math.Max(0,Collapsed.Surface.Width)*Math.Clamp(Library.Position/s!.Seconds,0,1);
            if(_frame.Across)MusicIndicator.Height=length;else MusicIndicator.Width=length;
        }
    }
    void WireLocal(FrameworkElement element,bool art){
        element.IsHitTestVisible=true;
        if(!art){
            element.PreviewMouseWheel+=(_,e)=>{if(LocalActive&&Library.O.Quick){e.Handled=true;Library.Command(e.Delta>0?MediaCommand.Previous:MediaCommand.Next);}};
            return;
        }
        element.PreviewMouseDown+=(_,e)=>{
            if(!LocalActive||Library.Song is not {} s)return;
            var o=Library.O;
            if(e.ChangedButton==MouseButton.Left&&e.ClickCount==2&&o.CoverPlay){e.Handled=true;Library.Command(MediaCommand.PlayPause);}
            if(e.ChangedButton==MouseButton.Middle&&o.CoverHeart){e.Handled=true;Library.Heart(s.Id);}
            if(e.ChangedButton==MouseButton.Right&&o.CoverMenu){
                e.Handled=true;var menu=SongMenu(s);
                menu.PlacementTarget=element;menu.Placement=PlacementMode.Bottom;menu.IsOpen=true;
            }
        };
    }
    void LocalGo(string page){
        _localPage=page;_localKey="";_naming=false;
        if(!_expanded){ShowPage(DeckPage.Music,false);SetExpanded(true);return;}
        var size=MusicAwareSize();
        if(Math.Abs(ContentCanvas.Width-size.Width)>.5||Math.Abs(ContentCanvas.Height-size.Height)>.5)ShowPage(DeckPage.Music,true);
        RenderLocal();
    }
    void LocalRefresh(){_localKey="";if(LocalActive&&IsMusicPage&&_expanded)RenderLocal();}
    void Browse(string category,string group=""){
        LM.Category=category;LM.Group=group;_localQuery="";_localSearch=false;
        Library.Save();LocalGo("Library");
    }
    Brush LInk=>UI.Brush(Look.Primary);
    Brush LSoft=>UI.Brush(Look.Secondary);
    Brush LActive=>Look.Current.IsDark&&!Look.HighContrast?Brushes.White:LInk;
    Brush LWash=>SolarInk("#16A8A8B4");
    static StackPanel LH()=>new(){Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    static Grid LGrid(params double[] columns){
        var g=new Grid();foreach(double d in columns)g.ColumnDefinitions.Add(new(){Width=d<0?GridLength.Auto:d==0?new GridLength(1,GridUnitType.Star):new GridLength(d)});
        return g;
    }
    static void LP(Grid g,UIElement child,int col=0,int row=0){Grid.SetColumn(child,col);Grid.SetRow(child,row);g.Children.Add(child);}
    TextBlock LT(string value,double size=13,Brush? color=null,bool bold=false){
        var t=new BrowserLabel{Text=value.Replace('\n',' ').Replace('\r',' '),FontSize=size,Foreground=color??LInk,TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
        if(value.TrimStart().FirstOrDefault() is >= '\u0590' and <= '\u08ff')t.FlowDirection=FlowDirection.RightToLeft;
        return t;
    }
    Button LB(FrameworkElement child,string title,Action click,double width=0,double height=30,bool selected=false,bool dimOnPress=true){
        var b=new Button{Content=child,ToolTip=title,Height=height,Cursor=Cursors.Hand,Focusable=false,
            Background=selected?LWash:Brushes.Transparent,BorderThickness=new(0),Padding=new(0),
            HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};
        if(width>0)b.Width=width;
        var outer=new FrameworkElementFactory(typeof(SolarBorder));
        outer.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
        outer.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        var host=new FrameworkElementFactory(typeof(ContentPresenter));
        host.SetValue(HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        host.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);outer.AppendChild(host);
        b.Template=new ControlTemplate(typeof(Button)){VisualTree=outer};
        AutomationProperties.SetName(b,title);
        b.FocusVisualStyle=null;
        if (dimOnPress) {
            b.PreviewMouseLeftButtonDown+=(_,_)=>b.Opacity=.65;
            b.LostMouseCapture+=(_,_)=>b.Opacity=1;
            b.PreviewMouseLeftButtonUp+=(_,_)=>b.Opacity=1;
        }
        b.Click+=(_,_)=>click();
        return b;
    }
    Button Symbol(string name,string title,Action click,bool on=false,double width=32,double size=16){
        string? path=name switch{
            "library"=>OrbitMusicIcons.Category,
            "lyrics"=>OrbitMusicIcons.Subtitle,
            "stats"=>"M4 20V12 M10 20V4 M16 20V9 M22 20V6",
            "back"=>"M15 4L7 12 15 20","forward"=>"M9 4L17 12 9 20",
            "albumStrip"=>OrbitMusicIcons.SliderHorizontal,
            "nextCards"=>OrbitMusicIcons.MusicPlaylist,
            "close"=>"M5 5L19 19 M5 19L19 5",
            "search"=>"M17 17L22 22 M18 10.5A7.5 7.5 0 1 1 3 10.5A7.5 7.5 0 1 1 18 10.5",
            "add"=>"M4 12H20 M12 4V20","sort"=>"M3 6H21 M3 12H16 M3 18H10",
            "up"=>"M4 12L12 4 20 12 M12 4V21","down"=>"M4 12L12 20 20 12 M12 20V3",
            "more"=>"M4 12H4.4 M12 12H12.4 M20 12H20.4",
            _=>null};
        var brush=on?LActive:name is "lyrics" or "like" ? LSoft : LInk;
        FrameworkElement icon;
        if(path==null)icon=MusicVisuals.Icon(name,size,brush,Look);
        else{
            var canvas=new Canvas{Width=24,Height=24};
            canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=brush,StrokeThickness=name=="more"?4:name is "library" or "albumStrip" or "nextCards" or "lyrics"?1.55:1.9,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round});
            icon=new Viewbox{Width=size,Height=size,Child=canvas};
        }
        var result=LB(icon,title,click,width,Math.Max(29,size+9));

        return result;
    }
    Button Transport(MediaCommand cmd,bool mini=false){
        bool play=cmd==MediaCommand.PlayPause;
        string icon=play?Library.Playing?"pause":"play":cmd==MediaCommand.Next?"next":"previous";
        bool held=false;
        var b=Symbol(icon,icon,()=>{if(!held)Library.Command(cmd);},false,mini?39:play?72:62,mini?21:play?35:32);
        if(play){
            bool state=Library.Playing;
            _localUpdate+=()=>{
                if(state==Library.Playing)return;
                state=Library.Playing;string next=state?"pause":"play";
                b.Content=MusicVisuals.Icon(next,mini?21:35,LInk,Look);
                b.ToolTip=next;AutomationProperties.SetName(b,next);
            };
            return b;
        }
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(440)};
        timer.Tick+=(_,_)=>{
            if(!b.IsPressed){timer.Stop();return;}
            held=true;_holdingSeek=true;timer.Interval=TimeSpan.FromMilliseconds(175);
            Library.Seek(Library.Position+(cmd==MediaCommand.Next?5:-5));
        };
        b.PreviewMouseLeftButtonDown+=(_,_)=>{held=false;timer.Interval=TimeSpan.FromMilliseconds(440);timer.Start();};
        void EndSeek(){timer.Stop();if(held)_holdingSeek=false;}
        b.PreviewMouseLeftButtonUp+=(_,_)=>EndSeek();b.LostMouseCapture+=(_,_)=>EndSeek();b.Unloaded+=(_,_)=>EndSeek();return b;
    }
    void RenderLocal(){
        double layoutHeight=_localPage=="Playing"?PlayerHeight:ContentCanvas.Height;
        string key=$"{ContentCanvas.Width}:{layoutHeight}:{_localPage}:{LM.Song}:{Look.Generation}";
        if(key==_localKey){_localUpdate?.Invoke();return;}
        _visibleLyrics=Library.Lines;_visibleStatus=Library.Status;_lastFavorite=Library.Favorite;_lastQueueVersion=Library.Revision;
        if(_musicControls!=null)ResetExternalTransport();
        _localKey=key;_localTick=null;_localUpdate=null;_musicEqualizer=null;_musicSeek=null;
        _musicTitle?.SetScrolling(false);_musicTitle=null;
        MusicContent.Margin=new Thickness(18,6,18,14);
        if (_localPage != "Playing" || !_showAlbums || Library.Song == null) _albumRibbon = null;
        if (_localPage != "Playing" || !_showNext || Library.Song == null) _queueRibbon = null;
        // Metadata and artwork arrive separately. Keep the two ribbons in the same
        // live visual tree across both updates so their text never unloads.
        bool retain = _localPage=="Playing" && Library.Song != null && _drawerArea != null &&
            _playerGrid?.Parent == MusicContent && _playerTheme == Look.Generation;
        if (!retain) {
            ReleaseDrawerHost();
            MusicContent.Children.Clear();
        }
        var body=_localPage=="Playing"?NowLocal():LocalBrowser();
        body.SnapsToDevicePixels=true;
        TextOptions.SetTextFormattingMode(body,TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(body,TextRenderingMode.Grayscale);
        if (!retain) MusicContent.Children.Add(body);
        _localTick?.Invoke();
    }
    FrameworkElement NowLocal(){
        var p=Library;
        // Toolbar, outer margins and transport have fixed heights. Only the bottom slot changes.
        var root=_playerGrid ??= new Grid { VerticalAlignment=VerticalAlignment.Top, ClipToBounds=true };
        _playerTheme = Look.Generation;
        for (int i = root.Children.Count - 1; i >= 0; --i)
            if (root.Children[i] != _drawerArea) root.Children.RemoveAt(i);
        root.RowDefinitions.Clear();
        root.RowDefinitions.Add(new(){Height=new GridLength(PlayerHeight-40-20-44)});
        root.RowDefinitions.Add(new(){Height=new GridLength(44)});
        root.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var song=p.Song;
        if(song==null){
            var empty=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var label=LT(p.Status!=""?p.Status:"Choose a music folder",17,LInk,true);label.HorizontalAlignment=HorizontalAlignment.Center;empty.Children.Add(label);
            empty.Children.Add(LB(LT("Add folder",14,LActive,true),"Add folder",AddLocalFolder,128,35,true));LP(root,empty);return root;
        }
        double size=Math.Clamp(PlayerHeight-132,100,175);
        var head=LGrid(size+19,0);
        bool changing=_priorArt!=song.Id;
        var cover=MusicVisuals.Cover(p.Cover??_priorImage,size,size*.195,true,Look,changing?_priorImage:null);
        if(p.Cover!=null){_priorImage=p.Cover;_priorArt=song.Id;}
        cover.HorizontalAlignment=HorizontalAlignment.Left;
        if(changing&&Animates&&cover.Tag is UIElement img)
            img.BeginAnimation(OpacityProperty,new DoubleAnimation(.1,1,TimeSpan.FromMilliseconds(240)));
        cover.Cursor=Cursors.Hand;cover.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;Browse("Albums",song.AlbumKey);};
        LP(head,cover);
        var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var title=LGrid(0,-1,-1);
        var heading=new MusicMarquee{Text=song.Title.Replace('\r',' ').Replace('\n',' '),FontSize=20,Foreground=LInk,
            CenterWhenFits=false,FontWeight=FontWeights.SemiBold,Height=30,EdgeWidth=12,ClipToBounds=true,InkFade=true};
        _musicTitle=heading;
        ShowCutText(heading,song.Title);heading.Loaded+=(_,_)=>UpdateLyricScrolling();
        LP(title,heading);
        _musicEqualizer=new MusicEqualizer{Bars=Settings.MusicEqualizerBars,Width=27,Height=18,Color=EqualizerColor,Margin=new(6,0,10,0)};
        LP(title,_musicEqualizer,1);
        var heart=Symbol(p.Favorite?"liked":"like","Favorite",()=>p.Heart(song.Id),p.Favorite,30,19);
        bool liked=p.Favorite;
        _localUpdate+=()=>{if(liked!=p.Favorite){liked=p.Favorite;heart.Content=MusicVisuals.Icon(liked?"liked":"like",19,liked?LActive:LSoft,Look);}};
        LP(title,heart,2);
        cover.PreviewMouseRightButtonDown+=(_,e)=>{
            e.Handled=true;
            var menu=SongMenu(song);
            ShowToolbarMenu(heart,menu);
        };
        cover.PreviewMouseRightButtonUp+=(_,e)=>e.Handled=true;
        details.Children.Add(title);
        if (!string.IsNullOrWhiteSpace(song.Artist))
        {
            var artist = LB(LT(song.Artist, 14, LSoft), song.Artist,
                () => Browse("Artists", song.Artists.FirstOrDefault() ?? song.Artist), 0, 20);
            artist.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            details.Children.Add(artist);
        }
        details.Children.Add(LocalTimeline(song));
        LP(head,details,1);LP(root,head);
        var strip=LGrid(0,-1,0);
        var left=LH();left.Children.Add(Symbol("library","Library",()=>LocalGo("Library"),false,35,18));
        MusicDrawers(root,left);
        if(p.HasLyrics){
            var words=LyricPanel();
            LP(root,words,0,2);
            var toggle=Symbol("lyrics","Lyrics",()=>{
                _localLyrics=!_localLyrics;
                if(_localLyrics)_showNext=_showAlbums=false;
                ShowPage(DeckPage.Music,true);
                _localUpdate?.Invoke();
            },_localLyrics,35,18);
            left.Children.Add(toggle);
            bool? previous=null;
            void UpdateWords(){
                bool visible=_localLyrics;
                // The rest of the view keeps the exact same available height on both sides of the transition.
                if (visible) words.Height = Math.Max(0, ContentCanvas.Height - PlayerHeight);
                if (previous == visible) return;
                RevealMusicPane(words, visible, previous.HasValue);
                previous = visible;
                if(toggle.Content is Viewbox {Child:Canvas glyph} && glyph.Children[0] is System.Windows.Shapes.Path path)
                    path.Stroke=visible?LActive:LSoft;
            }
            UpdateWords();_localUpdate+=UpdateWords;
        }
        LP(strip,left);
        var controls=LH();foreach(var cmd in new[]{MediaCommand.Previous,MediaCommand.PlayPause,MediaCommand.Next})controls.Children.Add(Transport(cmd));
        LP(strip,controls,1);
        var right=LH();right.HorizontalAlignment=HorizontalAlignment.Right;
        if(p.Status!=""){var warn=LT(p.Status,11,LSoft);warn.MaxWidth=78;warn.ToolTip=p.Status;right.Children.Add(warn);}

        right.Children.Add(LocalMode(false));right.Children.Add(LocalMode(true));LP(strip,right,2);LP(root,strip,0,1);

        return root;
    }
    Button LocalMode(bool repeat){
        var slot=new SolarBorder{CornerRadius=new(8),Width=30,Height=26};
        var b=LB(slot,repeat?"Repeat":"Shuffle",()=>Library.Command(repeat?MediaCommand.Repeat:MediaCommand.Shuffle),36,32);
        int last=-1;
        void Sync(){
            int state=repeat?(int)LM.Repeat:LM.Shuffle?1:0;
            if(state==last)return;
            last=state;
            bool on=state!=0;
            var canvas=new Canvas{Width=24,Height=24};
            Brush ink=LSoft;
            if(on)ink=Look.HighContrast?SystemColors.HighlightTextBrush:SolarInk("#1E1E22");
            string data=!repeat ? OrbitMusicIcons.Shuffle :
                LM.Repeat==MediaRepeat.Track ? OrbitMusicIcons.RepeateOne : OrbitMusicIcons.RepeateMusic;
            canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(data),StrokeThickness=1.6,Stroke=ink,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round});
            slot.Child=new Viewbox{Width=18,Height=18,Child=canvas};
            slot.Background=on?(Look.HighContrast?SystemColors.HighlightBrush:SolarInk("#F0F0F2")):Brushes.Transparent;
            string label=repeat?"Repeat · "+LM.Repeat:"Shuffle · "+(on?"On":"Off");
            AutomationProperties.SetName(b,label);b.ToolTip=label;
        }
        Sync();_localUpdate+=Sync;return b;
    }
    Grid LocalTimeline(LocalSong s){
        var g=new Grid{Height=38,Margin=new(0,3,7,0)};
        var before=LT("0:00",11,LSoft);var after=LT("",11,LSoft);
        before.VerticalAlignment=after.VerticalAlignment=VerticalAlignment.Bottom;
        before.HorizontalAlignment=HorizontalAlignment.Left;after.HorizontalAlignment=HorizontalAlignment.Right;
        LP(g,before);LP(g,after);
        var rail=new Grid{Background=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Top,Cursor=Cursors.Hand,Height=23};
        var track=new Grid{Height=5.5,VerticalAlignment=VerticalAlignment.Center,ClipToBounds=true};
        var fill=new Border{CornerRadius=new(1.7),HorizontalAlignment=HorizontalAlignment.Left,Background=LInk};
        LP(track,new Border{Background=SolarInk("#489A9AA2"),CornerRadius=new(1.7)});
        LP(track,fill);LP(rail,track);LP(g,rail);
        double value=0;
        void Paint(double seconds,bool smooth=false){
            double old=value;
            value=Math.Clamp(seconds,0,s.Seconds);
            before.Text=LocalCatalog.Time(Math.Floor(value));after.Text="−"+LocalCatalog.Time(Math.Ceiling(s.Seconds-value));
            double width=s.Seconds>0?rail.ActualWidth*value/s.Seconds:0;
            if(smooth&&Animates&&Library.Playing&&value>old&&value-old<.6)
                fill.BeginAnimation(WidthProperty,new DoubleAnimation(fill.ActualWidth,width,TimeSpan.FromMilliseconds(155)){FillBehavior=FillBehavior.Stop});
            else fill.BeginAnimation(WidthProperty,null);
            fill.Width=width;
        }
        void ThicknessForPointer(){
            double target=rail.IsMouseCaptured?10:rail.IsMouseOver?7:5.5;
            if(Animates)track.BeginAnimation(HeightProperty,new DoubleAnimation(track.ActualHeight,target,TimeSpan.FromMilliseconds(155)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
            track.Height=target;
        }
        void Drag(MouseEventArgs e)=>Paint(s.Seconds*e.GetPosition(rail).X/Math.Max(1,rail.ActualWidth));
        rail.MouseLeftButtonDown+=(_,e)=>{e.Handled=true;rail.CaptureMouse();ThicknessForPointer();Drag(e);};
        rail.MouseMove+=(_,e)=>{if(rail.IsMouseCaptured)Drag(e);};
        rail.MouseLeftButtonUp+=(_,e)=>{if(rail.IsMouseCaptured){e.Handled=true;Drag(e);rail.ReleaseMouseCapture();if(LM.Song==s.Id)Library.Seek(value);}};
        rail.MouseEnter+=(_,_)=>ThicknessForPointer();rail.MouseLeave+=(_,_)=>ThicknessForPointer();
        rail.LostMouseCapture+=(_,_)=>ThicknessForPointer();
        rail.SizeChanged+=(_,_)=>Paint(Library.Position);
        _localTick+=()=>{if(!rail.IsMouseCaptured&&Math.Abs(value-Library.Position)>.008)Paint(Library.Position,true);};
        return g;
    }
    // The animation clock advances independently of the player's coarse position ticks.
    internal sealed class LyricViewport : ScrollViewer
    {
        private static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
            "Position", typeof(double), typeof(LyricViewport), new PropertyMetadata(0d,
                (owner, args) => ((LyricViewport)owner).ScrollToVerticalOffset((double)args.NewValue)));
        private double _goal = double.NaN;
        private long _manualUntil;
        internal LyricViewport()
        {
            VerticalAlignment = VerticalAlignment.Top;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            Background = Brushes.Transparent;
            NoticeFade.Edges(this, 26);
            PreviewMouseWheel += (_, e) => {
                if (e.Delta == 0) return;
                _manualUntil = Environment.TickCount64 + 4000;
                // Release the synced line once. Subsequent wheel steps build on the
                // current glide rather than snapping back to the last player tick.
                if (!double.IsNaN(_goal)) {
                    _goal = double.NaN;
                    SetValue(PositionProperty, VerticalOffset);
                    BeginAnimation(PositionProperty, null);
                }
                if (ScrollableHeight < 1) e.Handled = true;
            };
            _ = new WheelGlide(this, 44, fullRate: true);
        }

        internal void Follow(double target, bool animate)
        {
            if (ViewportHeight <= 0 || Environment.TickCount64 < _manualUntil) return;
            target = Math.Clamp(target, 0, ScrollableHeight);
            if (Math.Abs(target - _goal) < .25) return;
            double start = VerticalOffset;
            _goal = target;
            SetValue(PositionProperty, target);
            if (!animate || Math.Abs(target - start) < 1)
            {
                BeginAnimation(PositionProperty, null);
                ScrollToVerticalOffset(target);
                return;
            }
            // Keep a seek across many verses short, even in a long LRC file.
            double distance = Math.Min(ViewportHeight * .85, Math.Abs(target - start));
            start = target + Math.Sign(start - target) * distance;
            BeginAnimation(PositionProperty, new DoubleAnimation(start, target, TimeSpan.FromMilliseconds(440)) {
                EasingFunction = LyricSlideEase, FillBehavior = FillBehavior.Stop
            });
        }
    }

    FrameworkElement LyricPanel(){
        var lines=Library.Lines;var stack=new StackPanel{Margin=new(12,10,12,16)};
        var view=new LyricViewport{Content=stack};
        var labels=new List<TextBlock>();
        const double muted = .56;
        foreach(var line in lines){
            var t=new TextBlock { Text=line.Text, FontFamily=PlannerType.Face, FontSize=18.5,
                FontWeight=FontWeights.Medium, Foreground=LInk, Opacity=line.At<0?1:muted,
                FlowDirection=FlowDirection.RightToLeft, TextAlignment=TextAlignment.Left,
                HorizontalAlignment=HorizontalAlignment.Stretch, TextWrapping=TextWrapping.Wrap, Margin=new(0,6,0,6) };
            PlannerType.Smooth(t);
            if(line.At>=0){t.Cursor=Cursors.Hand;t.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;Library.Seek(line.At);};}
            labels.Add(t);stack.Children.Add(t);
        }
        int last=-1;
        void Emphasize(int i, double to){
            var t=labels[i];
            double from=t.Opacity;
            t.Opacity=to;
            t.BeginAnimation(OpacityProperty, Animates && t.IsLoaded
                ? new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(305)) {
                    EasingFunction=LyricFadeEase,FillBehavior=FillBehavior.Stop } : null);
        }
        _localTick+=()=>{
            if(!_localLyrics||!ReferenceEquals(lines,Library.Lines))return;
            int at=Library.Index;
            if(at!=last){
                if(last>=0)Emphasize(last,muted);
                if(at>=0)Emphasize(at,1);
                last=at;
            }
            if(at>=0&&view.IsLoaded)
                view.Follow(labels[at].TranslatePoint(new Point(),stack).Y-view.ViewportHeight*.32, Animates);
        };
        return view;
    }
    void AddLocalFolder(){
        var pick=new OpenFolderDialog{Multiselect=true};
        if(pick.ShowDialog(this)!=true)return;
        foreach(var path in pick.FolderNames)if(!Library.O.Folders.Contains(path,StringComparer.OrdinalIgnoreCase))Library.O.Folders.Add(path);
        Library.OptionsChanged(true);
    }
}
