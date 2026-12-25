// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using NAudio.Wave.SampleProviders;
using System.IO;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using BrimDeck.Core;
using NAudio.Wave;
using NAudio.CoreAudioApi;
using Windows.Media;

namespace BrimDeck;
internal sealed partial class LocalPlayer : IDisposable
{
    readonly App app;
    readonly LocalStore db;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(160)};
    readonly List<FileSystemWatcher> watchers=[];
    readonly LocalMix mix=new();
    readonly string dir;
    internal MusicMemory M {get;}
    internal LocalOptions O=>M.Options;
    internal List<LocalSong> Songs {get;private set;}=[];
    internal Dictionary<string,LocalSong> ById {get;private set;}=new();
    internal LocalSong? Song=>ById.GetValueOrDefault(M.Song);
    internal BitmapSource? Cover {get;private set;}
    internal List<LocalLine> Lines {get;private set;}=[];
    internal int Index=>Lines.FindLastIndex(l=>l.At>=0&&l.At<=Position+.07);
    internal bool Selected=>O.Enabled&&M.Selected;
    internal bool Playing {get;private set;}
    internal bool Favorite=>M.Favorites.Contains(M.Song);
    internal float Peak=>Playing?mix.Peak:0;
    internal double Position=>active?.Position??M.Position;
    internal string Status="";
    internal MediaTrack? Track=>Song is {} s?new MediaTrack{
        Id="orbit-cli-local",SongId=s.Id,Source="Local Music",Title=s.Title,Artist=s.Artist,Album=s.Album,
        State=Playing?MediaState.Playing:MediaState.Paused,End=TimeSpan.FromSeconds(s.Seconds),MaxSeek=TimeSpan.FromSeconds(s.Seconds),
        ReportedPosition=TimeSpan.FromSeconds(Position),CanToggle=true,CanSeek=s.Seconds>0,CanNext=true,CanPrevious=true,
        CanShuffle=true,CanLike=true,Liked=Favorite,CanRepeat=true,Repeat=M.Repeat,Shuffle=M.Shuffle,SeparateModes=true}:null;
    CancellationTokenSource? scanning;
    bool closed,started;
    int artVersion;
    long rescan;
    public LocalPlayer(App app,string? location=null){
        this.app=app;dir=location??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Orbit","LocalMusic");
        db=new(dir);M=db.Read<MusicMemory>("state");
        if(!O.RememberSource)M.Selected=false;
        if(!O.RememberQueue){M.Queue.Clear();M.Original.Clear();M.Cursor=0;}
        if(!O.RememberSong)M.Song="";
        if(!O.RememberPosition||!O.RememberSong)M.Position=0;
        Load(db.Read<List<LocalSong>>("tracks"));
        if(Song is {} s&&s.Seconds>0&&M.Position>=s.Seconds-1)M.Position=0;
        timer.Tick+=Tick;
    }
    public void Start(){
        started=true;timer.Start();
        if(!O.Enabled)return;
        if(Selected)Metadata();Observe();
        if(O.ScanStartup||Songs.Count==0)Scan();
        if(Selected&&O.AutoPlay&&Song!=null)Play();
    }
    void Load(List<LocalSong> tracks){
        tracks=tracks.Where(s=>!O.SkipShort||s.Seconds<=0||s.Seconds>=30).OrderBy(s=>s.Offline).ThenBy(s=>s.AlbumKey).ThenBy(s=>s.Disc).ThenBy(s=>s.Number).ThenBy(s=>s.File).ToList();
        if(O.Dedupe)tracks=tracks.DistinctBy(s=>s.Id).ToList();
        Songs=tracks;Revision++;
        ById=tracks.GroupBy(s=>s.Id).ToDictionary(g=>g.Key,g=>g.First());
        M.Queue.RemoveAll(id=>!ById.ContainsKey(id));
        M.Original.RemoveAll(id=>!ById.ContainsKey(id));
        if(M.Queue.Count==0){M.Queue=tracks.Select(s=>s.Id).ToList();M.Original=[..M.Queue];}
        if(Song!=null&&M.Queue.Count>0&&!M.Queue.Contains(M.Song))M.Queue.Insert(0,M.Song);
        if(Song==null||!M.Queue.Contains(M.Song)){M.Song=M.Queue.FirstOrDefault(id=>ById[id].Offline==false)??M.Queue.FirstOrDefault()??"";M.Position=0;}
        FixCursor();
    }
    void FixCursor(){if(M.Cursor<0||M.Cursor>=M.Queue.Count||M.Queue[M.Cursor]!=M.Song)M.Cursor=Math.Max(0,M.Queue.IndexOf(M.Song));}
    void Observe(){
        foreach(var w in watchers)w.Dispose();watchers.Clear();
        if(!O.Enabled||!O.Watch)return;
        foreach(var folder in O.Folders.Distinct(StringComparer.OrdinalIgnoreCase)){
            try{
                var w=new FileSystemWatcher(folder){IncludeSubdirectories=O.Recursive,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.LastWrite};
                void Later(object sender,EventArgs e)=>Interlocked.Exchange(ref rescan,Environment.TickCount64+1300);
                w.Changed+=Later;w.Created+=Later;w.Renamed+=Later;w.Deleted+=Later;w.Error+=Later;
                w.EnableRaisingEvents=true;watchers.Add(w);
            }catch{}
        }
    }
    public async void Scan(){
        scanning?.Cancel();scanning?.Dispose();scanning=new();var token=scanning.Token;
        if(!O.Enabled)return;
        Status="Updating library…";Notify();
        var copy=new LocalOptions{Folders=[..O.Folders],Dedupe=O.Dedupe,Recursive=O.Recursive,SkipShort=O.SkipShort};
        try{
            var old=Songs;int errors=0;
            var songs=await Task.Run(()=>LocalCatalog.Scan(copy,old,token,out errors),token);
            if(token.IsCancellationRequested||closed)return;
            bool full=!M.Shuffle&&M.Queue.SequenceEqual(old.Select(s=>s.Id));
            if(full||old.Count==0)M.Queue.Clear();
            if(Song!=null&&!songs.Any(s=>s.Id==M.Song&&!s.Offline&&(!O.SkipShort||s.Seconds<=0||s.Seconds>=30))){Pause();StopOutput();}
            InvalidateNext();
            Load(songs);
            db.Save("tracks",songs);
            Status=errors>0?$"{errors} unavailable":"";
            Observe();if(Selected)Metadata();Save();Notify();
        }catch(OperationCanceledException){}catch{if(!closed){Status="Library unavailable";Notify();}}
    }
    bool pendingAnnouncement;
    internal bool ReadingTags {get;private set;}
    internal bool HasLyrics=>Lines.Any(l=>!string.IsNullOrWhiteSpace(l.Text)&&l.Text!="♫");
    async void Metadata(){
        var v=++artVersion;ReadingTags=false;
        if(Song is not {} song){Cover=null;Lines=[];return;}
        ReadingTags=true;Cover=null;Lines=[];
        try{
            var data=await Task.Run(()=>(Artwork(song,384),LocalCatalog.Lyrics(song)));
            if(v!=artVersion||closed||!Selected)return;
            Cover=data.Item1;Lines=data.Item2;ReadingTags=false;Notify();
            if(pendingAnnouncement&&Selected&&Playing)app.Extras?.LocalNotice(song.Title,false);
            pendingAnnouncement=false;
        }catch{if(v==artVersion&&ReadingTags&&!closed){ReadingTags=false;Notify();}}
    }
    readonly Dictionary<string,BitmapSource> images=[];
    internal BitmapSource Artwork(LocalSong s,int px){
        string key=s.Id+"-"+s.Modified+"-"+px;
        try{if(s.Art.Length>0)key+="-"+File.GetLastWriteTimeUtc(s.Art).Ticks;}catch{}
        lock(images)if(images.TryGetValue(key,out var hit))return hit;
        string cache=Path.Combine(dir,"Art",key+".png");
        if(File.Exists(cache))try{return LocalCatalog.Decode(File.ReadAllBytes(cache),px);}catch{}
        var art=LocalCatalog.Art(s,px);
        if(px<=100)try{
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(art));
            using(var output=File.Open(cache,FileMode.Create,FileAccess.Write,FileShare.None))enc.Save(output);
            if(Random.Shared.Next(16)==0)foreach(var old in new DirectoryInfo(Path.GetDirectoryName(cache)!).GetFiles("*.png").Where(f=>System.Text.RegularExpressions.Regex.IsMatch(f.Name,@"^[A-F0-9]{64}-\d+-\d+(-\d+)?\.png$")).OrderByDescending(f=>f.LastWriteTimeUtc).Skip(512))old.Delete();
        }catch{}
        lock(images){if(images.Count>=96)images.Remove(images.Keys.First());images[key]=art;}
        return art;
    }
    internal void OptionsChanged(bool scan=false){
        if(!O.Enabled){Select(false);scanning?.Cancel();}
        else if(!O.AutoPlay||!Selected)Save();
        mix.Fade=O.Fade;InvalidateNext();Observe();
        if(scan&&O.Enabled)Scan();
        Save();Notify(true);
    }
    public void Save(){
        if(closed)return;
        M.Position=Position;
        try{db.Save("state",M);}catch{Status="Could not save library";}
    }
    string? announcedId;
    bool announcedPlaying;
    void Notify(bool force=false){
        if(!started||closed)return;
        if(Selected && !force && !pendingAnnouncement && !ReadingTags && O.Announce &&
           Song is {} current && announcedId==current.Id && Playing!=announcedPlaying)
            app.Extras?.LocalNotice(Playing?"Playing":"Paused",false,Playing?SolarKind.Resumed:SolarKind.Paused);
        announcedId=Selected?Song?.Id:null;
        announcedPlaying=Playing;
        if(Selected||bridge!=null)SyncWindows();
        if(Selected||force)foreach(var d in app.Decks.ToArray())d?.LocalChanged();
    }
    internal void Select(bool local){
        if(!local){announcedId=null;Pause();StopOutput();Sleep("");CloseWindows();artVersion++;pendingAnnouncement=false;}
        M.Selected=local&&O.Enabled;
        if(M.Selected){app.Extras?.CancelSleep();Metadata();}
        Save();Notify(true);
    }
    internal int Revision {get;private set;}
    internal void Heart(string id){
        Revision++;
        if(!M.Favorites.Remove(id)){M.Favorites.Add(id);if(Selected&&O.Announce)app.Extras?.LocalNotice("Added to Favorites",true);}
        Save();Notify();
    }
    internal void Enqueue(string id,bool next){
        if(!ById.ContainsKey(id))return;
        if(next)M.Queue.Insert(Math.Min(M.Cursor+1,M.Queue.Count),id);else M.Queue.Add(id);
        M.Original.Add(id);QueueChanged();
    }
    internal void PlayIndex(int index)=>Jump(index,true);
    internal void Remove(int index){
        if(index<0||index>=M.Queue.Count)return;
        bool current=index==M.Cursor;bool playing=Playing;
        M.Queue.RemoveAt(index);if(index<M.Cursor)M.Cursor--;
        M.Original=[..M.Queue];
        if(current){
            ClearVoice();
            if(M.Queue.Count==0){M.Position=0;M.Song="";Metadata();}
            else Jump(Math.Min(index,M.Queue.Count-1),playing);
        }
        QueueChanged();
    }
    internal int QueueRevision { get; private set; }
    internal void QueueChanged(){QueueRevision++;Revision++;FixCursor();InvalidateNext();Save();Notify();}
    internal void PlayAlbum(string albumKey){
        // The catalog already orders each album by disc, track number, then file.
        From(Songs.Where(s=>!s.Offline && s.AlbumKey==albumKey).Select(s=>s.Id).ToList(),0);
    }
    public void From(List<string> ids,int index){
        if(index<0||index>=ids.Count||!ById.ContainsKey(ids[index]))return;
        M.Queue=[..ids];M.Original=[..ids];M.Cursor=index;
        if(M.Shuffle){M.Queue.RemoveAt(index);M.Queue.Insert(0,ids[index]);M.Cursor=0;Randomize(1);}
        Jump(M.Cursor,true);
    }
    void Randomize(int first){
        var rng=Random.Shared;
        var pool=M.Queue.Skip(first).OrderBy(id=>rng.NextDouble()*(1+(O.Smart?Math.Log(1+(M.Stats.GetValueOrDefault(id)?.Plays??0)):0))).ToList();
        M.Queue.RemoveRange(first,M.Queue.Count-first);
        for(int i=0;i<pool.Count;i++){
            if(O.Smart&&M.Queue.Count>0){
                string last=M.Queue[^1];
                for(int j=i;j<Math.Min(i+32,pool.Count);j++){
                    if(ById[pool[j]].Artist!=ById[last].Artist){(pool[i],pool[j])=(pool[j],pool[i]);break;}
                    if(pool[i]==last&&pool[j]!=last)(pool[i],pool[j])=(pool[j],pool[i]);
                }
            }
            M.Queue.Add(pool[i]);
        }
    }
    internal void Command(MediaCommand cmd){
        switch(cmd){
            case MediaCommand.PlayPause: if(Playing)Pause();else Play();return;
            case MediaCommand.Next:Advance(true);return;
            case MediaCommand.Previous: if(Position>3||M.Cursor==0)Seek(0);else Jump(M.Cursor-1,true);return;
            case MediaCommand.Like: Heart(M.Song);return;
            case MediaCommand.Shuffle:
                if(!M.Shuffle){M.Original=[..M.Queue];Randomize(Math.Min(M.Queue.Count,M.Cursor+1));}
                else if(M.Original.Contains(M.Song))M.Queue=[..M.Original];
                M.Shuffle=!M.Shuffle;break;
            case MediaCommand.Repeat:M.Repeat=(MediaRepeat)(((int)M.Repeat+1)%3);break;
        }
        QueueChanged();
    }
    internal List<int> Upcoming(){
        var result=new List<int>();
        int position=M.Cursor;
        // At most one cycle. Distinct slots may reference the same recording.
        for(int i=0;i<M.Queue.Count;i++){
            int next=NextIndex(after:position);
            if(next<0 || (i>0 && (next==M.Cursor || next==result[0])))break;
            result.Add(next);
            position=next;
        }
        return result;
    }
    int NextIndex(bool manual=false,int? after=null){
        if(M.Queue.Count==0)return -1;
        if(!manual&&SleepMode=="Track")return -1;
        if(!manual&&M.Repeat==MediaRepeat.Track&&SleepMode is "" or "Time")return M.Cursor;
        for(int i=1;i<=M.Queue.Count;i++){
            int n=(after??M.Cursor)+i;
            if(n>=M.Queue.Count&&!manual&&(M.Repeat!=MediaRepeat.List||SleepMode is "Album" or "Queue"))break;
            n%=M.Queue.Count;var s=ById[M.Queue[n]];
            if(!manual&&SleepMode=="Album"&&Song?.AlbumKey!=s.AlbumKey)return -1;
            if(!s.Offline)return n;
        }
        return -1;
    }
    void Advance(bool manual){
        int next=NextIndex(manual);
        if(next<0){Pause();Sleep("");Seek(0);heard=0;counted=false;return;}
        if(manual&&Playing&&O.Stats)Count(x=>x.Skips++);
        Jump(next,true);
    }
    void Jump(int cursor,bool play,bool staged=false){
        if(!staged)ClearVoice();
        M.Cursor=cursor;M.Song=M.Queue[cursor];M.Position=0;heard=0;counted=false;
        // Capture intent before asynchronous artwork completes, even if the user closes immediately.
        pendingAnnouncement=play && O.Announce && started && !app.Decks.Any(d=>d.ViewingPlayer);
        Metadata();Status="";
        if(play&&!staged)Play();
        else {Save();Notify();}
    }
    public void Seek(double value){
        if(Song==null||Song.Seconds<=0)return;
        bool play=Playing;ClearVoice();M.Position=Math.Clamp(value,0,Math.Max(0,Song.Seconds-.05));
        if(play)Play();else {Save();Notify();}
    }
    WasapiOut? output;
    LocalVoice? active;
    int stagedIndex=-1;
    void InvalidateNext(){mix.Stage(null);stagedIndex=-1;}
    void ClearVoice(){mix.Running=false;mix.Reset(null);active=null;stagedIndex=-1;Playing=false;}
    void StopOutput(){
        M.Position=Position;ClearVoice();
        var old=output;output=null;
        if(old!=null)try{old.Stop();old.Dispose();}catch{}
    }
    double Gain(LocalSong s)=>O.Normalize?s.Gain??double.NaN:0;
    public void Play(bool automatic=false){
        if(!Selected||Song is not {} s||Playing)return;
        if(!automatic){held=false;reconnect=null;external=External();duck=external&&O.Focus==2;}
        if(s.Offline||!File.Exists(s.File)){Status="File offline";Notify();return;}
        try{
            Status="";
            if(output==null){
                Device();
                output=new WasapiOut(AudioClientShareMode.Shared,false,80);
                output.Init(new SampleToWaveProvider(mix));
                var current=output;
                output.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)app.Dispatcher.InvokeAsync(()=>{if(!closed&&current==output){Pause();StopOutput();Status="Output disconnected";Notify();}});};
            }
            if(active==null){active=new(s,M.Position,Gain(s));mix.Reset(active);}
            mix.Fade=O.Fade;mix.Running=true;mix.Target=duck?.2f:1;output.Play();Playing=true;
            previous=Environment.TickCount64;Save();Notify();
        }catch{StopOutput();Status="Check file or audio output";Notify();}
    }
    public void Pause(bool preserve=false){
        if(!preserve){held=false;reconnect=null;}
        if(!Playing)return;
        Playing=mix.Running=false;
        try{output?.Pause();}catch{}
        Save();Notify();
    }
    internal string SleepMode="";
    DateTime? until;
    internal string? SleepLeft=>until.HasValue?LocalCatalog.Time(Math.Max(0,(until.Value-DateTime.UtcNow).TotalSeconds)):SleepMode==""?null:"End of "+SleepMode.ToLowerInvariant();
    internal void Sleep(string mode,int minutes=0){SleepMode=mode;until=minutes>0?DateTime.UtcNow.AddMinutes(minutes):null;InvalidateNext();Notify();}
    double heard;
    bool counted;
    void Count(Action<Listening> change){
        string date=DateTime.Today.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        if(!M.Days.TryGetValue(date,out var day))M.Days[date]=day=[];
        void Add(Dictionary<string,Listening> dict){if(!dict.TryGetValue(M.Song,out var item))dict[M.Song]=item=new();change(item);}
        Add(M.Stats);Add(day);
    }
    long previous,lastSave,lastFocus,lastMountCheck;
    void Tick(object? sender,EventArgs e){
        if(closed)return;
        long now=Environment.TickCount64;
        if(rescan>0&&now>=rescan){rescan=0;Scan();}
        if(now-lastMountCheck>15000&&O.Enabled&&O.Watch&&O.Folders.Count>0){
            lastMountCheck=now;
            var missing=O.Folders.Where(f=>!watchers.Any(w=>w.Path.Equals(f,StringComparison.OrdinalIgnoreCase))).ToArray();
            if(missing.Length>0)Task.Run(()=>{if(missing.Any(Directory.Exists))Interlocked.Exchange(ref rescan,Environment.TickCount64+250);});
        }
        if(!Selected)return;
        if(now-lastFocus>=600){lastFocus=now;Focus();}
        if(until<=DateTime.UtcNow){Sleep("");Pause();return;}
        foreach(var d in app.Decks.ToArray())d?.TickLocalUI();
        if(!Playing||active==null)return;
        if(mix.Current is {} next&&next!=active){
            active=next;int idx=stagedIndex;stagedIndex=-1;
            if(idx<0||idx>=M.Queue.Count||M.Queue[idx]!=next.Song.Id)idx=M.Queue.IndexOf(next.Song.Id);
            if(idx<0){StopOutput();Notify();return;}
            Jump(idx,true,true);
        }
        if(mix.Ended){
            if(active.Position<.1||active.Remaining>Math.Max(5,active.Song.Seconds*.2)){Pause();StopOutput();Status="Cannot decode track";Notify();return;}
            Advance(false);return;
        }
        if((O.Gapless||O.Fade>0)&&active.Remaining<O.Fade+4&&stagedIndex==-1&&active.Song.Seconds>0){
            stagedIndex=NextIndex();
            if(stagedIndex>=0)try{var s=ById[M.Queue[stagedIndex]];mix.Stage(new(s,0,Gain(s)));}catch{stagedIndex=-2;}
        }
        var remaining=until.HasValue?(until.Value-DateTime.UtcNow).TotalSeconds:SleepMode!=""&&NextIndex()<0?active.Remaining:100;
        mix.Target=(float)((duck?.2:1)*(O.SleepFade?Math.Clamp(remaining/30,0,1):1));
        double dt=Math.Clamp((now-previous)/1000d,0,.4);previous=now;heard+=dt;
        if(O.Stats){
            bool mark=!counted&&heard>=Math.Clamp(active.Song.Seconds*.5,1,30);
            Count(x=>{x.Seconds+=dt;x.Last=DateTimeOffset.UtcNow.ToUnixTimeSeconds();if(mark)x.Plays++;});
            if(mark){counted=true;M.History.Remove(M.Song);M.History.Insert(0,M.Song);if(M.History.Count>500)M.History.RemoveAt(500);}
        }
        if(now-lastSave>8000){Save();lastSave=now;Timeline();}
    }
    public void Dispose(){
        timer.Stop();scanning?.Cancel();foreach(var w in watchers)w.Dispose();
        Save();closed=true;CloseWindows();StopOutput();mix.Dispose();db.Dispose();
        try{devices?.UnregisterEndpointNotificationCallback(this);devices?.Dispose();}catch{}
    }
}
