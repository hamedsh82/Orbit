// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras — BrimDeck settings page
using System.Windows;
using System.Windows.Controls;
using BrimDeck.Core;

namespace BrimDeck;

public sealed partial class SettingsWindow
{
    private const int SolarPage = 26;
    private void SolarPageView()
    {
        SolarOptions Opt() => S.SolarExtras;
        void Set(Func<SolarOptions,SolarOptions> change) =>
            Change(s => s.SolarExtras = change(s.SolarExtras), DeckRefresh.All);
        FrameworkElement Switch(string label, bool active, Func<SolarOptions,bool,SolarOptions> change, string? tip=null)
            => Toggle(label, active, on => Set(o => change(o,on)), help: tip);
        void Note(string words)
        {
            var text = TextLine(words,12,TextSecondary);
            text.TextWrapping=TextWrapping.Wrap; text.Margin=new Thickness(0,0,0,18);
            _content.Children.Add(text);
        }
        var x = Opt();
        Note("Short signals on the collapsed island. Your regular layout returns after each alert. Preview uses sample data.");
        Group(Switch("Enable Solar Extras",x.Enabled,(o,v)=>o with {Enabled=v}),
            Switch("Animate alerts",x.Motion,(o,v)=>o with {Motion=v},"Follows Orbit and Windows motion preferences."),
            SliderRow("Alert duration",x.Duration,800,4000,100,"ms",v=>Set(o=>o with {Duration=(int)v})));
        int sample = 0;
        Group(Row("Preview", ProfileCombo("Preview", SolarHub.Samples.Select(a=>a.Name).ToList(),0,i=>sample=i,194)),
            Row("Show on the island",ActionButton("Preview",()=> _app.Extras?.Preview(sample),true)));
        SectionTitle("Music");
        Group(Switch("Sleep timer",x.SleepTimer,(o,v)=>o with {SleepTimer=v},"Choose a duration on the Music page. Only the selected player is paused."),
            Switch("Audio output switcher",x.Outputs,(o,v)=>o with {Outputs=v},"Choose a playback device on the Music page. Windows routes apps using its default output."));
        SectionTitle("Windows Clock");
        Group(Switch("Timer",x.ClockTimer,(o,v)=>o with {ClockTimer=v}),
            Switch("Stopwatch",x.Stopwatch,(o,v)=>o with {Stopwatch=v}),
            Row("Windows Clock",ActionButton("Open Clock",SolarClock.Open)));
        Note("Leave the timer or stopwatch page open, or use compact view. Solar mirrors a readable running clock. Paused, closed and hidden controls may be unavailable.");
        SectionTitle("Iranian calendar");
        Group(Switch("Official holidays",x.Holidays,(o,v)=>o with {Holidays=v}),
            Switch("National and religious events",x.Events,(o,v)=>o with {Events=v}),
            Switch("Gregorian date beside Solar Hijri",x.DualDate,(o,v)=>o with {DualDate=v}),
            Switch("Highlight Fridays",x.Friday,(o,v)=>o with {Friday=v}),
            Switch("Days until Nowruz",x.Nowruz,(o,v)=>o with {Nowruz=v}),
            Switch("Next public holiday",x.NextHoliday,(o,v)=>o with {NextHoliday=v},"Ignores Thursdays and Fridays. Counts from tomorrow."));
        Note("Open Planner to see the selected date and events. Lunar dates are year-specific. Hover over a day for its details.");
        SectionTitle("Devices & controls");
        Group(Switch("Headphones & earbuds",x.Headset,(o,v)=>o with {Headset=v},"Name and battery when a supported device reports its charge."),
            Switch("USB drives",x.Usb,(o,v)=>o with {Usb=v},"New removable drives with a drive letter. Shows the volume label and free space."),
            Switch("Charger connected",x.Charger,(o,v)=>o with {Charger=v}),
            Switch("System volume",x.Volume,(o,v)=>o with {Volume=v},"Animated level for the default playback device."),
            Switch("Display brightness",x.Brightness,(o,v)=>o with {Brightness=v},"For displays that send Windows brightness events, usually laptop panels."));
        SectionTitle("Keyboard & clipboard");
        Group(Switch("Caps Lock",x.Caps,(o,v)=>o with {Caps=v}),
            Switch("Input language",x.Layout,(o,v)=>o with {Layout=v},"Shows the foreground app’s keyboard language, such as FA or EN."),
            Switch("Copy confirmation",x.Copy,(o,v)=>o with {Copy=v},"Shows a checkmark without reading clipboard contents. Replaces Orbit’s copy banner while on."));
        SectionTitle("Privacy indicators");
        Group(Switch("Microphone muted",x.Mute,(o,v)=>o with {Mute=v},"Default Windows recording device. App-specific mute buttons may not change it."),
            Switch("Camera in use  ·  green",x.Camera,(o,v)=>o with {Camera=v}),
            Switch("Microphone in use  ·  red",x.Microphone,(o,v)=>o with {Microphone=v}));
        Note("Camera takes priority. A single green dot turns red if only the microphone remains active. No audio or video is recorded. Some drivers do not report activity.");
    }
}
