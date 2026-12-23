<p align="center"><img src="docs/brand/orbit-128.png" width="72" alt="Orbit"></p>

<h1 align="center">Orbit</h1>
<p align="center">Music, time and live alerts in a single island for Windows.</p>

<p align="center"><a href="README.fa.md">فارسی</a> · <a href="https://github.com/hamedsh82/Orbit/releases/tag/v1.0.0">Download Orbit 1.0.0</a> · <a href="https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/gallery/orbit-tour.mp4">Watch the 34-second tour</a> · <a href="docs/BUILD.md">Build from source</a></p>

![Orbit overview](docs/gallery/hero.png)

**Windows x64 · 1.0.0 · Apache 2.0**

Orbit is an independent edition of [BrimDeck 1.4.3](https://github.com/MoFeng2223/BrimDeck/tree/v1.4.3), maintained by [hamedsh82](https://github.com/hamedsh82). It pairs the upstream desktop island with offline music playback, a Solar Hijri planner, Windows Clock status and compact device alerts. The two apps have separate installation folders, startup entries and user data.

## Start in three minutes

1. Open [Releases](https://github.com/hamedsh82/Orbit/releases) and download **Orbit-1.0.0-Setup.exe** and **SHA256SUMS.txt**. GitHub’s automatically generated source archive is for developers.
2. In PowerShell, from the download folder, run `Get-FileHash .\Orbit-1.0.0-Setup.exe -Algorithm SHA256`. Compare the complete result with the matching line in SHA256SUMS.txt. This installer is unsigned. Stop if the hash differs or Windows flags the file. Do not disable your security tools.
3. Run Setup for the current user. Windows 11 x64 is the primary target. The minimum configured Windows build is 19041. Features that depend on newer APIs, drivers or individual players may vary. The installer includes the .NET runtime.
4. Open **Orbit** from Start. Hover over the island at the top center. Right-click for Settings. The notification-area menu also opens Settings and provides **Exit Orbit**. If BrimDeck is open, exit one instance to avoid overlapping islands.
5. For the floating shape, open **Settings → Collapsed view → Capsule**. The first launch uses **Notch**, automatic width, 350 ms hover delay, 700 ms close delay and a dark panel. Choose **Indicator** for a thin line. **Expanded view** controls pages, order and opening behavior.

## See it in motion

![Orbit feature tour using demo data](docs/gallery/orbit-tour.gif)

[Watch the 34-second silent tour in HD](https://github.com/hamedsh82/Orbit/raw/refs/heads/main/docs/gallery/orbit-tour.mp4) · [Download the installer](https://github.com/hamedsh82/Orbit/releases/download/v1.0.0/Orbit-1.0.0-Setup.exe)

The tour combines Orbit’s rendered player and planner with animated previews. Track names and credits come from real recordings. All cover designs were made for this demo. The video contains no recording audio, original album covers or personal calendar entries.

## At a glance

| Music & weather | Upcoming event |
|:---:|:---:|
| ![Now playing](docs/gallery/mini3.gif) | ![Meeting](docs/gallery/mini0.gif) |

| Device batteries | System load |
|:---:|:---:|
| ![Battery](docs/gallery/mini2.gif) | ![CPU & RAM](docs/gallery/mini4.gif) |

These animations illustrate combinations of widgets. Choose the ones you want in **Collapsed view**.

<details><summary>More compact layouts from the original project</summary>

Original [BrimDeck screenshots](https://github.com/MoFeng2223/BrimDeck/tree/v1.4.3) by MoFeng2223 and contributors. Appearance varies by configuration.

![Clock faces](docs/en-US/images/compact-clock.png)

![Battery status](docs/en-US/images/compact-devices.png)

![System monitor](docs/en-US/images/compact-monitor.png)

</details>

## Local Music

| Sarmastam | Asemane Abri |
|:---:|:---:|
| ![Player](docs/gallery/playing.png) | ![Player with blue cover](docs/gallery/abri.png) |

**Set up a library.** Open **Settings → Music → Style → Local Library → + Add folders**, choose a music folder and wait for the song count to update. Pick **Local Music** from the source menu on the Music page. Press Play or open the library grid. Use **Rescan** if an external drive reconnects or album tags change.

- Scanning recognizes MP3, FLAC, WAV, AIF/AIFF, M4A, AAC, OGG, Opus, WMA and M4B. Playback depends on the codecs available to Windows. Protected tracks may not play.
- Select an artist or album to filter the library. Songs, Artists, Albums, Favorites and Playlists are visible by default. **More** opens recent additions, recent plays, folders, genres and Smart Mixes. Use search, sort and direction controls to narrow a list.
- Click the heart to save a favorite. Right-click the cover for track actions. Drag the position bar to seek. Use the queue, repeat and smart shuffle controls to change playback order. Local playback can remember the selected source, queue, track and position while starting paused.
- Put a UTF-8 LRC file beside its matching track, for example `Orbit.mp3` and `Orbit.lrc`. Lines such as `[00:12.50]Morning light` follow playback. Embedded lyrics are also supported. Reopen the track after adding lyrics. The lyrics button stays hidden when no readable lyrics are available.
- **Local playback** has gapless playback, crossfade from 0 to 12 seconds, normalization and media focus. By default, another player taking focus or unplugging headphones pauses local playback. Auto-play and reconnect playback are off. Use the clock icon for sleep and the output icon to change the Windows default playback device. This can affect other apps.
- Listening statistics stay on the device. Open **Solar Recap** from the library to see activity by period. External players use Windows media sessions. Pause and resume work while the player keeps a controllable session open.

![Library with custom artwork](docs/gallery/library.png)

| Search | Artist view |
|:---:|:---:|
| ![Search](docs/gallery/search.png) | ![Artist](docs/gallery/artist.png) |

## Planner

![Solar Hijri planner with Gregorian and occasion badges](docs/gallery/planner.png)

Open **Planner** to see a Saturday-first Solar Hijri month, events, to-dos and notes. Select another date and click **Today** to return. **Settings → Events and to-dos** changes the calendar and first weekday. Solar months use Latin spellings such as Mehr and Dey. The language of the documentation is independent of the application interface.

**Solar Extras → Iranian calendar** controls Friday coloring, holidays, cultural and religious occasions, the Gregorian date and countdowns. The next-holiday counter starts tomorrow and skips Thursdays and Fridays. Fixed dates are separate from year-specific lunar dates. The latter cover **1405 and 1406**. For years outside this coverage, verify dates against an official calendar before making plans.

![Nowruz events on the first day of Farvardin](docs/gallery/nowruz.png)

## Live activities

Choose **Settings → Solar Extras**, pick a sample, then click **Preview**. Set duration and motion independently of the switches for each event.

| Signal | Behavior |
|---|---|
| Camera and microphone | A short alert, then one dot. Green takes priority while the camera is active. Red indicates microphone use alone. Detection depends on the device and Windows reporting. The indicator does not record audio or video. |
| Windows Clock | Open the running Timer or Stopwatch in Clock, or use compact view. Suspended or hidden controls can become unreadable. Orbit mirrors an available clock. |
| Power and devices | Charging, supported headset battery levels and newly mounted USB drives with a letter. |
| Controls | Volume, supported laptop brightness, Caps Lock, input language, copy confirmation and the default microphone’s mute status. |

| Capsule | Notch |
|:---:|:---:|
| ![Volume](docs/gallery/volume.gif) | ![Timer](docs/gallery/timer.gif) |
| ![Brightness](docs/gallery/sun.gif) | ![USB drive](docs/gallery/drive.gif) |
| ![Power](docs/gallery/charge.gif) | ![Camera](docs/gallery/camera.gif) |
| ![Headphones](docs/gallery/buds.gif) | ![Clipboard](docs/gallery/copy.gif) |
| ![Stopwatch](docs/gallery/watch.gif) | ![Keyboard](docs/gallery/keys.gif) |

Animated examples use Orbit preview cards and simulated timing. No camera, microphone or clipboard data was captured.

## Customize and protect your data

- **Quotas and usage** lets you configure providers. Provider entries and automatic quota sync start disabled. Only enable integrations you intend to use. Some upstream features require an account, local sign-in, a helper or Windows permission.
- **System monitor** shows device readings. **Device batteries** needs support from the accessory. **Weather** needs a city or explicit location selection and a network connection. **Clipboard and file transfer**, **Notices**, **Agents** and **Mailboxes** are separate settings.
- Startup registration, clipboard recording, notification history, mail image loading and automatic location are off in the initial profile. The copy tick can still react to a clipboard change without storing its contents. See the [complete setting review](docs/defaults.md).
- Application data normally lives in `%LOCALAPPDATA%\Orbit`. Local music state lives in `LocalMusic\library.db`. Exit Orbit before backing up the whole folder, including any moved data folders. Treat backups as private. Restoring protected credentials on another machine may require signing in again.

## Updates and troubleshooting

Open **Settings → About → Orbit** to check for stable releases. Orbit reads the public update manifest from this repository and verifies the downloaded installer against its SHA-256 digest. If GitHub is unreachable, use [Releases](https://github.com/hamedsh82/Orbit/releases) and install the verified package in the same folder. To uninstall, use **Installed apps → Orbit → Uninstall**. Leave the data deletion checkbox clear to keep your profile.

| Symptom | First check |
|---|---|
| Two islands overlap | Exit BrimDeck or Orbit. Check both startup settings. |
| No songs or missing lyrics | Check folder permissions, supported codecs and matching filenames. Rescan, then select the track again. |
| An external player cannot resume | Reopen the player and start a track so Windows exposes its media session. |
| No device alert | Test **Solar Extras → Preview** first, then check the device, permission and driver. |
| Update check fails | Check access to GitHub and open the latest release manually. |

Report reproducible issues [here](https://github.com/hamedsh82/Orbit/issues). Include the Orbit version, Windows build, display scale and steps. Redact personal paths, account details and notification content.

## Credits and licensing

Based on BrimDeck by MoFeng2223 and contributors. The system monitor incorporates work from [ftop](https://github.com/Nongfsq/ftop). Weather artwork derives from [bilibili-margin](https://github.com/jiuyang5354/bilibili-margin) and Weather Widget by vijayksingh. Third-party icons and marks belong to their respective owners. Orbit is independently maintained.

See [LICENSE](LICENSE), [NOTICE](NOTICE), [third-party notices](src/BrimDeck/ThirdPartyNotices.txt) and [component licenses](src/BrimDeck/Licenses). The unmodified TagLibSharp 2.3.0 DLL is replaceable and covered by LGPL 2.1. Corresponding source accompanies the installer. Preserve these files and notices when redistributing.
