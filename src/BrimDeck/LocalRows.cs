// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using BrimDeck.Core;
using System.IO;
using System.Windows.Controls.Primitives;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace BrimDeck;
public partial class MainWindow
{
    List<LocalRow> Rows(){
        var rows=new List<LocalRow>();
        string query=_localPage=="Library"?LocalCatalog.Search(_localQuery):"";
        bool Match(string value)=>query==""||LocalCatalog.Search(value).Contains(query);
        bool add=_localPage=="Add to Playlist";
        void Group(string key,string name,string detail,LocalSong? s=null,string? art=null){
            if(!Match(key+" "+name))return;
            rows.Add(new(()=>GroupEntry(name,detail,s,art,()=>{
                if(add){var ids=LM.Lists[key];if(!ids.Contains(_infoId))ids.Add(_infoId);Library.Save();Browse("Playlists",key);}
                else Browse(LM.Category,key);
            })));
        }
        if(add||!IsQueue&&LM.Group==""&&LM.Category=="Playlists"){
            foreach(var pair in LM.Lists.OrderByDescending(x=>LM.Pins.Contains(x.Key)).ThenBy(x=>x.Key)){
                var song=pair.Value.Select(id=>Library.ById.GetValueOrDefault(id)).FirstOrDefault(s=>s!=null);
                Group(pair.Key,pair.Key,(LM.Pins.Contains(pair.Key)?"Pinned   ·   ":"")+pair.Value.Count+" songs",song,LM.PlaylistArt.GetValueOrDefault(pair.Key));
            }
        }else if(!IsQueue&&LM.Group==""&&LM.Category=="Smart Mixes"){
            foreach(var key in SmartLists)Group(key,key,"Smart mix");
        }else if(!IsQueue&&LM.Group==""&&LM.Category is "Artists" or "Albums" or "Folders" or "Genres"){
            IEnumerable<string> Keys(LocalSong s)=>LM.Category switch{
                "Artists"=>s.Artists.Length>0?s.Artists:[s.Artist],"Albums"=>[s.AlbumKey],"Genres"=>[s.Genre],_=>[s.Folder]};
            var groups=LocalResults().SelectMany(s=>Keys(s).Select(key=>(key,s))).GroupBy(x=>x.key);
            foreach(var g in groups){
                var s=g.First().s;
                Group(g.Key,LM.Category=="Albums"?s.Album:g.Key,(LM.Category=="Albums"?s.AlbumArtist+"   ·   ":"")+g.Count()+" songs",s);
            }
        }else{
            var results=LocalResults().Select((s,i)=>(s,i)).Where(x=>query==""||Match(x.s.Title+" "+x.s.Artist+" "+x.s.Album+" "+x.s.Genre+" "+Path.GetFileName(x.s.File))).ToList();
            var ids=results.Select(r=>r.s.Id).ToList();
            for(int i=0;i<results.Count;i++){
                var (song,index)=results[i];int pos=i;
                rows.Add(new(()=>SongEntry(song,index,ids,pos,query=="")));
            }
        }
        if(rows.Count==0)rows.Add(new(()=>LT(query!=""?"No matches":add||LM.Category=="Playlists"?"Use + to create a playlist":"No songs here yet",14,LSoft)));
        return rows;
    }
    static readonly SemaphoreSlim _imageSlots=new(3);
    FrameworkElement LocalThumb(LocalSong? song,string? custom=null,double size=34,double? corner=null){
        var host=new Grid{Width=size,Height=size,Margin=new(3,0,9,0)};LP(host,MusicVisuals.Cover(null,size,corner??size*.175,look:Look));
        host.Loaded+=async (_,_)=>{
            if(host.Tag!=null)return;
            await _imageSlots.WaitAsync();
            try{
                if(!host.IsLoaded)return;
                var img=await Task.Run(()=>{
                    if(custom!=null)try{if(new FileInfo(custom).Length<24000000)return LocalCatalog.Decode(File.ReadAllBytes(custom),88);}catch{}
                    return song!=null?Library.Artwork(song,88):null;
                });
                if(img!=null){host.Children.Clear();LP(host,MusicVisuals.Cover(img,size,corner??size*.175,look:Look));host.Tag=true;}
            }catch{}finally{_imageSlots.Release();}
        };
        return host;
    }
    FrameworkElement GroupEntry(string label,string caption,LocalSong? song,string? art,Action action){
        var row=LGrid(-1,0,-1);
        LP(row,LocalThumb(song,art));
        var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(LT(label,14,LInk,true));title.Children.Add(LT(caption,11,LSoft));LP(row,title,1);LP(row,LT("›   ",20,LSoft),2);
        var b=LB(row,label,action,0,45);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;return b;
    }
    string SongCaption(LocalSong song){
        if(_localPage=="Library"&&LM.Group.Length>0){
            if(LM.Category=="Albums")return song.Artist;
            if(LM.Category=="Artists")return song.Album;
        }
        return string.Join("   ·   ",new[]{song.Artist,song.Album}.Where(value=>!string.IsNullOrWhiteSpace(value)));
    }
    FrameworkElement SongEntry(LocalSong s,int index,List<string> ids,int position,bool movable){
        var root=LGrid(0,-1,-1);bool live=IsQueue?index==LM.Cursor:s.Id==LM.Song;
        var row=LGrid(-1,0,51);LP(row,LocalThumb(s));
        var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var line=new MusicMarquee{Text=s.Title.Replace('\r',' ').Replace('\n',' '),FontSize=13.5,Height=19,
            FontWeight=FontWeights.SemiBold,Foreground=live?LActive:LInk,CenterWhenFits=false,ClipToBounds=true,IsHitTestVisible=false,EdgeWidth=8,InkFade=true};
        title.Children.Add(line);
        string caption=SongCaption(s);
        if(!string.IsNullOrWhiteSpace(caption))title.Children.Add(LT(caption,11.5,LSoft));
        LP(row,title,1);
        var t=LT(s.Offline?"Offline":LocalCatalog.Time(s.Seconds),12,LSoft);t.TextAlignment=TextAlignment.Center;LP(row,t,2);
        var play=LB(row,s.Title,()=>{
            if(IsQueue){if(index<LM.Queue.Count)Library.PlayIndex(index);}
            else Library.From(ids,position);
            LocalGo("Playing");
        },0,45,live);play.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        play.MouseEnter+=(_,_)=>line.SetScrolling(TextScrolls);
        play.MouseLeave+=(_,_)=>line.SetScrolling(false);
        var opts=SongOptions(s,index);
        play.PreviewMouseRightButtonUp+=(_,e)=>e.Handled=true;
        play.PreviewMouseRightButtonDown+=(_,e)=>{e.Handled=true;opts.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        LP(root,play);
        bool liked=LM.Favorites.Contains(s.Id);
        LP(root,Symbol(liked?"liked":"like","Favorite",()=>Library.Heart(s.Id),liked,28,16),1);
        LP(root,opts,2);
        if(movable&&(IsQueue||InPlaylist)){
            Point origin=default;
            play.PreviewMouseLeftButtonDown+=(_,e)=>origin=e.GetPosition(play);
            play.PreviewMouseMove+=(_,e)=>{
                if(!play.IsPressed||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(play)-origin).Length<7)return;
                play.ReleaseMouseCapture();
                DragDrop.DoDragDrop(play,new DataObject("Orbit.SortSong",index),DragDropEffects.Move);
            };
            root.AllowDrop=true;root.DragOver+=(_,e)=>{e.Effects=e.Data.GetDataPresent("Orbit.SortSong")?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;};
            root.Drop+=(_,e)=>{
                if(e.Data.GetData("Orbit.SortSong") is not int from||from==index)return;
                var target=IsQueue?LM.Queue:LM.Lists.GetValueOrDefault(LM.Group);
                if(target==null||from<0||from>=target.Count||index>=target.Count)return;
                var value=target[from];target.RemoveAt(from);target.Insert(index,value);
                if(IsQueue){
                    if(LM.Cursor==from)LM.Cursor=index;
                    else if(from<LM.Cursor&&index>=LM.Cursor)LM.Cursor--;
                    else if(from>LM.Cursor&&index<=LM.Cursor)LM.Cursor++;
                    LM.Original=[..target];Library.QueueChanged();
                }else{Library.Save();LocalRefresh();}
            };
        }
        return root;
    }
    void ExportPlaylist(){
        var picker=new SaveFileDialog{Filter="Unicode playlist|*.m3u8|M3U playlist|*.m3u",AddExtension=true,OverwritePrompt=true,FileName="Orbit"};
        var ids=IsQueue?LM.Queue:LM.Lists[LM.Group];
        if(picker.ShowDialog(this)!=true)return;
        try{
            if(Path.GetExtension(picker.FileName).ToLowerInvariant() is not (".m3u" or ".m3u8"))throw new IOException();
            File.WriteAllLines(picker.FileName,new[]{"#EXTM3U"}.Concat(ids.Where(Library.ById.ContainsKey).Select(id=>Library.ById[id].File)),new System.Text.UTF8Encoding(false));
            _browserStatus="Playlist exported";
        }catch{_browserStatus="Could not export playlist";}
        LocalRefresh();
    }
    void ImportPlaylist(){
        var pick=new OpenFileDialog{Filter="Playlist|*.m3u;*.m3u8"};if(pick.ShowDialog(this)!=true)return;
        try{
            var map=Library.Songs.ToDictionary(s=>s.File,StringComparer.OrdinalIgnoreCase);
            var ids=new List<string>();int skipped=0;
            foreach(string item in File.ReadLines(pick.FileName).Select(x=>x.Trim()).Where(x=>x!=""&&!x.StartsWith('#'))){
                try{
                    string path=Path.GetFullPath(item,Path.GetDirectoryName(pick.FileName)!);
                    if(map.TryGetValue(path,out var song)){ids.Add(song.Id);continue;}
                }catch{}
                skipped++;
            }
            string original=Path.GetFileNameWithoutExtension(pick.FileName),name=original;
            for(int n=2;LM.Lists.ContainsKey(name);n++)name=original+" "+n;
            LM.Lists[name]=ids;Library.Save();_browserStatus=ids.Count+" imported   ·   "+skipped+" outside library";Browse("Playlists",name);
        }catch{_browserStatus="Cannot read playlist";LocalRefresh();}
    }
    FrameworkElement InfoPane(){
        if(!Library.ById.TryGetValue(_infoId,out var s))return LT("Song unavailable");
        var root=LGrid(180,0);
        LP(root,MusicVisuals.Cover(s.Id==LM.Song?Library.Cover:Library.Artwork(s,300),155,30,look:Look));
        var panel=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        panel.Children.Add(LT(s.Title,21,LInk,true));panel.Children.Add(LT(s.Artist,16,LSoft));
        panel.Children.Add(LT(s.Album+"    ·    "+(s.Year>0?s.Year.ToString():"Unknown year")+"    ·    "+s.Genre,14,LSoft));
        panel.Children.Add(LT($"Disc {s.Disc}    ·    Track {s.Number}    ·    {LocalCatalog.Time(s.Seconds)}",13,LSoft));
        panel.Children.Add(LT($"{Path.GetExtension(s.File).Trim('.').ToUpperInvariant()}    ·    {s.Hz/1000d:0.#} kHz    ·    {s.Kbps} kbps    ·    {s.Size/1048576d:0.0} MB",13,LSoft));
        var location=LT(s.File,12,LSoft);location.TextWrapping=TextWrapping.Wrap;location.Margin=new(0,12,10,0);panel.Children.Add(location);
        LP(root,panel,1);return root;
    }
    Dictionary<string,Listening> Period(DateTime start){
        string key=start.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        var result=new Dictionary<string,Listening>();
        foreach(var day in LM.Days.Where(d=>string.CompareOrdinal(d.Key,key)>=0))foreach(var (id,stats) in day.Value){
            if(!result.TryGetValue(id,out var sum))result[id]=sum=new();
            sum.Plays+=stats.Plays;sum.Seconds+=stats.Seconds;sum.Skips+=stats.Skips;
        }
        return result;
    }
    FrameworkElement Recap(){
        var date=DateTime.Today;
        int year=_persian.GetYear(date),month=_persian.GetMonth(date);
        var yearly=Period(_persian.ToDateTime(year,1,1,0,0,0,0));
        var monthly=Period(_persian.ToDateTime(year,month,1,0,0,0,0));
        var weekly=Period(date.AddDays(-6));
        string Minutes(Dictionary<string,Listening> data)=>Math.Round(data.Values.Sum(v=>v.Seconds)/60,1).ToString("N1")+" min";
        string Best(Dictionary<string,Listening> data,Func<LocalSong,string> field)=>data.Where(pair=>Library.ById.ContainsKey(pair.Key)).GroupBy(pair=>field(Library.ById[pair.Key])).OrderByDescending(g=>g.Sum(x=>x.Value.Seconds)).FirstOrDefault()?.Key??"—";
        var board=new UniformGrid{Rows=3,Columns=3};
        void Card(string label,string value){
            var box=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            box.Children.Add(LT(label,12,LSoft));
            var text=LT(value,17,LInk,true);text.ToolTip=value;box.Children.Add(text);
            board.Children.Add(new SolarBorder{Child=box,Background=LWash,CornerRadius=new(15),Margin=new(3),Padding=new(12,5,12,5)});
        }
        Card("Today",Minutes(Period(date)));Card("Last 7 days",Best(weekly,s=>s.Title));Card("Top artist this month",Best(monthly,s=>s.Artist));
        Card($"Solar month  {year} / {month:00}",Minutes(monthly));Card("Top album",Best(LM.Stats,s=>s.Album));Card("Total skips",LM.Stats.Values.Sum(s=>s.Skips).ToString());
        Card("Year "+year,Minutes(yearly));Card("Song of "+year,Best(yearly,s=>s.Title));Card("All time",Minutes(LM.Stats));return board;
    }
}
