# Tutorial

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Tutorial.md)

## Einführung

Dieses Tutorial gibt eine Einführung in Ares. Dabei erstellt man im Editor ein Beispielprojekt mit Musik und Geräuschen und spielt es dann mit dem Player und dem Controller ab.

Zuerst muss Ares installiert sein (siehe [Download](../download.md)). Unter Windows wählt man dazu die Installation von Editor und Player.

## Projekt und Hintergrundmusik

Starte den [Editor](Editor.md). Wähle zuerst die Verzeichnisse mit der Musik und den Geräuschen aus, über das Menü „Extras“ → „Einstellungen …“.

Lege dann über das Menü „Projekt“ → „Neu …“ ein neues Projekt an. Gib direkt den Namen des Projekts ein, zum Beispiel „Tutorial“, und bestätige mit Return. Im Projekt wurde auch gleich ein erster Modus angelegt, dessen Namen du jetzt eingeben kannst. Wir wollen Musik und Geräusche für eine Reise über Land zusammenstellen, also gib „Reise“ ein und bestätige wieder mit Return. Drücke jetzt F3, um eine Taste für den Modus zu wählen. Nehmen wir die „1“ für den ersten Modus.

Klicke mit der rechten Maustaste auf den neuen Modus und wähle „Zufällige Musikliste hinzufügen …“. Gib „Hintergrundmusik“ als Namen der Liste ein. Ein Editor für die Liste ist aufgegangen, und du kannst passende Musik aus dem Musik-Explorer in die Liste ziehen (aus rechtlichen Gründen kann Ares natürlich keine Musik mitbringen).

Klicke im Projekt-Explorer mit der rechten Maustaste auf die Musikliste und wähle „Taste wählen …“. Drücke als Taste „m“ für „Musik“.

## Hintergrundgeräusche

Als Nächstes sollen Hintergrundgeräusche für eine Nacht unter dem Sternenhimmel dazukommen. Klicke dazu mit der rechten Maustaste auf den Modus und wähle „Hintergrundgeräusche hinzufügen …“. Nenne sie „Lager“. Es wird gleich eine Unterauswahl angelegt; nenne sie „Grillen“. Auch ein Editor ist schon aufgegangen.

In diesen Editor kannst du Geräuschdateien aus dem Geräusch-Explorer ziehen. Geräusche findest du im Internet, zum Beispiel bei Freesound (das kann der Editor über „Ansicht“ → „Online Audio-Quellen“ auch direkt durchsuchen). Ziehe eine einzelne Datei mit Grillenzirpen hinein, die man endlos laufen lassen kann. Mit dem Play-Button unter „Test“ kannst du schon ausprobieren, wie das Zirpen in der Schleife klingt. Doppelklicke auf die Datei. Im neuen Editor kannst du einen anderen Namen eingeben, z. B. „Grillenzirpen“. Rechts kannst du die Lautstärke einstellen; hier ist es wahrscheinlich sinnvoll, sie etwas zu verringern.

Schließe den Editor wieder. Klicke im Projekt-Explorer mit der rechten Maustaste auf die Hintergrundgeräusche und wähle „Geräuschauswahl hinzufügen“. Nenne sie „Feuer“ und füge genauso wie bei den Grillen ein endloses Feuergeräusch hinzu. Wir brauchen für das Feuer eine zweite Geräuschauswahl, weil nicht zufällig zwischen Feuer und Grillen gewählt werden soll, sondern beides die ganze Zeit zu hören sein soll.

Jetzt soll die Nachtwache etwas unruhig werden. Füge eine weitere Geräuschauswahl hinzu und nenne sie „Rascheln“. Füge mehrere Geräusche hinzu, in denen Büsche rascheln oder Zweige knacken, wie es ein Tier verursachen könnte. Übrigens kann man die Dateien im Geräusch-Explorer mit einem Doppelklick abspielen. Diese Geräusche sollen auch in einer Endlosschleife laufen, aber nicht ständig, sondern nur selten und zufällig. Stelle deshalb die Startverzögerung auf 20.000 ms (fest) und 60.000 ms (zufällig) und die Pause zwischen den Geräuschen auf 10.000 ms (fest) und 30.000 ms (zufällig). Das bedeutet, dass das erste Geräusch nach 20 bis 80 Sekunden zu hören ist und das nächste jeweils 10 bis 40 Sekunden später.

