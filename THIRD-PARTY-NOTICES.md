# Third-Party Notices

This is a local development build. These notices are not a complete license
audit or a source-code offer. No license for the original application has been
selected. Do not distribute the combined application until all applicable
license, copyright-notice and corresponding-source obligations are satisfied.

## Playback Engine

- **LibVLCSharp / LibVLCSharp.WinForms 3.10.2**: VideoLAN contributors,
  LGPL-2.1-or-later. Source: <https://code.videolan.org/videolan/LibVLCSharp>
  (3.x branch; use the corresponding release for exact source).
- **VideoLAN.LibVLC.Windows.GPL 3.0.24**: official VideoLAN native distribution,
  package license GPL-2.0-or-later. This is deliberately the GPL-enabled build;
  it contains DVD navigation and DVD reading plugins absent from the standard
  LGPL-only NuGet package. Package and license declaration:
  <https://www.nuget.org/packages/VideoLAN.LibVLC.Windows.GPL/3.0.24>
- LibVLC core and individual codecs/plugins have their own upstream licenses.
  A NuGet package license label does not replace reviewing the licenses of the
  actual bundled components. Source/build information:
  <https://code.videolan.org/videolan/libvlc-nuget> and
  <https://www.videolan.org/vlc/download-sources.html>
- DVD libraries: <https://www.videolan.org/developers/libdvdnav.html>
  and <https://www.videolan.org/developers/libdvdcss.html>
  Plugin filenames alone do not prove which protection libraries were statically
  linked or their runtime compatibility. No separate libdvdcss binary has been
  acquired by this project, and protected-disc support remains unverified.

Full GPL version 2 and LGPL version 2.1 texts are included in `licenses/` from
GNU's official license publications. The "or later" permissions in upstream
licenses remain applicable. Before any redistribution, determine a compatible
application license, retain all required notices, and provide corresponding
source/build material (including dependencies and modifications where required)
using a method permitted by those licenses. The URLs above alone are not a
written source offer or proof of compliance. Check applicable DVD playback law
and distribution restrictions for your jurisdiction.

## .NET And Windows

The self-contained build includes Microsoft's .NET 10 Windows Desktop runtime.
.NET runtime source and notices: <https://github.com/dotnet/runtime> and
<https://github.com/dotnet/winforms>. Microsoft .NET components are generally MIT
licensed and include third-party dependencies; runtime notice material is
included under `licenses/`. Review the exact published runtime's notices when
distributing or updating. Keep the runtime serviced when distributing a
self-contained build.

Interface symbols use the Windows-installed Segoe Fluent Icons font. No Windows
font files, VLC logo, or VLC application branding are redistributed here.

## Linux Desktop Port

The Linux UI uses Avalonia 11.3.13 (MIT) and LibVLCSharp.Avalonia 3.10.2
(LGPL-2.1-or-later). Avalonia's dependencies and notices are restored from NuGet.
The Linux UI dependency graph pins the patched Tmds.DBus.Protocol 0.21.3 release
to address GHSA-xrw6-gwf8-vvr9 in Avalonia 11.3.13's older transitive version.
The Linux app loads LibVLC and DVD plugins from the host distribution rather
than bundling them. Their licenses and source obligations depend on the exact
installed packages; review them before redistribution. The Linux app requires
a compatible LibVLC 3 installation.

## Development-Only Dependencies

xUnit.net (Apache-2.0), its Visual Studio test adapter (Apache-2.0), and Microsoft
Test SDK (MIT) are used only by the test project. Their exact resolved versions
are recorded in that project's NuGet lock file. They are not included in the
published player folder. NuGet package authors retain their copyrights.
