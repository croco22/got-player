# GoT-Player Installation

Der Player wird als Windows-Installer und als Debian/Ubuntu-Paket bereitgestellt. Bei der Installation können Komponenten aus dem Internet heruntergeladen werden; der Player selbst verwendet keine externen Dienste.

## Windows 10/11, x64

Für die Installation mit nur einer Datei gibt es zwei Möglichkeiten:

- `GoT-Player-Windows-x64-Offline-Setup.exe` enthält den vollständigen Player und funktioniert auch mit einem privaten Repository ohne weitere Downloads. Zum Herunterladen aus einem privaten Repository ist eine Anmeldung mit Zugriff erforderlich.
- `GoT-Player-Windows-x64-Setup.exe` ist kleiner und lädt das passende Paket bei der Installation aus einem öffentlichen GitHub-Release herunter. Eine Internetverbindung ist erforderlich; der Installer prüft die SHA-256-Prüfsumme.

Alternativ kann `GoT-Player-Windows-x64-payload.zip` aus demselben Release im selben Ordner wie der kleine Installer liegen. Dann verwendet dieser das lokale Paket, beispielsweise für ein privates Repository.

Die App wird standardmäßig unter `%LOCALAPPDATA%\Programs\GoT-Player` installiert und erscheint im Startmenü. Administratorrechte sowie eine separate Installation von .NET oder VLC sind nicht erforderlich. Das Player-Paket enthält .NET und LibVLC und ist deutlich größer als der kleine Online-Installer. Entfernen lässt sich der Player über die Windows-Einstellungen unter installierten Apps.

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

Ein Versions-Tag wie `v1.0.0` startet den Workflow unter `.github/workflows/release.yml`: Er testet und baut die Windows-Installer, baut das Debian-Paket und veröffentlicht sie zusammen mit dem Windows-Nutzdatenpaket als Release. Bei einem privaten Repository müssen sich Benutzer für den Download bei GitHub anmelden und Zugriff haben. Veröffentlichte Nutzdaten dürfen nachträglich nicht verändert werden, da der kleine Installer eine feste Prüfsumme erwartet. GitHub Actions benötigen Schreibrechte für Releases.

Für einen lokalen Release-Build des Windows-Installers werden .NET 10 SDK und Inno Setup 7 benötigt:

```powershell
.\packaging\windows\build-release.ps1 -Repository owner/repository -Version 1.0.0 -InnoCompiler 'C:\Pfad\zu\Inno Setup 7\ISCC.exe'
```

Der automatische Download funktioniert, sobald die exakt mit diesem Installer gebaute ZIP-Datei im passenden öffentlichen Release verfügbar ist. Alternativ kann sie im selben Ordner wie der Installer bereitgestellt werden.
