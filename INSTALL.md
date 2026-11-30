# GoT-Player Installation

Der Player wird als Windows-Installer und als Debian/Ubuntu-Paket bereitgestellt. Der Player selbst verwendet keine externen Dienste.

## Windows 10/11, x64

1. Lade `GoT-Player-Windows-x64-Setup.exe` und `GoT-Player-Windows-x64-payload.zip` aus demselben GitHub-Release in denselben Ordner herunter.
2. Starte die Setup-Datei. Der Installer prüft die SHA-256-Prüfsumme des ZIP-Pakets und installiert dessen Inhalt.

Die App wird standardmäßig unter `%LOCALAPPDATA%\Programs\GoT-Player` installiert und erscheint im Startmenü. Administratorrechte sowie eine separate Installation von .NET oder VLC sind nicht erforderlich. Das ZIP-Paket enthält .NET und LibVLC. Entfernen lässt sich der Player über die Windows-Einstellungen unter installierten Apps.

Der Installer ist nicht digital signiert; Windows SmartScreen kann deshalb eine Warnung anzeigen. Nur Releases aus dem vertrauenswürdigen Projekt-Repository verwenden.

## Debian/Ubuntu, amd64

Lade `GoT-Player_<Version>_amd64.deb` aus dem GitHub-Release herunter und installiere es, zum Beispiel:

```bash
sudo apt install ./GoT-Player_1.0.0_amd64.deb
```

APT installiert die im Paket deklarierten Abhängigkeiten aus den konfigurierten Paketquellen. Diese müssen insbesondere `dotnet-runtime-10.0` anbieten. Ist das Paket nicht verfügbar, muss zunächst eine für die jeweilige Distribution und Version geeignete .NET-Paketquelle eingerichtet werden: [Microsoft: .NET unter Linux installieren](https://learn.microsoft.com/dotnet/core/install/linux). Danach erscheint **GoT-Player für Ruth und Philipp** im Anwendungsmenü. Entfernen kannst du die App mit:

```bash
sudo apt remove got-player
```

Das Paket enthält weder die .NET-Laufzeit noch LibVLC; beides wird über APT installiert. VLC als Desktop-App musst du nicht zusätzlich installieren. Das Linux-Paket benötigt eine kompatible x64-Distribution mit glibc. LibVLC 3, Videoausgabe-Plugins und X11/XWayland-Laufzeitbibliotheken sind Systemvoraussetzungen und werden durch APT verwaltet.

Für DVD-Zugriff kann dein Benutzer Mitglied der Gruppe `cdrom` sein müssen. Prüfe bei einem nicht verfügbaren Laufwerk die Geräteberechtigungen deiner Distribution und melde dich nach einer Gruppenänderung neu an. Das Paket installiert oder ändert keine Gruppenberechtigungen.

## DVD-Hinweis

Die Installation garantiert keine Wiedergabe jeder kommerziellen DVD. DVD-Navigations-/CSS-Unterstützung, Laufwerksregion, Rechte und Disc-Kompatibilität hängen von der jeweiligen Linux-Distribution, ihren Paketen und dem Laufwerk ab. Diese Version wurde unter WSLg auf die Oberfläche geprüft; DVD-Bild und -Ton wurden auf einem echten Linux-System noch nicht getestet.

## Pakete Neu Erstellen

Für ein lokales Windows-Offline-Paket mit .NET 10 SDK:

```powershell
.\run.ps1 -Mode Package
```

Für das Debian-Paket unter Linux mit .NET 10 SDK und `dpkg-deb`:

```bash
bash run-linux.sh package
```

## GitHub-Releases

Ein Versions-Tag wie `v1.0.0` startet den Workflow unter `.github/workflows/release.yml`: Er testet und baut Windows, baut das Debian-Paket und veröffentlicht beide zusammen mit dem Windows-Nutzdatenpaket als Release. Bei einem privaten Repository müssen sich Benutzer für den Download bei GitHub anmelden und Zugriff haben. Veröffentlichte Nutzdaten dürfen nachträglich nicht verändert werden, da der Installer eine feste Prüfsumme erwartet. GitHub Actions benötigen Schreibrechte für Releases.

Für einen lokalen Release-Build des Windows-Installers werden .NET 10 SDK und Inno Setup 7 benötigt:

```powershell
.\packaging\windows\build-release.ps1 -Version 1.0.0 -InnoCompiler 'C:\Pfad\zu\Inno Setup 7\ISCC.exe'
```

Der Installer benötigt die exakt mit ihm gebaute ZIP-Datei im selben Ordner.
