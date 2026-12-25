// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using BrimDeck.Core;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BrimDeck;
internal sealed record LocalRow(Func<FrameworkElement> Create);
public sealed class SongHost:Decorator
{
    public SongHost(){DataContextChanged+=(_,e)=>Child=e.NewValue is LocalRow r?r.Create():null;}
}
public partial class MainWindow
{
    static readonly string[] Sections=["Songs","Artists","Albums","Favorites","Playlists"];
    static readonly string[] AdditionalSections=["Recently Added","Recently Played","Folders","Genres","Smart Mixes"];
    static readonly string[] SortFields=["Album order","Title","Artist","Album","Release date","Date added","Duration","Play count","Last played"];
    static readonly string[] SmartLists=["On Repeat","Made for Today","Rediscover","Fresh Finds","All-Time Favorites","Never Played"];
    bool IsQueue=>_localPage=="Queue";
    bool InPlaylist=>_localPage=="Library"&&LM.Category=="Playlists"&&LM.Lists.ContainsKey(LM.Group);
    readonly System.Globalization.PersianCalendar _persian=new();
    bool _renaming;
    string _browserStatus="";
    ContextMenu LMenu(){
        var menu=new ContextMenu{Style=(Style)FindResource("MediaSourceMenu")};
        menu.SetValue(SuppressToolTipsProperty,true);return menu;
    }
    void Item(ContextMenu menu,string label,Action action,bool selected=false,string hint=""){
        var item=MusicChoice(label,"",hint,selected,label);
        item.Click+=(_,_)=>action();menu.Items.Add(item);
    }
    Button MenuButton(string name,string title,Func<ContextMenu> make){
        Button? b=null;b=Symbol(name,title,()=>{
            var menu=make();ShowToolbarMenu(b!,menu);
            menu.MaxHeight=Math.Max(130,ContentCanvas.Height-85);
            if(b!.TranslatePoint(new Point(),ExpandedContent).Y>ContentCanvas.Height*.55)menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Top;
        });
        return b;
    }
    Button SongOptions(LocalSong song,int index=-1)=>MenuButton("more","Song options",()=>SongMenu(song,index));
    ContextMenu SongMenu(LocalSong song,int index=-1){
        var m=LMenu();var id=song.Id;
        Item(m,"Play now",()=>{Library.Enqueue(id,true);Library.Command(MediaCommand.Next);});
        Item(m,"Play next",()=>Library.Enqueue(id,true));Item(m,"Play last",()=>Library.Enqueue(id,false));
        Item(m,LM.Favorites.Contains(id)?"Unfavorite":"Add to Favorites",()=>Library.Heart(id));
        Item(m,"Add to Playlist",()=>{_infoId=id;LocalGo("Add to Playlist");});
        Item(m,"Go to Artist",()=>Browse("Artists",song.Artists.FirstOrDefault()??song.Artist));
        Item(m,"Go to Album",()=>Browse("Albums",song.AlbumKey));
        Item(m,"Show in Explorer",()=>{try{System.Diagnostics.Process.Start("explorer.exe","/select,\""+song.File+"\"");}catch{}});
        Item(m,"Song Info",()=>{_infoId=id;LocalGo("Song Info");});
        if(index>=0&&(InPlaylist||IsQueue)){
            Item(m,"Remove",()=>{
                var list=IsQueue?LM.Queue:LM.Lists[LM.Group];if(index>=list.Count||list[index]!=id)return;
                if(IsQueue)Library.Remove(index);else{list.RemoveAt(index);Library.Save();LocalRefresh();}
            });
        }
        return m;
    }
    IEnumerable<LocalSong> LocalResults(){
        var all=Library.Songs;
        IEnumerable<LocalSong> Resolve(IEnumerable<string> ids)=>ids.Select(id=>Library.ById.GetValueOrDefault(id)).OfType<LocalSong>();
        if(IsQueue)return Resolve(LM.Queue);
        string group=LM.Group;
        if(InPlaylist)return Resolve(LM.Lists[group]);
        if(LM.Category=="Recently Played")return Resolve(LM.History);
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int Plays(LocalSong s)=>LM.Stats.GetValueOrDefault(s.Id)?.Plays??0;
        long Last(LocalSong s)=>LM.Stats.GetValueOrDefault(s.Id)?.Last??0;
        if(LM.Category=="Smart Mixes"&&group!=""){
            var recent=Period(DateTime.Today.AddDays(-13));
            return group switch{
                "On Repeat"=>all.Where(s=>recent.GetValueOrDefault(s.Id)?.Plays>0).OrderByDescending(s=>recent[s.Id].Plays).Take(40),
                "Made for Today"=>all.OrderBy(s=>BitConverter.ToUInt32(Convert.FromHexString(s.Id[..8]))*(ulong)(DateTime.Today.DayOfYear+1)%997/1d/(LM.Favorites.Contains(s.Id)?2:1)/(Plays(s)==0?2:1)).Take(40),
                "Rediscover"=>all.Where(s=>(Plays(s)>1||LM.Favorites.Contains(s.Id))&&Last(s)<now-86400*21).OrderBy(Last).Take(40),
                "Fresh Finds"=>all.OrderByDescending(s=>s.Added).Take(40),
                "All-Time Favorites"=>all.Where(s=>Plays(s)>0).OrderByDescending(Plays).Take(50),
                _=>all.Where(s=>Plays(s)==0)};
        }
        IEnumerable<LocalSong> items=LM.Category switch{
            "Favorites"=>all.Where(s=>LM.Favorites.Contains(s.Id)),
            "Recently Added"=>all.OrderByDescending(s=>s.Added).Take(100),
            "Artists" when group!=""=>all.Where(s=>s.Artists.Contains(group)||s.Artist==group),
            "Albums" when group!=""=>all.Where(s=>s.AlbumKey==group),
            "Genres" when group!=""=>all.Where(s=>s.Genre==group),
            "Folders" when group!=""=>all.Where(s=>s.Folder==group),
            _=>all};
        if(LM.Category=="Recently Added")return items;
        var sorted=LM.Sort switch{
            "Title"=>items.OrderBy(s=>s.Title),"Artist"=>items.OrderBy(s=>s.Artist),"Album"=>items.OrderBy(s=>s.Album),
            "Release date"=>items.OrderBy(s=>s.Year),"Date added"=>items.OrderBy(s=>s.Added),"Duration"=>items.OrderBy(s=>s.Seconds),
            "Play count"=>items.OrderBy(Plays),"Last played"=>items.OrderBy(Last),
            _=>items.OrderBy(s=>s.AlbumKey).ThenBy(s=>s.Disc).ThenBy(s=>s.Number).ThenBy(s=>s.File)};
        return LM.Desc?sorted.Reverse():sorted;
    }
    FrameworkElement LocalBrowser(){
        var root=new Grid();
        root.RowDefinitions.Add(new(){Height=new GridLength(39)});
        root.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        root.RowDefinitions.Add(new(){Height=new GridLength(51)});
        var top=LGrid(-1,0,-1);
        LP(top,Symbol("back","Back",()=>{
            if(_localPage=="Library"&&LM.Group!="")Browse(LM.Category);
            else LocalGo(_localPage=="Playing"||_localPage is "Library" or "Queue"?"Playing":"Library");
        }));
        string heading=_localPage=="Library"?LM.Group!=""?LM.Group:LM.Category:_localPage;
        var name=LT(heading,18,LInk,true);name.Margin=new Thickness(4,0,8,0);name.ToolTip=heading;LP(top,name,1);
        var buttons=LH();LP(top,buttons,2);LP(root,top);
        if(_localPage=="Song Info")LP(root,InfoPane(),0,1);
        else if(_localPage=="Solar Recap")LP(root,Recap(),0,1);
        else{
            var grid=LGrid(_localPage=="Library"?130:0,0);
            if(_localPage=="Library"){
                var side=new StackPanel{Margin=new Thickness(0,2,9,0)};
                foreach(var c in Sections){
                    var label=LT(c,13,c==LM.Category?LActive:LSoft,c==LM.Category);label.Margin=new(10,0,0,0);
                    var btn=LB(label,c,()=>Browse(c),0,32,c==LM.Category);btn.HorizontalContentAlignment=HorizontalAlignment.Left;side.Children.Add(btn);
                }
                bool secondary=AdditionalSections.Contains(LM.Category);
                var moreRow=LGrid(0,-1);
                var labelMore=LT("More",13,secondary?LActive:LSoft,secondary);
                labelMore.Margin=new(10,0,0,0);LP(moreRow,labelMore);
                var arrow=LT("›",16,LSoft);arrow.Margin=new(0,0,10,1);LP(moreRow,arrow,1);
                Button? more=null;
                more=LB(moreRow,"More categories",()=>{
                    var menu=LMenu();
                    foreach(var section in AdditionalSections)
                        Item(menu,section,()=>Browse(section),LM.Category==section);
                    ShowToolbarMenu(more!,menu);
                    menu.HorizontalOffset=0;
                    menu.MaxHeight=185;
                },0,32,secondary);
                more.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                more.Margin=new(0,6,0,0);
                side.Children.Add(more);
                LP(grid,new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden});
            }
            var list=new ListBox{BorderThickness=new(0),Background=Brushes.Transparent,Padding=new(0),HorizontalContentAlignment=HorizontalAlignment.Stretch,Focusable=false};
            ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Hidden);
            ScrollViewer.SetCanContentScroll(list,true);VirtualizingPanel.SetIsVirtualizing(list,true);
            VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
            var style=new Style(typeof(ListBoxItem));
            style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(0)));
            style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
            style.Setters.Add(new Setter(FocusableProperty,false));
            style.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(ListBoxItem)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}));
            list.ItemContainerStyle=style;list.ItemTemplate=new DataTemplate{VisualTree=new FrameworkElementFactory(typeof(SongHost))};
            LP(grid,list,1);LP(root,grid,0,1);
            void Fill(){
                var rows=Rows();list.ItemsSource=rows;
                if(IsQueue&&LM.Cursor>=0&&LM.Cursor<rows.Count)list.ScrollIntoView(rows[LM.Cursor]);
            }
            Fill();
            bool adding=_localPage=="Add to Playlist";
            if(_naming){
                var edit=Entry("Playlist name");edit.Width=165;
                var editShell=new SolarBorder{Child=edit,Background=LWash,CornerRadius=new(14),Padding=new(9,0,9,0)};
                if(_renaming){edit.Text=LM.Group;edit.SelectAll();}
                void Done(){
                    string key=edit.Text.Trim();if(key==""||LM.Lists.ContainsKey(key)){edit.BorderBrush=LInk;edit.BorderThickness=new(1);return;}
                    if(_renaming&&InPlaylist){
                        LM.Lists[key]=LM.Lists[LM.Group];LM.Lists.Remove(LM.Group);
                        if(LM.Pins.Remove(LM.Group))LM.Pins.Add(key);
                        if(LM.PlaylistArt.Remove(LM.Group,out var photo))LM.PlaylistArt[key]=photo;
                    }else LM.Lists[key]=adding?[_infoId]:IsQueue?[..LM.Queue]:[];
                    Library.Save();Browse("Playlists",key);
                }
                edit.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Done();else if(e.Key==Key.Escape){_naming=false;LocalRefresh();}};
                buttons.Children.Add(editShell);buttons.Children.Add(LB(LT("Save",13,LActive,true),"Save playlist",Done,48));
                buttons.Children.Add(Symbol("close","Cancel",()=>{_naming=false;LocalRefresh();}));
            }else{
                if(!IsQueue&&!adding){
                    buttons.Children.Add(SearchField(Fill));
                    if(LM.Category!="Playlists"&&LM.Category!="Smart Mixes"&&!LM.Category.StartsWith("Recently")){
                        buttons.Children.Add(MenuButton("sort","Sort · "+LM.Sort,()=>{
                            var m=LMenu();foreach(var sort in SortFields)Item(m,sort,()=>{LM.Sort=sort;Library.Save();LocalRefresh();},LM.Sort==sort);return m;
                        }));
                        buttons.Children.Add(Symbol(LM.Desc?"down":"up","Reverse order",()=>{LM.Desc=!LM.Desc;Library.Save();LocalRefresh();}));
                    }
                    if(Library.O.Stats)buttons.Children.Add(Symbol("stats","Solar Recap",()=>LocalGo("Solar Recap")));
                }
                if(IsQueue||adding||LM.Category=="Playlists")buttons.Children.Add(Symbol("add",IsQueue?"Save queue as playlist":"New playlist",()=>{_naming=true;_renaming=false;LocalRefresh();}));
                if(!adding)buttons.Children.Add(MenuButton("more","Library options",()=>{
                    var m=LMenu();
                    if(IsQueue)Item(m,"Clear upcoming",()=>{if(LM.Queue.Count>LM.Cursor+1)LM.Queue.RemoveRange(LM.Cursor+1,LM.Queue.Count-LM.Cursor-1);LM.Original=[..LM.Queue];Library.QueueChanged();});
                    if(InPlaylist){
                        string key=LM.Group;
                        Item(m,LM.Pins.Contains(key)?"Unpin playlist":"Pin playlist",()=>{if(!LM.Pins.Remove(key))LM.Pins.Add(key);Library.Save();LocalRefresh();});
                        Item(m,"Rename playlist",()=>{_renaming=true;_naming=true;LocalRefresh();});
                        Item(m,"Remove playlist",()=>{
                            if(MessageBox.Show("Remove playlist “"+key+"”? Audio files will stay on disk.","Local Music",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                            LM.Lists.Remove(key);LM.PlaylistArt.Remove(key);LM.Pins.Remove(key);Browse("Playlists");
                        });
                        Item(m,"Choose cover",()=>{var d=new OpenFileDialog{Filter="Image|*.jpg;*.jpeg;*.png"};if(d.ShowDialog(this)==true){LM.PlaylistArt[key]=d.FileName;Library.Save();Browse("Playlists");}});
                    }
                    if(IsQueue||InPlaylist)Item(m,"Export playlist",ExportPlaylist);
                    Item(m,"Import playlist",ImportPlaylist);Item(m,"Add folder",AddLocalFolder);Item(m,"Rescan",Library.Scan);
                    return m;
                }));
            }
        }
        var mini=LGrid(-1,0,-1,-1,-1,-1);mini.Margin=new(8,7,8,0);
        LP(mini,MusicVisuals.Cover(Library.Cover,36,7,look:Look));
        // Anchor each label to the same physical edge without reversing mixed Persian/Latin text.
        var details=new StackPanel{Margin=new Thickness(10,0,5,0),FlowDirection=FlowDirection.LeftToRight};
        var title=LT(Library.Song?.Title??"Local Music",13,LInk,true);
        var artist=LT(_browserStatus!=""?_browserStatus:Library.Song?.Artist??Library.Status,11,LSoft);
        title.HorizontalAlignment=artist.HorizontalAlignment=HorizontalAlignment.Left;
        details.Children.Add(title);
        details.Children.Add(artist);
        var open=LB(details,"Now Playing",()=>{_browserStatus="";LocalGo("Playing");},0,40);open.HorizontalContentAlignment=HorizontalAlignment.Stretch;LP(mini,open,1);
        var pos=LT("",12,LSoft);_localTick+=()=>pos.Text=LocalCatalog.Time(Library.Position);LP(mini,pos,2);
        LP(mini,Transport(MediaCommand.Previous,true),3);LP(mini,Transport(MediaCommand.PlayPause,true),4);LP(mini,Transport(MediaCommand.Next,true),5);
        LP(root,new SolarBorder{Child=mini,Background=LWash,CornerRadius=new(14),Margin=new(0,4,0,0),Padding=new(0,0,0,6)},0,2);return root;
    }
    FrameworkElement SearchField(Action fill){
        var field=LGrid(31,0,27);
        var shell=new SolarBorder{CornerRadius=new(15),Child=field,Width=_localSearch?196:32,Height=30,ClipToBounds=true,Margin=new(0,0,3,0)};
        var box=Entry("Search songs, artists and albums");box.Text=_localQuery;
        var hint=LT("Search music",12.5,LSoft);hint.IsHitTestVisible=false;hint.Margin=new(3,0,0,0);
        var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(125)};
        delay.Tick+=(_,_)=>{delay.Stop();_localQuery=box.Text;fill();};
        void Changed(){
            hint.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Hidden;
            delay.Stop();delay.Start();
        }
        void Expand(bool open,bool animate){
            _localSearch=open;
            if(!open){
                box.Clear();delay.Stop();_localQuery="";
                if(animate){fill();if(box.IsKeyboardFocusWithin)EndTyping();}
            }
            double target=open?196:32;
            if(animate&&Animates){
                var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
                shell.BeginAnimation(WidthProperty,new DoubleAnimation(shell.ActualWidth,target,TimeSpan.FromMilliseconds(240)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
                if(open)box.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(170)){FillBehavior=FillBehavior.Stop});
            }
            shell.Width=target;shell.Background=open?LWash:Brushes.Transparent;
            box.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            hint.Visibility=open&&box.Text==""?Visibility.Visible:Visibility.Hidden;
            field.Children[3].Visibility=open?Visibility.Visible:Visibility.Collapsed;
            if(animate&&open)BeginTyping(box);
        }
        var lens=Symbol("search","Search",()=>{if(_localSearch)BeginTyping(box);else Expand(true,true);},false,30,16);
        LP(field,lens);LP(field,box,1);LP(field,hint,1);
        LP(field,Symbol("close","Clear search",()=>{if(box.Text.Length>0){box.Clear();BeginTyping(box);}else Expand(false,true);},false,25,12),2);
        box.TextChanged+=(_,_)=>Changed();box.Unloaded+=(_,_)=>delay.Stop();
        box.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){delay.Stop();_localQuery=box.Text;fill();e.Handled=true;}};
        Expand(_localSearch,false);
        return shell;
    }
    TextBox Entry(string tip){
        var box=new TextBox{Height=28,ToolTip=tip,Foreground=LInk,Background=Brushes.Transparent,BorderThickness=new(0),
            FocusVisualStyle=null,VerticalContentAlignment=VerticalAlignment.Center,Padding=new(3,0,3,0),FontSize=12.5,
            CaretBrush=LActive,SelectionBrush=LActive,SelectionOpacity=.32,MaxLength=128};
        var host=new FrameworkElementFactory(typeof(ScrollViewer)){Name="PART_ContentHost"};
        host.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
        box.Template=new ControlTemplate(typeof(TextBox)){VisualTree=host};
        TakeKeyboardOnClick(box);box.Loaded+=(_,_)=>{if(_expanded&&box.IsVisible&&_naming)BeginTyping(box);};
        return box;
    }
}
