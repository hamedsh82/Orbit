<div align="center">

<a href="README.md"><img src="https://img.shields.io/badge/%D9%81%D8%A7%D8%B1%D8%B3%DB%8C-393955?style=for-the-badge" alt="فارسی"></a>
<a href="README.en.md"><img src="https://img.shields.io/badge/English-0A84FF?style=for-the-badge" alt="English"></a>

<img src="docs/brand/orbit-128.png" width="82" alt="Orbit">

<h1 dir="ltr">Orbit | A Dynamic Island for Windows</h1>

<p dir="ltr">Pick the next song, check today’s tasks and see your headphone battery in one small island at the edge of your desktop.</p>

<a href="https://github.com/hamedsh82/Orbit/releases/download/v1.2.0/Orbit-1.2.0-Setup.exe"><img alt="Windows installer" src="https://img.shields.io/badge/Download-Windows%20x64-9CB9FF?style=flat-square"></a>
<a href="https://github.com/hamedsh82/Orbit/releases/download/v1.2.0/Orbit-1.2.0-Portable-x64.zip"><img alt="Portable ZIP" src="https://img.shields.io/badge/Portable-ZIP-B9A8FF?style=flat-square"></a>
<a href="https://github.com/hamedsh82/Orbit/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/hamedsh82/Orbit?style=flat-square&label=Latest&color=98DBB0"></a>
<a href="LICENSE"><img alt="Apache 2.0" src="https://img.shields.io/badge/License-Apache%202.0-E5A385?style=flat-square"></a>

<p dir="ltr"><a href="#start">Install</a> · <a href="#planner">Planner</a> · <a href="#music">Music</a> · <a href="#live">Alerts</a> · <a href="#work">Tools</a> · <a href="#faq">Help</a></p>

<a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/orbit.mp4"><img src="docs/motion/highlights.webp" width="100%" alt="Orbit in motion, from albums and planning to alerts and Skydive"></a>

<p dir="ltr"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/orbit.mp4">Watch the full tour · 1 min 24 sec</a></p>

</div>

<div dir="ltr">

Orbit is a free, open-source desktop island. It can shrink to a thin line while you work. Hover over it to bring up the player, planner and tools without switching windows.

Orbit extends the desktop island with its own local player and music library, an Iranian planner, device alerts, Windows Clock integration and Skydive support. Play an album from its cover, follow lyrics and set a sleep timer without leaving the island.

**Built for Persian speakers.** The Solar Hijri planner starts on Saturday, shows Iranian occasions and counts down to Nowruz. Notes, to-dos and lyrics read right to left in Estedad. The main interface and settings use English, with month names such as Mehr and Dey.

<a id="start"></a>

## Install and set up

