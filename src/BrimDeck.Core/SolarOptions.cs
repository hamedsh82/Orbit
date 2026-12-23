// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2. Settings are global, never copied into display profiles.
namespace BrimDeck.Core;
public sealed record SolarOptions
{
    public bool Enabled { get; init; } = true;
    public bool Headset { get; init; } = true;
    public bool Usb { get; init; } = true;
    public bool Charger { get; init; } = true;
    public bool Volume { get; init; } = true;
    public bool Brightness { get; init; } = true;
    public bool Caps { get; init; } = true;
    public bool Layout { get; init; } = true;
    public bool Copy { get; init; } = true;
    public bool Mute { get; init; } = true;
    public bool Camera { get; init; } = true;
    public bool Microphone { get; init; } = true;
    public bool ClockTimer {get;init;}=true;
    public bool Stopwatch {get;init;}=true;
    public bool SleepTimer {get;init;}=true;
    public bool Outputs {get;init;}=true;
    public bool Holidays {get;init;}=true;
    public bool DualDate {get;init;}=true;
    public bool Friday {get;init;}=true;
    public bool Events {get;init;}=true;
    public bool Nowruz {get;init;}
    public bool NextHoliday {get;init;}
    public int Duration {get;init;}=1800;
    public bool Motion {get;init;}=true;
    public static int Privacy(bool camera,bool microphone)=> camera?2:microphone?1:0;
    public static string Remaining(TimeSpan duration) {
        long seconds=(long)Math.Max(0,Math.Ceiling(duration.TotalSeconds));
        return seconds>=3600?$"{seconds/3600}:{seconds/60%60:00}:{seconds%60:00}":$"{seconds/60:00}:{seconds%60:00}";
    }
}
