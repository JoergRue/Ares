# Player

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Player.md)

## Allgemein

Der Player spielt die Musik und die Geräusche ab, wenn eine Taste gedrückt oder ein Button betätigt wird. Ein Projekt öffnet man über „Projekt“ → „Öffnen …“; ein gepacktes Projekt (`.apkg`) über „Projekt“ → „Importieren …“.

Oben links hat der Player drei Schieberegler für die Lautstärken. Der Player merkt sich die Einstellungen für den nächsten Start. Mit den Reglern für Musik und Geräusche kann man nicht lauter werden als mit der Gesamtlautstärke; es ist also sinnvoll, die Gesamtlautstärke eher hoch einzustellen und Musik und Geräusche etwas niedriger.

Darunter zeigt der Player unter „Status“ an,

- welches Projekt geladen ist,
- welcher Modus ausgewählt ist,
- welche Elemente des Modus gerade laufen,
- welches Musikstück gerade gespielt wird,
- welche Geräusche gerade gespielt werden.

Unter „Netzwerk“ zeigt der Player an, ob gerade Controller verbunden sind, und die Web-Adresse, unter der man ihn mit dem [Controller](Controller.md) erreicht. Der Button daneben zeigt die Adresse als QR-Code, den man mit dem Handy scannen kann.

Rechts zeigt der Player die Modi des Projekts in einer Liste. Wählt man einen Modus aus, erscheinen daneben die Elemente des Modus als Buttons, mit denen man sie startet und stoppt. Läuft eine Musikliste, zeigt der Player ihre Stücke an; wählt man eines aus, wird es gespielt. Außerdem gibt es einen Bereich für die Auswahl der Musik über [Tags](Tags.md#player-und-controller).

## Steuerung

Modi wählt man und Elemente startet man über die Tasten, die im Projekt festgelegt sind, oder über die Buttons.

Elemente, die endlos laufen (wie Hintergrundmusik), stoppt man, indem man die Taste oder den Button noch einmal drückt. Außerdem gibt es einige feste Tasten:

| Taste | Wirkung |
|---|---|
| Esc | stoppt alles |
| Pfeil nach oben / unten | Gesamtlautstärke lauter / leiser |
| Bild auf / Bild ab | Geräusche lauter / leiser |
| Einfg / Entf | Musik lauter / leiser |
| Pfeil nach rechts / links | nächstes / vorheriges Musikstück der aktuellen Liste |

Über „Extras“ → „Globale Tasten“ kann man einstellen, dass der Player Tastendrücke auch dann auswertet, wenn ein anderes Programm im Vordergrund ist. Wo das nicht möglich ist (zum Beispiel unter Wayland ohne Zugriff auf die Eingabegeräte), weist der Player darauf hin und wertet nur die Tasten in seinem eigenen Fenster aus. „Extras“ → „Tasten anzeigen“ schreibt die Tasten der Modi und Elemente auf die Buttons.

## Einstellungen

Die Einstellungen öffnet man über „Extras“ → „Einstellungen …“:

- **Allgemein:** die Verzeichnisse für Musik und Geräusche, wo die Einstellungen gespeichert werden, die Suche nach Updates beim Start und die Darstellung (hell, dunkel oder wie das System).
- **Netzwerk:** ob der Web Controller eingeschaltet ist, der Port (normalerweise 11113), die IP-Adresse, die angezeigt wird, wenn der Rechner mehrere hat, und der UDP-Port, über den Controller den Player finden (normalerweise 8009). Die Ports muss man nur ändern, wenn ein anderes Programm sie schon benutzt; man braucht sie auch, wenn man eine Firewall öffnen muss. Unter Windows richtet der Player die Freigabe in der Windows-Firewall ein, wenn man den Port ändert.
- **Streaming:** siehe [unten](#streaming); außerdem das Audio-Ausgabegerät.
- **Musik:** ob Musik auf allen Lautsprechern gespielt wird und wie beim Wechsel zum nächsten oder vorherigen Stück geblendet wird.

## Meldungen

Das Fenster mit den Meldungen öffnet sich entweder über das Menü oder von selbst, wenn eine Warnung oder ein Fehler auftritt. Der Player gibt solche Meldungen aus, wenn etwas nicht passt oder schiefgegangen ist. Mit dem Filter wählt man, welche Arten von Meldungen angezeigt werden.

## Streaming

In den Einstellungen kann man auf der Seite „Streaming“ einstellen, dass Musik und Geräusche an einen Icecast-Streaming-Server gesendet werden. [Icecast](https://icecast.org/) muss dafür natürlich installiert sein und laufen. Adresse, Port, Benutzername und Passwort müssen zu den Einstellungen in der `icecast.xml` passen. Als Format stehen Ogg, MP3 und Opus zur Verfügung.

Beim Streaming kann es einige Sekunden dauern, bis Änderungen bei den Hörern ankommen. Das liegt nicht an Ares, sondern daran, dass Icecast und die Abspielprogramme der Hörer den Stream eine Zeit lang puffern und das Netzwerk zusätzlich verzögern kann.

## Kommandozeilen-Player

Neben dem Player mit Oberfläche gibt es den Kommandozeilen-Player (`Ares.CmdLinePlayer`, unter Linux auch `ares-cmdlineplayer`). Er läuft ohne Fenster, zum Beispiel auf einem Raspberry Pi ohne Bildschirm, und wird über den [Controller](Controller.md) gesteuert. Er verwendet die gleichen Einstellungen wie der Player mit Oberfläche; beim Start zeigt er die Web-Adresse an, im Terminal auch als QR-Code.

Man gibt ihm das Projekt als Argument mit; ohne Argument öffnet er das zuletzt verwendete Projekt. Optionen:

| Option | Bedeutung |
|---|---|
| `--WebTcpPort=<Port>` | Port für den Web Controller; `-1` schaltet ihn aus |
| `--UdpPort=<Port>` | Port, an den der Player seine Ankündigung sendet |
| `--OutputDevice=<Nr>` | Ausgabegerät (-1: Standard, 0: zuletzt verwendet, 1: erstes Gerät, …) |
| `--MessageLevel=<0–3>` | welche Meldungen er ausgibt, von 0 (Debug) bis 3 (Fehler) |
| `--Language=<de\|en>` | Sprache der Meldungen |
| `--NonInteractive` | wartet nicht auf einen Tastendruck in der Konsole und beendet sich, wenn der letzte Controller die Verbindung trennt |
| `--Daemon` | läuft dauerhaft, bis er beendet wird (für Dienste) |
| `--help` | zeigt die Optionen an |

Ohne `--NonInteractive` oder `--Daemon` beendet ein Tastendruck in der Konsole den Player. Wie man ihn unter Linux als Dienst einrichtet, steht auf der [Download-Seite](../download.md#linux).