1. Run the [Windows x64 installer](https://github.com/hamedsh82/Orbit/releases/download/v1.2.0/Orbit-1.2.0-Setup.exe), or extract the [portable ZIP](https://github.com/hamedsh82/Orbit/releases/download/v1.2.0/Orbit-1.2.0-Portable-x64.zip) and open `Orbit.exe` inside the Orbit folder. The .NET runtime is included.
2. Right-click the island and open **Settings**. Under **Collapsed view**, choose a floating capsule, an edge-mounted notch or a slim indicator. Pick which widgets to show.
3. In **Solar Extras**, select a sample and click **Preview**. You can turn each type of alert on or off separately.

<a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/tour.mp4"><img src="docs/motion/tour.webp" width="100%" alt="From a thin indicator to the capsule and expanded music player"></a>

<a id="planner"></a>

## Plan your day in the Solar Hijri calendar

<a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/planner.mp4"><img src="docs/motion/planner.webp" width="100%" alt="Selecting a day in Farvardin 1406 and completing a Nowruz task"></a>

Select a date in **Planner**. Use **Events**, **To-dos** or **Note** to add an entry. The list scrolls to your newest task. Click **Today** to return from any other date.

- Change the calendar and first weekday under **Events and to-dos**.
- Under **Solar Extras → Iranian calendar**, choose whether to display Gregorian dates, Friday colors, holidays, cultural and religious occasions and countdowns.
- The next-holiday countdown starts tomorrow and skips Thursdays and Fridays. Year-specific lunar dates cover **1405 and 1406**. For other years, check lunar dates against an official calendar.

<a id="music"></a>

## From your music folder to the playback queue

<table dir="ltr"><tr><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/albums.mp4"><img src="docs/motion/albums.webp" width="100%" alt="Browse album covers and start an album"></a></td><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/queue.mp4"><img src="docs/motion/queue.webp" width="100%" alt="Select a track in the playback queue"></a></td></tr></table>

Choose a folder in **Settings → Music → Style → Local Library → + Add folders**. Once the track count updates, choose **Local Music** from the source menu. Click a cover to play its album. Scroll over the album or queue row to move through it.

- Browse the **library** by artist, album or folder. Use search, favorites, playlists and Smart Mixes to find tracks.
- The **queue** shows previous and upcoming tracks alongside the player. Select any track to jump to it, or change the order with repeat and smart shuffle.
- **Resume** remembers the track, queue and position. Auto-play is off by default. **Solar Recap** shows listening statistics stored on your device.

<table dir="ltr"><tr><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/lyrics.mp4"><img src="docs/motion/lyrics.webp" width="100%" alt="Synchronized Persian lyrics"></a></td><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/output.mp4"><img src="docs/motion/output.webp" width="100%" alt="Audio output selection and sleep timer"></a></td></tr></table>

For **synchronized lyrics**, put a matching UTF-8 file next to the track, such as `Orbit.lrc` beside `Orbit.mp3`. Embedded lyrics work too. Reopen the track. The lyrics button appears only when readable lyrics are available.

In **Local playback**, choose gapless playback, crossfade up to 12 seconds and volume normalization. Orbit can pause when headphones disconnect or another app starts playing. The sleep timer stops playback after your chosen interval. Switching audio output changes the default Windows playback device for other apps too.

To control another player, select it from the source menu. Pause and resume are available while that player exposes a controllable Windows media session.

<p align="center"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/orbit.mp4">Watch the full tour · 1 min 24 sec</a></p>

<a id="live"></a>

## Live alerts and privacy

<table dir="ltr"><tr><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/alerts.mp4"><img src="docs/motion/alerts.webp" width="100%" alt="Volume, brightness and charging alerts"></a></td><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/privacy.mp4"><img src="docs/motion/privacy.webp" width="100%" alt="Green camera and red microphone indicators"></a></td></tr></table>

- Watch volume and brightness changes, charging, USB drive and headset connections. Brightness and battery readings depend on the device and driver.
- Set separate alerts for input language, Caps Lock, copying, microphone mute and playback changes from headset controls.
- Camera and microphone use trigger a brief alert followed by one dot. **Green** indicates the camera and takes priority when both are active. **Red** indicates microphone use alone. Detection depends on Windows reporting. The indicator records no audio or video.

<a id="work"></a>

## Coding and everyday tools

<a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/skydive.mp4"><img src="docs/motion/skydive.webp" width="100%" alt="Notch and capsule moving aside when Codex Skydive overlaps Orbit"></a>

**New in 1.2** Orbit moves aside when the Codex Skydive capsule overlaps it. When Skydive closes, Orbit returns directly to the state for the current window. The notch slides toward the display edge and the capsule folds into its center.

<table dir="ltr"><tr><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/usage.mp4"><img src="docs/motion/usage.webp" width="100%" alt="Codex and Claude quotas"></a></td><td width="50%"><a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/system.mp4"><img src="docs/motion/system.webp" width="100%" alt="System load, weather and device batteries"></a></td></tr></table>

Choose providers in **Quotas and usage**. Provider integrations and automatic quota sync start disabled. Some require a local sign-in or separate permissions. Use **System monitor**, **Device batteries** and **Weather** for CPU and RAM readings, accessory charge and local conditions.

<a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/tools.mp4"><img src="docs/motion/tools.webp" width="100%" alt="Clipboard, notifications and Windows Clock"></a>

Keep a running **Windows Clock** timer or stopwatch open, or switch it to compact view. Orbit may lose access to the time if Windows suspends Clock.

Clipboard recording and notification history start disabled. Copy confirmation works without storing clipboard contents. Explore **Clipboard and file transfer** and **Notices** for transfers and history. [First-launch settings](docs/defaults.md)

<details>
<summary>See the in-app planner, library and queue</summary>

![Planner](docs/gallery/planner.png)

![Music library](docs/gallery/library.png)

![Album Carousel and Queue](docs/gallery/orbit-queue.png)

</details>

<a id="faq"></a>

## Updates and troubleshooting

- **Missing music?** Check folder permissions and click **Rescan**. Some formats depend on installed Windows codecs.
- **Two islands?** Exit the other app from the system tray and check both startup settings.
- **Looking for an update?** Use **Settings → About → Orbit** or [open the latest release](https://github.com/hamedsh82/Orbit/releases/latest).
- **Backing up?** Choose **Exit Orbit** in the tray before copying `%LOCALAPPDATA%\Orbit` and any relocated data folders. Keep backups private.

[Report a bug or suggest a feature](https://github.com/hamedsh82/Orbit/issues) · [Build from source](docs/BUILD.md) · <a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/motion/orbit.mp4">Watch the full tour · 1 min 24 sec</a>

Select a preview for its silent **Full HD** video with Persian captions. The animations recreate the interface with sample data and the tracks’ original cover art. Artwork belongs to its respective rights holders.

## Project and licensing

Orbit is an independent fork of [BrimDeck 1.4.3](https://github.com/MoFeng2223/BrimDeck/tree/v1.4.3) by MoFeng2223 and contributors. It has separate installation and data folders.

The system monitor incorporates work from [ftop](https://github.com/Nongfsq/ftop). Weather artwork derives from [bilibili-margin](https://github.com/jiuyang5354/bilibili-margin) and Weather Widget by vijayksingh. Third-party icons and marks belong to their respective owners. Orbit is independently maintained.

Orbit bundles [Estedad Medium](src/BrimDeck/Fonts/Estedad-OFL.txt) and [Iconsax](src/BrimDeck/Licenses/Iconsax.txt) under their respective licenses.

See [LICENSE](LICENSE), [NOTICE](NOTICE), [third-party notices](src/BrimDeck/ThirdPartyNotices.txt) and [component licenses](src/BrimDeck/Licenses). The unmodified TagLibSharp 2.3.0 DLL is replaceable and covered by LGPL 2.1. Corresponding source accompanies the installer. Preserve these files and notices when redistributing.

</div>