Diese Werte sind nur für den Test. Später muss man sie vielleicht noch erhöhen, wenn man die Geräusche seltener hören will. Alternativ könnte man das Rascheln auch mit einem eigenen Hintergrundgeräusch-Element abspielen; dann legt man fest, dass es nicht endlos, sondern nur ein- oder vielleicht dreimal läuft.

Gib den Hintergrundgeräuschen die Taste „l“ (für „Lager“). Zeit, sie zusammen anzuhören: Wähle sie im Projekt-Explorer aus und klicke auf den Play-Button oben im Explorer. Klicke auf den Stopp-Button, wenn du der Nacht lange genug zugehört hast.

## Ein weiterer Modus

Jetzt kommt eine zweite Situation ins Projekt: ein Besuch in einem Dungeon. Klicke im Projekt-Explorer mit der rechten Maustaste auf das Projekt und wähle „Modus hinzufügen …“. Nenne den Modus „Dungeon“ und gib ihm die Taste „2“. Klicke mit der rechten Maustaste auf den neuen Modus und wähle „Szenario hinzufügen …“. Ein Szenario enthält Musik und Hintergrundgeräusche. Nenne es „Feuchte Höhle“. Danach kannst du einen Namen für die Geräusche eingeben; im Hintergrund soll Wasser tropfen, also gib „Wassertropfen“ ein.

Öffne mit einem Doppelklick die Musikauswahl und wähle die [Tags](Tags.md) der Musik, die laufen soll (wenn deine Musik noch keine Tags hat, steht in der [Beschreibung der Tags](Tags.md), wie man sie vergibt). Öffne dann die Geräuschauswahl und füge das Geräusch von tropfendem Wasser hinzu. Stelle eine feste Pause von 3000 ms ein, damit alle drei Sekunden ein Tropfen fällt. Eine zufällige Pause wollen wir auch, aber nur eine kleine, weil das Tropfen recht regelmäßig sein soll – nehmen wir 200 ms. Mit dem Play-Button oben rechts kannst du es wieder ausprobieren.

Wenn die Einstellungen passen, fehlt nur noch eine Taste für das Szenario. Wähle diesmal „Start …“ im Kontextmenü des Szenarios. In diesem Editor kannst du die Taste mit dem Button wählen (z. B. „w“) und siehst außerdem, dass das Szenario läuft, bis es gestoppt wird, und dass es beim Start andere Musik und Geräusche stoppt.

Zum Schluss soll noch eine Tür knarren. Wähle dazu im Kontextmenü des Dungeon-Modus „Sequentielle Liste hinzufügen …“ und nenne die Liste „Türknarren“. Füge das Geräusch hinzu und gib der Liste die Taste „t“.

## Player

Das Projekt ist fertig. Speichere es und starte den [Player](Player.md) über „Extras“ → „Starte Player“. Der Modus „Reise“ ist schon ausgewählt, weil er der erste im Projekt ist. Starte die Musik mit „m“ und das Lager mit „l“ und genieße … Im Player siehst du unter „Status“, was gerade gespielt wird.

Wechsle dann mit „2“ in den anderen Modus. Noch ändert sich nichts, weil andere Geräusche erst mit dem Start neuer Elemente gespielt werden. Drückst du aber „w“, wechselt die Musik zum Dungeon und im Hintergrund beginnt das Tropfen. Mit „t“ lässt du die Tür knarren.

## Controller

Lass den Player laufen und nimm ein Smartphone oder Tablet im gleichen WLAN. Im Player steht unter „Netzwerk“ die Web-Adresse des Players; öffne sie im Browser des Smartphones, oder scanne den QR-Code, den der Button daneben anzeigt. Mit der Android-App „Ares Controller“ geht es noch einfacher: Sie findet den Player von selbst.

Der [Controller](Controller.md) zeigt das Projekt an. Wähle unter „Modi“ die Reise oder den Dungeon und starte und stoppe die Elemente mit den Buttons. Unter „Player“ stellst du die Lautstärken ein und siehst, was gerade läuft.

So kann der Player zum Beispiel auf einem Rechner an der guten Anlage laufen, während du am Spieltisch mit dem Handy auswählst, was gespielt wird.
