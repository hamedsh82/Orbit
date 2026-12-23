// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Local Music - private per-user library, independent of global BrimDeck settings.
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Globalization;
using Microsoft.Data.Sqlite;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows;
using BrimDeck.Core;

namespace BrimDeck;

internal sealed record LocalSong
{
    public string Id {get;init;}="";
    public string File {get;init;}="";
    public string Title {get;init;}="";
    public string Artist {get;init;}="";
    public string Album {get;init;}="";
    public string AlbumArtist {get;init;}="";
    public string[] Artists {get;init;}=[];
    public string Genre {get;init;}="";
    public string Art {get;init;}="";
    public int Year {get;init;}
    public int Disc {get;init;}
    public int Number {get;init;}
    public int Kbps {get;init;}
    public int Hz {get;init;}
    public long Modified {get;init;}
    public long Size {get;init;}
    public long Added {get;init;}
    public double Seconds {get;init;}
    public double? Gain {get;init;}
    public bool Offline {get;init;}
    [System.Text.Json.Serialization.JsonIgnore] public string Folder => Path.GetDirectoryName(File)??"";
    [System.Text.Json.Serialization.JsonIgnore] public string AlbumKey => AlbumArtist+" · "+Album;
}
internal sealed class LocalOptions
{
    public List<string> Folders {get;set;}=[];
    public bool Enabled {get;set;}=true;
    public bool AutoPlay {get;set;}
    public bool ScanStartup {get;set;}=true;
    public bool CoverPlay {get;set;}=true;
    public bool CoverHeart {get;set;}=true;
    public bool CoverMenu {get;set;}=true;
    public bool Recursive {get;set;}=true;
    public bool Watch {get;set;}=true;
    public bool Dedupe {get;set;}=true;
    public bool SkipShort {get;set;}
    public bool RememberSource {get;set;}=true;
    public bool RememberSong {get;set;}=true;
    public bool RememberPosition {get;set;}=true;
    public bool RememberQueue {get;set;}=true;
    public bool Smart {get;set;}=true;
    public bool Gapless {get;set;}=true;
    public bool Normalize {get;set;}
    public int Fade {get;set;}
    public int Focus {get;set;}=1;
    public bool Unplug {get;set;}=true;
    public bool Reconnect {get;set;}
    public bool Announce {get;set;}=true;
    public bool Quick {get;set;}=true;
    public bool Stats {get;set;}=true;
    public bool SleepFade {get;set;}=true;
    public bool CompactLyrics {get;set;}
}
internal sealed class MusicMemory
{
    public LocalOptions Options {get;set;}=new();
    public bool Selected {get;set;}
    public string Song {get;set;}="";
    public List<string> Queue {get;set;}=[];
    public HashSet<string> Pins {get;set;}=[];
    public List<string> Original {get;set;}=[];
    public List<string> History {get;set;}=[];
    public int Cursor {get;set;}
    public double Position {get;set;}
    public bool Shuffle {get;set;}
    public MediaRepeat Repeat {get;set;}
    public string Category {get;set;}="Songs";
    public string Group {get;set;}="";
    public string Sort {get;set;}="Album order";
    public bool Desc {get;set;}
    public HashSet<string> Favorites {get;set;}=[];
    public Dictionary<string,List<string>> Lists {get;set;}=new();
    public Dictionary<string,string> PlaylistArt {get;set;}=new();
    public Dictionary<string,Listening> Stats {get;set;}=new();
    public Dictionary<string,Dictionary<string,Listening>> Days {get;set;}=new();
    public Dictionary<string,double> Gains {get;set;}=new();
}
internal sealed class Listening
{
    public double Seconds {get;set;}
    public int Plays {get;set;}
    public int Skips {get;set;}
    public long Last {get;set;}
}
internal sealed class LocalStore : IDisposable
{
    static LocalStore(){ SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3()); }
    readonly SqliteConnection db;
    public LocalStore(string dir){
        Directory.CreateDirectory(dir);
        db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(dir,"library.db"),Pooling=false}.ToString());
        db.Open();
        using var c=db.CreateCommand();
        c.CommandText="PRAGMA journal_mode=WAL;CREATE TABLE IF NOT EXISTS data(k TEXT PRIMARY KEY,body TEXT NOT NULL);";
        c.ExecuteNonQuery();
    }
    public T Read<T>(string key) where T:new(){
        using var c=db.CreateCommand();c.CommandText="SELECT body FROM data WHERE k=$k";c.Parameters.AddWithValue("$k",key);
        return c.ExecuteScalar() is string body?JsonSerializer.Deserialize<T>(body)??new T():new T();
    }
    public void Save<T>(string key,T value){
        using var c=db.CreateCommand();c.CommandText="INSERT OR REPLACE INTO data VALUES($k,$v)";
        c.Parameters.AddWithValue("$k",key);c.Parameters.AddWithValue("$v",JsonSerializer.Serialize(value));c.ExecuteNonQuery();
    }
    public void Dispose()=>db.Dispose();
}
internal sealed record LocalLine(double At,string Text);
internal static class LocalCatalog
{
    static readonly HashSet<string> Types=new(StringComparer.OrdinalIgnoreCase){".mp3",".flac",".wav",".aif",".aiff",".m4a",".aac",".ogg",".opus",".wma",".m4b"};
    public static string Search(string s)=>Regex.Replace(s.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace('ي','ی').Replace('ك','ک').Replace('ى','ی'),@"[\p{Mn}\p{Cf}\sـ]+","");
    public static string Time(double s)=>TimeSpan.FromSeconds(Math.Clamp(s,0,86399)).ToString(s>=3600?@"h\:mm\:ss":@"m\:ss");
    public static string CoverFile(string folder){
        try{
            var images=Directory.EnumerateFiles(folder).Where(p=>Path.GetExtension(p).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png").ToList();
            return images.FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p).ToLowerInvariant() is "cover" or "folder" or "front" or "album")??(images.Count==1?images[0]:"");
        }catch{return "";}
    }
    public static List<LocalSong> Scan(LocalOptions opt,List<LocalSong> old,CancellationToken cancel,out int errors){
        errors=0;
        var known=old.DistinctBy(x=>x.File,StringComparer.OrdinalIgnoreCase).ToDictionary(x=>x.File,StringComparer.OrdinalIgnoreCase);
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result=new List<LocalSong>();
        var art=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var added=old.DistinctBy(x=>x.Id).ToDictionary(x=>x.Id,x=>x.Added);
        var flags=new EnumerationOptions{RecurseSubdirectories=opt.Recursive,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.System};
        foreach(var folder in opt.Folders){
            cancel.ThrowIfCancellationRequested();
            try{
                if(!Directory.Exists(folder))throw new DirectoryNotFoundException();
                foreach(var path in Directory.EnumerateFiles(folder,"*",flags)){
                    cancel.ThrowIfCancellationRequested();
                    if(!Types.Contains(Path.GetExtension(path))||!seen.Add(path))continue;
                    try{
                        var fi=new FileInfo(path);
                        string dir=fi.DirectoryName!;
                        if(!art.TryGetValue(dir,out var photo))art[dir]=photo=CoverFile(dir);
                        if(known.TryGetValue(path,out var hit)&&hit.Size==fi.Length&&hit.Modified==fi.LastWriteTimeUtc.Ticks){
                            result.Add(hit with{Offline=false,Art=photo});continue;
                        }
                        using var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan);
                        string id=Convert.ToHexString(SHA256.HashData(fs));
                        string name=Path.GetFileNameWithoutExtension(path);
                        var song=new LocalSong{File=path,Title=name,Artist="Unknown Artist",Album=Path.GetFileName(dir),Size=fi.Length,Modified=fi.LastWriteTimeUtc.Ticks,
                            Id=id,Added=added.GetValueOrDefault(id,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),Art=photo};
                        try{
                            using var f=TagLib.File.Create(path);
                            var t=f.Tag;
                            string Field(string? v,string fallback)=>string.IsNullOrWhiteSpace(v)?fallback:v.Trim();
                            string performer=Field(t.JoinedPerformers,song.Artist);
                            song=song with {Title=Field(t.Title,name),Artist=performer,Artists=t.Performers.Where(v=>!string.IsNullOrWhiteSpace(v)).Select(v=>v.Trim()).ToArray(),
                                AlbumArtist=Field(t.FirstAlbumArtist,performer),Album=Field(t.Album,song.Album),Genre=Field(t.FirstGenre,"Uncategorized"),
                                Year=(int)t.Year,Number=(int)t.Track,Disc=(int)t.Disc,Seconds=f.Properties.Duration.TotalSeconds,Kbps=f.Properties.AudioBitrate,Hz=f.Properties.AudioSampleRate,
                                Gain=double.IsFinite(t.ReplayGainTrackGain)?t.ReplayGainTrackGain:null};
                        }catch{errors++;}
                        if(song.Seconds<=0)try{using var f=new NAudio.Wave.MediaFoundationReader(path);song=song with{Seconds=f.TotalTime.TotalSeconds};}catch{}
                        result.Add(song);
                    }catch(Exception e)when(e is not OperationCanceledException){errors++;}
                }
            }catch(Exception e)when(e is not OperationCanceledException){
                errors++;
                result.AddRange(old.Where(s=>s.File.StartsWith(Path.TrimEndingDirectorySeparator(folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&seen.Add(s.File)).Select(s=>s with{Offline=true}));
            }
        }
        // Keep duplicate paths in the cache so the preference can be toggled without re-reading files.
        return result;
    }
    public static List<LocalLine> Parse(string raw){
        var timed=new List<LocalLine>();var plain=new List<LocalLine>();
        var offset=Regex.Match(raw,@"(?i)\[offset:\s*([+-]?\d+)\]");
        double shift=int.TryParse(offset.Groups[1].Value,out int ms)?ms/1000d:0;
        foreach(string part in raw.Split('\n')){
            string line=part.Trim().TrimStart('\uFEFF');
            var stamps=Regex.Matches(line,@"\[(\d{1,4}):(\d{1,2}(?:[.:]\d{1,3})?)\]");
            if(stamps.Count==0){if(line.Length>0&&!Regex.IsMatch(line,@"^\[\w+:.*\]$"))plain.Add(new(-1,line));continue;}
            string text=Regex.Replace(line[(stamps[^1].Index+stamps[^1].Length)..],@"<\d+:\d+(?:\.\d+)?>","").Trim();
            foreach(Match m in stamps)if(double.TryParse(m.Groups[2].Value.Replace(':','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double sec))
                timed.Add(new(Math.Max(0,int.Parse(m.Groups[1].Value)*60+sec+shift),text));
        }
        return timed.Count!=0?timed.OrderBy(l=>l.At).ToList():plain;
    }
    public static List<LocalLine> Lyrics(LocalSong song){
        string path=Path.ChangeExtension(song.File,".lrc");
        try{if(File.Exists(path)&&new FileInfo(path).Length<4000000){var lines=Parse(File.ReadAllText(path));if(lines.Count>0)return lines;}}catch{}
        try{
            using var f=TagLib.File.Create(song.File);
            if(f.GetTag(TagLib.TagTypes.Id3v2) is TagLib.Id3v2.Tag tag){
                var sync=tag.GetFrames<TagLib.Id3v2.SynchronisedLyricsFrame>().FirstOrDefault(t=>(int)t.Format==2&&t.Text.Length>0);
                if(sync!=null)return sync.Text.Select(t=>new LocalLine(t.Time/1000d,t.Text)).OrderBy(t=>t.At).ToList();
            }
            return Parse(f.Tag.Lyrics??"");
        }catch{return [];}
    }
    public static BitmapSource Art(LocalSong song,int pixels=340){
        try{
            using var f=TagLib.File.Create(song.File);
            var p=f.Tag.Pictures.FirstOrDefault(p=>p.Type==TagLib.PictureType.FrontCover)??f.Tag.Pictures.FirstOrDefault();
            if(p!=null&&p.Data.Count<24000000)return Decode(p.Data.Data,pixels);
        }catch{}
        try{if(song.Art.Length>0&&new FileInfo(song.Art).Length<24000000)return Decode(File.ReadAllBytes(song.Art),pixels);}catch{}
        int n=Math.Min(pixels,192);var data=new byte[n*n*4];int k=StringComparer.Ordinal.GetHashCode(song.Album)&127;
        for(int i=0;i<n*n;i++){double a=((i%n)+(i/n)*1.6)/(n*2.6);data[i*4]=(byte)(60+110*a);data[i*4+1]=(byte)(30+k*a);data[i*4+2]=(byte)(220-150*a);data[i*4+3]=255;}
        var image=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,data,n*4);image.Freeze();return image;
    }
    public static BitmapSource Decode(byte[] bytes,int px){
        using var stream=new MemoryStream(bytes);var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
        bmp.DecodePixelWidth=px;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();return bmp;
    }
}
