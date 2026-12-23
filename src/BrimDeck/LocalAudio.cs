// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.IO;
using System.Diagnostics;
using System.Globalization;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace BrimDeck;

// One output clock for both decks. Only the render thread reads decoders.
// Retiring a voice interrupts its pipe without blocking the window dispatcher.
internal sealed class LocalVoice : IDisposable
{
    internal const int Rate=48000, Samples=Rate*2;
    public readonly LocalSong Song;
    readonly Process? process;
    readonly Stream? pipe;
    readonly MediaFoundationReader? reader;
    readonly ISampleProvider? provider;
    byte[] bytes=[];
    long position;
    public double Position=>Interlocked.Read(ref position)/(double)Samples;
    public double Remaining=>Math.Max(0,Song.Seconds-Position);
    public readonly float Gain;
    public LocalVoice(LocalSong song,double start,double gain){
        bool level=!double.IsFinite(gain);if(level)gain=0;
        Song=song;position=(long)(start*Rate)*2;Gain=(float)Math.Pow(10, Math.Clamp(gain,-16,8)/20);
        string ff=Path.Combine(AppContext.BaseDirectory,"ffmpeg.exe");
        if(!File.Exists(ff))ff=@"C:\ffmpeg\bin\ffmpeg.exe";
        if(File.Exists(ff)){
            var info=new ProcessStartInfo(ff){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            foreach(string arg in new[]{"-nostdin","-loglevel","error","-protocol_whitelist","file,pipe","-ss",start.ToString("F6",CultureInfo.InvariantCulture),"-i",song.File,"-map","0:a:0","-vn","-ac","2","-ar","48000","-f","f32le","pipe:1"})info.ArgumentList.Add(arg);
            if(level){info.ArgumentList.Insert(info.ArgumentList.Count-1,"-af");info.ArgumentList.Insert(info.ArgumentList.Count-1,"dynaudnorm=f=250:g=7:m=3:r=0.16:b=1");}
            process=Process.Start(info)??throw new IOException();
            process.BeginErrorReadLine();
            pipe=process.StandardOutput.BaseStream;
        }else{
            reader=new MediaFoundationReader(song.File);
            reader.CurrentTime=TimeSpan.FromSeconds(start);
            var input=reader.ToSampleProvider();
            if(input.WaveFormat.Channels==1)input=input.ToStereo();
            if(input.WaveFormat.Channels!=2){reader.Dispose();throw new NotSupportedException();}
            provider=input.WaveFormat.SampleRate==Rate?input:new WdlResamplingSampleProvider(input,Rate);
        }
    }
    public int Read(float[] b,int at,int n){
        if(disposed!=0)return 0;
        try{
            int got;
            if(pipe!=null){
                if(bytes.Length<n*4)bytes=new byte[n*4];
                int len=pipe.ReadAtLeast(bytes.AsSpan(0,n*4),n*4,false);
                got=len/8*2;Buffer.BlockCopy(bytes,0,b,at*4,got*4);
            }else got=provider!.Read(b,at,n);
            Interlocked.Add(ref position,got);
            return got;
        }catch{return 0;}
    }
    int disposed;
    public void Dispose(){
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        try{if(process is { HasExited:false })process.Kill();}catch{}
        try{pipe?.Dispose();process?.Dispose();reader?.Dispose();}catch{}
    }
}
internal sealed class LocalMix:ISampleProvider, IDisposable
{
    public WaveFormat WaveFormat{get;}=WaveFormat.CreateIeeeFloatWaveFormat(LocalVoice.Rate,2);
    public volatile LocalVoice? Current,Next;
    public volatile bool Running,Ended;
    public volatile int Fade;
    public volatile float Target=1,Peak;
    float level;
    float[] temp=[];
    readonly object gate=new();
    bool closed;
    public void Reset(LocalVoice? main){
        lock(gate){
            Current?.Dispose();Next?.Dispose();Next=null;
            Current=main;Ended=false;level=0;Peak=0;
        }
    }
    public void Stage(LocalVoice? voice){
        lock(gate){Next?.Dispose();Next=voice;}
    }
    public int Read(float[] b,int at,int n){
        Array.Clear(b,at,n);
        var a=Current;
        if(!Running||a==null||Ended){Peak=0;return n;}
        var second=Next;
        var left=a.Remaining;
        int got=a.Read(b,at,n);
        if(a!=Current){Array.Clear(b,at,n);return n;}
        for(int i=at;i<at+got;i++)b[i]*=a.Gain;
        double fade=second==null?0:Math.Min(Fade,Math.Min(a.Song.Seconds,second.Song.Seconds)*.45);
        int start=fade>0?(int)Math.Clamp(Math.Round((left-fade)*LocalVoice.Rate)*2,0,got):got;
        if(second!=null&&start<n){
            if(temp.Length<n)temp=new float[n];
            int read=second.Read(temp,0,n-start);
            if(Next==second){
                for(int i=0;i<read;i++){
                    double t=i+start>=got||fade==0?1:Math.Clamp(1-(left-(i+start)/(double)LocalVoice.Samples)/fade,0,1);
                    b[at+start+i]=(float)(Math.Cos(t*Math.PI/2)*b[at+start+i]+Math.Sin(t*Math.PI/2)*temp[i]*second.Gain);
                }
            }
        }
        if(got<n){
            lock(gate){
                if(Current==a){
                    if(second!=null&&second==Next){Current=second;Next=null;a.Dispose();}
                    else Ended=true;
                }
            }
        }
        float peak=0,target=Target;
        for(int i=at;i<at+n;i++){
            level+=.0015f*(target-level);
            float val=Math.Clamp(b[i]*level,-1,1);
            b[i]=val;peak=Math.Max(peak,Math.Abs(val));
        }
        Peak=Math.Max(peak,Peak*.76f);return n;
    }
    public void Dispose(){if(closed)return;closed=true;Running=false;Reset(null);}
}
