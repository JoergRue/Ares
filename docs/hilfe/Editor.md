# Editor

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Editor.md)

## Allgemein

Der Editor hat mehrere Fenster (wie man sie anordnet, steht weiter unten). Der Projekt-Explorer gibt einen Überblick über das [Projekt](Modell.md), das man bearbeitet; hier fügt man Elemente hinzu oder entfernt sie. In den Explorern für Musik und Geräusche wählt man Dateien aus. Dazu kommen Fenster für Lautstärken, Projektfehler, Tags und die Suche nach Geräuschen im Internet und schließlich die Editoren für die Elemente, zum Beispiel für eine Musikliste.

Alle Änderungen am Projekt kann man über die üblichen Buttons oder das Menü „Bearbeiten“ rückgängig machen und wiederholen.

Die Einstellungen öffnet man über „Extras“ → „Einstellungen …“. Dort legt man die Verzeichnisse für Musik und Geräusche fest, wo die Einstellungen gespeichert werden, ob beim Start nach Updates gesucht wird und ob Ares hell, dunkel oder wie das System dargestellt wird. Auf weiteren Seiten wählt man externe Programme zum Bearbeiten von Dateien und den Server für die [gemeinsame Tag-Datenbank](Tags.md#tags-teilen).

## Projekt-Explorer

Im Projekt-Explorer legt man die Modi und ihre Elemente fest (siehe die [Beschreibung des Modells](Modell.md)). Man arbeitet hier hauptsächlich mit dem Kontextmenü: Klickt man mit der rechten Maustaste auf ein Element, kann man es zum Beispiel umbenennen, Unterelemente hinzufügen oder eine Taste für das Element wählen. Durch Ziehen mit der Maus ordnet man Elemente um, kopiert sie (mit Strg) oder legt Links an (mit Strg und Umschalt).

Oben im Projekt-Explorer gibt es Buttons, um ein Element zum Probehören abzuspielen, das Abspielen zu stoppen, eine Taste für ein Element zu wählen und Elemente nach oben oder unten zu verschieben.

## Musik- und Geräusch-Explorer

Diese Fenster zeigen die Verzeichnisse und Dateien, in denen die Musik und die Geräusche liegen. Bearbeitet man eine Liste, kann man Dateien mit der Maus aus dem Explorer in die Liste ziehen, auch mehrere auf einmal. Mit einem Doppelklick spielt man eine Datei ab. Dateien aus dem Dateimanager des Systems kann man in die Explorer ziehen, um sie in den Musik- oder Geräuschordner zu kopieren.

Oben gibt es Buttons zum Abspielen und Stoppen, zum Suchen und um die Dateiliste neu einzulesen, nachdem man neue Dateien auf die Festplatte kopiert hat. Über das Kontextmenü kann man eine Datei auch in einem externen Programm bearbeiten (z. B. [Audacity](https://www.audacityteam.org/)).

Unten zeigt ein Bereich Informationen zur ausgewählten Datei: wie lang sie ist und wo sie im Projekt verwendet wird. Mit dem i-Button blendet man ihn aus und ein. Mit einem Filter kann man sich nur Dateien anzeigen lassen, die im Projekt verwendet werden (oder nur solche, die nicht verwendet werden).

Im Musik-Explorer kann man außerdem [Tags](Tags.md) für Musikdateien festlegen und die angezeigten Dateien über Tags filtern.

## Tags

Für die [Tags](Tags.md) gibt es zwei Fenster. Im einen legt man die Tags ausgewählter Dateien fest (man öffnet es über das Kontextmenü des Musik-Explorers), im anderen verwaltet und übersetzt man die bekannten Tags („Ansicht“ → „Tags“ oder F5). Beide sind [hier](Tags.md) genauer beschrieben.

## Online-Audioquellen

Über „Ansicht“ → „Online Audio-Quellen“ (F11) durchsucht man [Freesound](https://freesound.org/) nach Geräuschen. Man kann die Ergebnisse anhören, nach ähnlichen Geräuschen suchen und sie in den Geräusch- oder Musikordner herunterladen. Bitte die Lizenz der Geräusche beachten, die bei jedem Ergebnis angezeigt wird.

## Weitere Fenster

Im Fenster „Lautstärken“ stellt man die Lautstärken für das Abspielen ein, wie im [Player](Player.md). Diese Lautstärken gelten nur für den Rechner und werden nicht im Projekt gespeichert.

Das Fenster „Projektfehler“ zeigt Warnungen an, zum Beispiel wenn Dateien auf der Festplatte nicht mehr gefunden werden oder wenn zwei Modi die gleiche Taste haben. Mit einem Doppelklick auf eine Meldung springt man direkt zum Element im Projekt-Explorer, das die Warnung verursacht hat.

## Fenster anordnen

Die Fenster des Editors kann man frei anordnen. Dazu zieht man ein Fenster an seinem Reiter. Während man zieht, zeigen Markierungen, wo das Fenster landen kann: an einem Rand, neben einem anderen Fenster oder als weiterer Reiter in einem Bereich. Zieht man ein Fenster aus dem Hauptfenster heraus, wird es zu einem eigenen Fenster.

Mit dem Pin-Button eines Fensters legt man es an den Rand: Dann ist nur noch ein Reiter zu sehen, und das Fenster öffnet sich, wenn man darauf klickt. Ein weiterer Klick auf den Pin-Button holt es zurück. Über das Menü „Ansicht“ blendet man Fenster ganz aus und wieder ein.

Die Anordnung der Fenster speichert der Editor beim Beenden und stellt sie beim nächsten Start wieder her; geöffnete Editoren und frei schwebende Fenster gehören nicht dazu.

## Editoren

Editoren für Elemente öffnet man mit einem Doppelklick auf ein Element im Projekt-Explorer. Sie erscheinen in der Mitte des Fensters. Meistens stehen oben allgemeine Einstellungen und unten eine Liste mit Unterelementen, in die man Dateien aus dem Musik- oder Geräusch-Explorer ziehen kann. Ein Doppelklick auf ein Unterelement öffnet einen weiteren Editor dafür, ein Rechtsklick ein Kontextmenü.

Im Editor für Dateien kann man einen anderen Titel für die Datei wählen. Normalerweise wird der Titel aus den Tags der Datei gelesen oder aus dem Dateinamen gebildet. Außerdem kann man [Effekte](effekte.md) für die Datei wählen und sie mit „Test“ abspielen.

## Start eines Elements

Wählt man im Kontextmenü eines Modus-Elements „Start …“, öffnet sich ein besonderer Editor. Dort kann man (auch) die Taste wählen, und der Editor zeigt, ob die Taste das Element einmal startet oder ob das Element läuft, bis die Taste wieder gedrückt wird. Außerdem legt man fest, ob beim Start des Elements die Musik gestoppt wird (das ist immer so, wenn das Element selbst Musik startet) und ob andere Geräusche gestoppt werden.

Wenn Musik und/oder Geräusche gestoppt werden, kann man außerdem wählen, dass sie ausgeblendet werden. Bei Geräuschen betrifft das nur die, die in einer Endlosschleife laufen, wie es für Hintergrundgeräusche typisch ist (Wind, Wellen, Grillen …). Neue Musik wird dann auch eingeblendet, oder man wählt, dass alte und neue Musik überblendet werden. Beim Überblenden der Musik kann man allerdings keine Geräusche ausblenden, weil sonst nicht klar wäre, wann das neue Element starten soll (sofort, um die neue Musik einzublenden, oder erst, wenn die Geräusche gestoppt sind?).
