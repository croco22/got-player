# GoT-Player

A small Windows x64 desktop DVD-Video player built with C# WinForms, .NET 10,
LibVLCSharp 3.10.2 and VideoLAN's GPL-enabled LibVLC 3.0.24 engine.
It does not require the VLC application to be installed.

See [INSTALL.md](INSTALL.md) for Windows and Linux installation/uninstallation
steps and required system components.

## Interface And Language Defaults

The window title is **GoT-Player f&#252;r Ruth und Philipp &#x2764;&#xFE0F;**.
The interface is English, with a compact light toolbar, graphite video surface,
accent play button and keyboard-accessible sliders. The personal title is kept
exactly as requested. DVD menu labels authored on the disc are separate from
the application's interface language.

Every time a DVD is opened, the player requests:

- DVD menu language: German (`menu-language=de`).
- Audio language: English (`audio-language=en`).
- Subtitles: English, enabled when an identified English subtitle track exists
  (`sub-language=en`, with subtitle rendering enabled).

The same German-menu/English-audio/English-subtitle preferences are applied at
native engine initialization as well as on each media item. The application
interface remains English. These are preferences, not a way to translate DVD
video. With the inserted DVD used for local diagnosis, the app was confirmed
to display `Open DVD` with `en-US` UI culture, while the actual DVD video menu
still displayed `Episodi`, `Lingue` and `Contenuti speciali`. That menu remained
Italian even with English preferences at both engine and media scope. An
English authored menu, if the disc contains one, must be supported by that
disc's navigation; the player cannot translate text embedded in a menu video.

A direct comparison on this same disc confirmed that `menu-language=de`
does produce German menu labels (`Episoden`, `Sprachauswahl`, `Specials`), while
`menu-language=en` produces Italian labels. Inspection of the disc's startup
menu commands explains this: the menu variant defaults to 1 (observed Italian),
the preferred menu-language register is read, and a `de` comparison switches
the menu variant to 2 (observed German). The inspected branch checks `it` and
`de`, but not `en`, so English follows the Italian default. The IFO's single
`en` language-unit tag does not describe the actual visible menu variants.
This verifies a disc-specific fallback, not a general inability to change DVD
menu language. No English menu variant was established by this investigation.

Once the movie starts, language metadata is used to select English tracks by
their real IDs; if a track exposes an English name but no language metadata,
the first English-named track in DVD order is selected. This is attempted once
per DVD title, including tracks that become available after loading. Hovering
over the audio control shows the selected track. DVD menus are not overridden, so their button
highlights remain intact. Manual audio/subtitle selections, including subtitle
Off, take precedence until the DVD is reopened. If a preferred language is
absent or cannot be identified, the disc/engine's fallback remains unchanged;
the app cannot translate the DVD or create missing tracks. Preferences are
built-in defaults for this version and apply automatically on every launch.

## Run

For GitHub release downloads and installation, see [INSTALL.md](INSTALL.md).
The small Windows setup downloads the matching player package from a public
release. The separate offline setup includes everything in one file and works
with private releases as well.

Open `artifacts/SimpleDvdPlayer-win-x64/SimpleDvdPlayer.exe` after local packaging.
Keep the entire folder together, especially its `libvlc/win-x64/plugins` directory.
The portable build includes .NET; there is no installer or system registration.
This is a local development build, not a distribution-ready release.

Create the self-contained Windows installation bundle with:

```powershell
.\run.ps1 -Mode Package
```

For a per-user Windows installation, extract `artifacts/GoT-Player-Windows-x64.zip`
and run this command in PowerShell from the extracted folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\install-windows.ps1
```

It copies the self-contained files under
`%LOCALAPPDATA%\Programs\GoT-Player` and adds a Start menu shortcut; it requires
no administrator access and no separately installed .NET or VLC. Remove it with
`powershell -ExecutionPolicy Bypass -File .\install-windows.ps1 -Uninstall`.

To build and run from this workspace:

```powershell
.\run.ps1
```

## Linux

The Linux desktop port is in `src/GoTPlayer.Linux`. Build a .NET 10 x64 folder
that uses the system runtime with:

```bash
dotnet publish src/GoTPlayer.Linux/GoTPlayer.Linux.csproj \
  -c Release -r linux-x64 --self-contained false \
  -o artifacts/GoT-Player-linux-x64-framework-dependent
