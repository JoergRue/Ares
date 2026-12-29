# Funktionen

[Überblick](index.md) · [Funktionen](features.md) · [Screenshots](screenshots.md) · [Download](download.md) · [Hilfe](hilfe/Start.md) · [Support](support.md) · [Links](links.md) · [English](en/features.md)

## Allgemein

- Komfortables Bearbeiten durch die Trennung von Player und Editor
- Fernsteuerung des Players mit jedem modernen Browser oder mit der Android-App
- [Modul für Foundry VTT](download.md#foundry): Steuerung in Foundry, Musik und Geräusche bei allen Spielern
- Export und Import gepackter Projekte zusammen mit den Musik- und Geräuschdateien
- [Portable Version](download.md#portable) für USB-Sticks
- Editor und Player für Windows und Linux, der Kommandozeilen-Player auch für den Raspberry Pi
- Helle und dunkle Darstellung

## Umfangreiches Projektmodell

- Auswahl von Musik über Tags
- Zufällige und sequentielle Musiklisten
- Musik von Web-Radio-Sendern
- Zufällige Geräuschauswahl, sequentielle Geräusche
- Makros
- Links auf Elemente zur Wiederverwendung
- Feste und zufällige Pausen zwischen Geräuschen und Musik, auch kombiniert
- Wiederholungen mit festen und zufälligen Pausen
- Feste Anzahl von Wiederholungen oder Endlosschleifen
- Chancen für die zufällige Auswahl
- Gesamtlautstärke und getrennte Lautstärken für Musik und Geräusche
- Eigene Lautstärke für einzelne Geräusche und Musikstücke
- Ein- und Ausblenden von Geräuschen und Musik, Überblenden von Musik
- Zuschneiden von Dateien
- Viele [Effekte](hilfe/effekte.md): Balance und Bewegung, Tonhöhe, Tempo, Lautstärke in dB, Hall, Lautsprecherzuordnung

## Editor

- Projekt-Explorer für den schnellen Überblick über das ganze Projekt
- Musik- und Geräusch-Explorer für die schnelle Auswahl von Dateien
- Fenster frei anordnen, als Reiter zusammenfassen oder herauslösen; die Anordnung wird gespeichert
- Tags für Musik über [MusicBrainz](https://musicbrainz.org/) und aus der gemeinsamen [Ares-Tag-Datenbank](hilfe/Tags.md#tags-teilen)
- Eigene Tags in die Ares-Tag-Datenbank hochladen und mit anderen teilen
- Suche und Download von Geräuschen bei [Freesound](https://freesound.org/)
- Import und Export von Elementen
- Mehrere Musiklisten usw. gleichzeitig bearbeiten
- Elemente probehören
- Start eines externen Audio-Editors

## Player

- Abspielen der festgelegten Musik und Geräusche
- Auswahl über Tasten oder Buttons, auf Wunsch auch, wenn ein anderes Programm im Vordergrund ist
- Anzeige der gerade gespielten Musik und Geräusche
- Lautstärken ändern
- [Streaming](hilfe/Player.md#streaming) über [Icecast](https://icecast.org/) (Ogg, MP3 oder Opus)
- Zeigt die Adresse für die Fernsteuerung an, auch als QR-Code
- Kommandozeilen-Player für Rechner ohne Bildschirm, auf Linux auch als Dienst
- Audio-Stream für das Foundry-VTT-Modul: der Browser des Spielleiters gibt ihn an alle Spieler weiter, mit etwa einer halben Sekunde Verzögerung

## Controller

- Fernsteuerung des Players im lokalen Netzwerk, in jedem modernen Browser (wird vom Player ausgeliefert, keine Installation nötig)
- Android-App „Ares Controller“, die Player im Netzwerk von selbst findet
- Modi und Elemente starten und stoppen, Musiklisten und Tags auswählen, Projekte wechseln
- Lautstärken ändern, in der App auch mit den Lautstärketasten
- Anzeige der gerade gespielten Musik und Elemente

## Foundry VTT

- Reiter „Ares“ in Foundrys Seitenleiste (nur für Spielleiter) mit allen Seiten des Controllers, auch als eigenes Fenster
- Musik und Geräusche des Players in den Browsern aller Spieler, mit der Playlist-Lautstärke von Foundry; kein Streaming-Server nötig
- Verbindungen über WebRTC, bei Bedarf über den TURN-Server aus Foundrys Audio-/Video-Einstellungen
- [Anleitung](https://github.com/JoergRue/Ares/blob/master/Ares.WebController/foundry/README.md) (englisch)

## Ideen für die Zukunft

Folgende Funktionen hat Ares noch nicht:

- Bibliothek mit wiederverwendbaren Elementen, unabhängig von Projekten

---
[Impressum und Datenschutz](impressum.md)
