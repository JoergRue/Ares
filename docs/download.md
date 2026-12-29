# Download

[Überblick](index.md) · [Funktionen](features.md) · [Screenshots](screenshots.md) · [Download](download.md) · [Hilfe](hilfe/Start.md) · [Support](support.md) · [Links](links.md) · [English](en/download.md)

Hier gibt es die [Programme](#programme) und ein paar [Geräusch-Szenarien](#szenarien).

## Programme

Die aktuelle Version ist **4.0.0**; die Dateien gibt es hier und bei **[GitHub unter „Releases“](https://github.com/JoergRue/Ares/releases/latest)**. Welche Änderungen jede Version gebracht hat, steht in der [Liste der Änderungen](https://github.com/JoergRue/Ares/blob/master/ChangeLog_de.txt).

Ares ist freie Software unter der [GNU General Public License](https://www.gnu.org/licenses/gpl-2.0.html). Die Programme bringen alles mit, was sie brauchen; .NET muss nicht installiert sein.

| Datei | Für |
|---|---|
| [`Ares-4.0.0-Setup.exe`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/Ares-4.0.0-Setup.exe) | Windows 10 und 11 (64 Bit): Installation von Editor und Player |
| [`Ares-4.0.0-win-x64-portable.zip`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/Ares-4.0.0-win-x64-portable.zip) | Windows: [portable Version](#portable) |
| [`ares_4.0.0_amd64.deb`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares_4.0.0_amd64.deb), [`ares-4.0.0-1.x86_64.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares-4.0.0-1.x86_64.rpm) | Linux auf PCs (x86-64): Paket für Debian/Ubuntu bzw. Fedora/openSUSE |
| [`ares_4.0.0_arm64.deb`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares_4.0.0_arm64.deb), [`ares-4.0.0-1.aarch64.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares-4.0.0-1.aarch64.rpm) | Linux auf ARM mit 64 Bit, z. B. Raspberry Pi 4 und 5 mit 64-Bit-System |
| [`ares_4.0.0_armhf.deb`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares_4.0.0_armhf.deb), [`ares-4.0.0-1.armv7hl.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/ares-4.0.0-1.armv7hl.rpm) | Linux auf ARM mit 32 Bit, z. B. ältere Raspberry Pi |
| [`Ares-4.0.0-linux-x64-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/Ares-4.0.0-linux-x64-portable.tar.gz) | Linux auf PCs (x86-64): [portable Version](#portable) |
| [`Ares-4.0.0-linux-arm64-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/Ares-4.0.0-linux-arm64-portable.tar.gz) | Linux auf ARM mit 64 Bit: [portable Version](#portable) |
| [`Ares-4.0.0-linux-arm-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.0.0/Ares-4.0.0-linux-arm-portable.tar.gz) | Linux auf ARM mit 32 Bit: [portable Version](#portable) |

Den **Controller** braucht man nicht herunterzuladen: Der Player liefert ihn an jeden Browser im lokalen Netzwerk aus. Für Android gibt es außerdem die App **[„Ares Controller“ bei Google Play](https://play.google.com/store/apps/details?id=ares.controller.android)**.

Für **Foundry VTT** gibt es ein [Modul](#foundry), das Foundry direkt über die Manifest-Adresse installiert.

Ältere Versionen (bis 3.4.0, mit Java-Controller und Android-Player) liegen noch bei [SourceForge](https://sourceforge.net/projects/aresrpg/files/). Die Quellen gibt es bei [GitHub](https://github.com/JoergRue/Ares).

### Windows

Die Installation fragt, ob Editor und Player oder nur der Player installiert werden sollen, und ob für alle Benutzer oder nur für den aktuellen. Eine ältere Ares-Version wird dabei ersetzt.

Damit man den Player von anderen Geräten aus steuern kann, muss die Windows-Firewall den Zugriff erlauben. Die Installation bietet an, die Freigabe einzurichten; ändert man den Port später in den Einstellungen des Players, richtet der Player die Freigabe neu ein (Windows fragt dabei nach Administratorrechten).

Das Installationsprogramm ist nicht digital signiert: Ein Zertifikat zur Codesignierung gibt es nicht kostenlos für kleine Projekte wie Ares. Deshalb warnt Windows (SmartScreen) beim Start möglicherweise, dass die App von einem unbekannten Herausgeber stammt. Um Ares trotzdem zu installieren, klickt man auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“. Wer sichergehen will, lädt das Installationsprogramm nur von den [GitHub-Releases](https://github.com/JoergRue/Ares/releases) herunter, auf die diese Seite verweist.

### Linux

Die Pakete installieren Ares nach `/opt/ares`, mit Einträgen im Anwendungsmenü und den Befehlen `ares-editor`, `ares-player` und `ares-cmdlineplayer`. Installiert wird zum Beispiel mit

```
sudo apt install ./ares_4.0.0_amd64.deb
sudo dnf install ./ares-4.0.0-1.x86_64.rpm
```

Benötigte Bibliotheken installiert der Paketmanager mit. Um Musikstücke im Editor zu erkennen (MusicBrainz), braucht Ares die Bibliothek Chromaprint (`libchromaprint1` bzw. `chromaprint`), die das Paket empfiehlt.

Auf einem Raspberry Pi ohne Bildschirm kann der Kommandozeilen-Player als Dienst laufen. Er öffnet dann das zuletzt verwendete Projekt; gesteuert wird er über den Browser oder die App:

```
systemctl --user enable --now ares-player
loginctl enable-linger $USER    # beim Hochfahren starten, ohne Anmeldung
```

### Foundry VTT {#foundry}

Das Modul (ab Ares 4.1.0, für Foundry VTT 13 und 14) steuert den Player aus einem Reiter in Foundrys Seitenleiste und spielt die Musik und Geräusche des Players in den Browsern aller Spieler. Installiert wird es in Foundry unter „Add-on Modules“ → „Install Module“ mit der Manifest-Adresse

```
https://github.com/JoergRue/Ares/releases/latest/download/module.json
```

Danach das Modul in der Welt aktivieren und im Player die Adresse der Foundry-Seite (z. B. `http://localhost:30000`) eintragen und den Audio-Stream einschalten; die Einzelheiten stehen in der [Anleitung des Moduls](https://github.com/JoergRue/Ares/blob/master/Ares.WebController/foundry/README.md) (englisch).

### Portable Version {#portable}

Die portable Version braucht keine Installation. Sie speichert ihre Einstellungen im Programmordner und erwartet die Musik und Geräusche daneben. Das Archiv enthält die Ordner `Ares` (die Programme), `Music` und `Sounds`. Damit kann man ein Projekt zum Beispiel auf einem USB-Stick zu einem anderen Rechner mitnehmen:

1. Die portable Version herunterladen und auf den USB-Stick entpacken.
2. Das Projekt im Editor über „Projekt“ → „Exportieren …“ exportieren und ebenfalls auf den Stick kopieren.
3. Den Player vom Stick starten (`Ares/Ares.Player.exe` bzw. `Ares/Ares.Player`).
4. Das gepackte Projekt im Player über „Projekt“ → „Importieren …“ importieren und das entpackte Projekt auf dem Stick speichern.

Am besten probiert man das zu Hause aus. Dann ist das Projekt schon entpackt (das kann bei viel Musik etwas dauern) und man sieht, dass alles funktioniert.

Unter Linux braucht die portable Version die Bibliotheken ICU und OpenSSL, die fast jede Distribution schon mitbringt.

## Szenarien

Hier sind ein paar Geräusch-Szenarien, die Ares-Benutzer der Gemeinschaft zur Verfügung gestellt haben. Vielen Dank! So verwendet man sie:

1. Die Datei in ein Verzeichnis entpacken.
2. Im Projekt-Explorer des Editors im Kontextmenü eines Modus „Importieren …“ wählen (nicht „Importieren …“ im Menü „Projekt“, das ist für ganze Projekte).
3. Die entpackte Datei mit der Endung `apkg` auswählen und bestätigen.
4. Das neue Element nach Wunsch umbenennen (F2) oder ihm eine Taste zuweisen (F3).

Wer auch Szenarien zur Verfügung stellen möchte, schickt mir einfach eine Mail; bitte auf die Lizenzen der Dateien achten.

| Name | Beschreibung | Lizenz | Autor |
|---|---|---|---|
| [Basar.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Basar.zip/download) | Auf dem Basar | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [AufDemSchiff.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/AufDemSchiff.zip/download) | Auf einem Schiff | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Kampf.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Kampf.zip/download) | Schwertkampf | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Sumpf.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Sumpf.zip/download) | Im Sumpf | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Taverne.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Taverne.zip/download) | In einer Taverne | [Creative Commons](https://creativecommons.org/licenses/) | Kerstin |
| [Stadt.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Stadt.zip/download) | In einer kleinen Stadt | [Creative Commons](https://creativecommons.org/licenses/) | Cem al Ehi |

---
[Impressum und Datenschutz](impressum.md)