./artifacts/GoT-Player-linux-x64-framework-dependent/GoTPlayer.Linux
```

For a local Debian/Ubuntu installation, run `bash run-linux.sh package` to create
`artifacts/GoT-Player_1.0.0_amd64.deb`, then install it with:

```bash
sudo apt install ./artifacts/GoT-Player_1.0.0_amd64.deb
```

APT resolves and installs the declared system packages automatically. Remove
the app with `sudo apt remove got-player`. From the repository root,
`bash run-linux.sh` runs from source, `bash run-linux.sh publish` creates the
framework-dependent folder, and `bash run-linux.sh smoke` checks the desktop UI.

The Linux publish requires **.NET 10 runtime** and the distribution's **system
LibVLC 3**, VLC plugin directories and X11/XWayland libraries. APT installs the
declared runtime packages automatically if they are available from the
configured package sources, including `dotnet-runtime-10.0`,
`libvlc-dev` (the runtime plus native loader symlinks), `vlc-plugin-base`,
`vlc-plugin-video-output`, `libice6` and `libsm6`.
Package names and DVD/CSS availability vary by distribution release.
The app shows an English startup warning if system LibVLC cannot be loaded.

Linux DVD device access is normally restricted to the `cdrom` group. If the
drive appears unavailable, check your distribution's device permissions and
group setup, then sign out and back in after any group change. The app scans
`/dev/dvd` and `/dev/sr*`, detects disc insertion/removal, and opens a single
ready optical disc automatically. Multiple drives can be selected in the
header. Optical drive permissions, DVD navigation plugins and protected-disc
support must be checked on the target Linux machine. A Linux x64 package build
and Avalonia UI/fullscreen smoke test passed here under Ubuntu 24.04 WSLg using
temporary X11 libraries. The native Avalonia video host attached, and the
window stayed open with a clear startup warning when system LibVLC was absent.
This host has no system LibVLC or optical drive, so DVD picture/audio playback
has not been tested under Linux. The Windows build and its Windows-specific
packaging are unchanged.

The helper uses the workspace-local .NET 10 SDK at `.tools/dotnet` when present,
otherwise an installed .NET 10 SDK. `global.json` selects .NET 10 stable SDKs.
Windows 11 x64 is the tested development environment. Other supported .NET 10
Windows x64 versions need separate testing; x86 and ARM64 are not targeted.

## DVD Behavior

- Scan optical drives immediately on launch and every two seconds while open.
- Automatically open a sole newly available DVD-Video disc, following the DVD's
  authored startup sequence. A DVD menu may appear instead of the movie.
- If multiple discs are present at startup, select a drive in **Open DVD**.
- New discs in other drives do not interrupt the active disc.
- Stop, end of playback and playback errors do not trigger automatic retries.
  Play restarts the selected DVD; **Open DVD** also provides explicit retry.
- Removing the active disc stops playback and releases it. Reinsertion is
  detected after an intervening empty/unavailable scan. A complete disc swap
  between scans may not be detected, especially with identical volume labels.
- Empty drives, unsupported data discs, unavailable drives and loading have
  distinct states. Refresh rescans drives; slow spin-up is retried by later scans.

## Controls

The toolbar provides play/pause, stop, previous/next chapter, DVD menu, chapter
selection, audio language, subtitles including Off, volume/mute and fullscreen.
Unavailable actions are disabled. Hover over an icon for its name.
Transport and chapter controls are centered in the toolbar; volume and fullscreen
remain grouped at the right.

| Key | Action |
| --- | --- |
| Space | Play / pause |
| F11 | Toggle fullscreen |
| Escape | Exit fullscreen |
| Arrows, Enter | Navigate / activate DVD menu items |
| Tab | Move between controls |

Arrow keys continue to operate sliders and open menus when those controls have
focus. Native video-thread shortcuts use hooks restricted to this app's video
threads; no global keyboard hooks are installed. Menu return uses dvdnav's menu
title (title 0); disc-specific menu behavior and native-video-focus input still
require a physical-disc test. Playback position is available only when the DVD
reports seek support and duration. Stop releases the DVD; replay starts its
startup sequence rather than resuming the previous position.

## Fullscreen

Fullscreen starts with only the video stage: no title bar, header or transport
controls. Move the mouse inside the active player to reveal the bottom controls.
They hide again after two seconds without movement. Open audio/subtitle/chapter
menus and slider drags keep the controls available until that interaction ends.
Movement outside the player, or while another application is active, does not
reveal the controls.

The controls use an owned overlay window above the native video surface, so
showing and hiding them never resizes or shifts the movie. F11 toggles fullscreen;
Escape exits it. Windowed mode restores the header, controls and previous window
bounds. Loading or error states still appear if no playable video is available.

## Build, Test, Package

```powershell
.\run.ps1 -Mode Test
.\run.ps1 -Mode Smoke
.\run.ps1 -Mode Publish
```

Publish only writes a local self-contained folder under `artifacts/`. It does
not deploy, upload, install, change Windows AutoPlay, or launch on disc insertion
when the app is closed. Single-file publishing and trimming are disabled to
preserve the native engine/plugin layout. NuGet lock files pin resolved packages.

The tests cover startup/insertion, repeated scans, multiple drives, stop/error/end
retry suppression, removal/reinsertion, stale status rejection, DVD-Video structure
checks, cancelled scans and scan serialization. Native smoke mode initializes
the bundled engine, reads its state, changes mute/volume, builds the drive menu,
checks fullscreen restoration and normal/minimum-size layout, then closes.
It also simulates mouse movement and inactivity through the same visibility
logic used by the fullscreen timer, verifies a full-size stage without controls,
checks the overlay cannot resize the stage, and closes directly from fullscreen.
Set `SIMPLEDVD_SCREENSHOT` to an absolute PNG path during smoke mode to capture
normal, minimum-size and fullscreen layouts with the overlay hidden/shown.
Smoke mode does not prove DVD playback.

## Verification Status

- Release build and automated policy/monitor tests pass locally.
- Bundled engine startup and UI shutdown pass without using an installed VLC.
- Normal (1000x650 client area) and minimum (660x440 outer window) layouts inspected.
- GPL package contains `libdvdnav_plugin.dll` and `libdvdread_plugin.dll`.
- The inserted DVD's menu video was rendered and inspected during language
  diagnosis. The app UI was English; the authored DVD menu was Italian despite
  English preferences. This is not a verified fix for that disc's menu language.
- The first implementation had no optical drive connected. During the design
  update, detection of an inserted DVD was verified. Actual unprotected and
  commercial DVD picture/audio, menu mouse/keyboard interaction, seeking,
  automatic and manual language/subtitle changes, USB-drive removal and
  reinsertion remain **unverified**. Test these before relying on the app.
- High-DPI/multiple-monitor behavior and a clean Windows PC without .NET or VLC
  installed still need physical testing. Native smoke tests are not substitutes.
- The optical drive was not available during this latest audio/layout update, so
  the inserted DVD's movie audio track could not be rechecked physically.

Commercial DVD playback is not guaranteed. Disc condition, bundled capabilities,
drive firmware/region restrictions and applicable law can affect playback. No
drive-region changes or extra protection libraries are installed automatically.
The presence of DVD plugins alone does not establish protected-disc compatibility.
There is no Blu-ray, DVD-Audio, data-disc media browser, streaming, ripping or
media library support.

## Diagnostics And Licensing

Errors are recorded locally in `%LOCALAPPDATA%/SimpleDvdPlayer/player.log`, with
bounded size. Nothing is uploaded; no telemetry is implemented by this app.
Logs can include drive paths and exception details, not copied DVD content.

The DVD-capable engine is the user-approved GPL-enabled package. The standard
LGPL-only package was tested and found to omit DVD plugins. See
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and `licenses/` for upstream
notices and license texts. Do not redistribute this development bundle until
the original application license and all component/source obligations have
been reviewed. No license for the original application is selected here.
