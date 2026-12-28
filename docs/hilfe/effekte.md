# Effekte

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/effekte.md)

## Allgemein

Besondere Effekte stellt man ein, indem man in einer Musikliste oder Geräuschauswahl auf eine Datei doppelklickt. Im Editor der Datei kann man die Effekte ein- und ausschalten und ihre Einstellungen ändern.

In jedem Dialog mit den Einstellungen eines Effekts kann man die Datei mit allen aktuellen Effekten anhören. Während sie abgespielt wird, kann man die Einstellungen nicht ändern.

Mit dem letzten Button bei jedem Effekt übernimmt man den Effekt mit seinen Einstellungen für alle Dateien der Musikliste oder Geräuschauswahl.

## Balance

Mit diesem Effekt legt man fest, ob das Geräusch von links, von rechts oder irgendwo dazwischen zu hören ist. Man kann auch wählen, dass es zufällig zwischen zwei Positionen erscheint. Dabei bedeutet -10 ganz links und +10 ganz rechts.

Alternativ kann man das Geräusch während des Abspielens von einer Position zur anderen wandern lassen. Bei einer Bewegung von -10 nach 10 geht es von links nach rechts, bei einer Bewegung von 0 nach -5 von der Mitte halb nach links.

Für eine komplexere Bewegung kann man das Geräusch auch mehrmals in eine sequentielle Liste legen und jedem eine eigene Position geben.

Die Balance kann man nicht zusammen mit einer festen Lautsprecherzuordnung verwenden.

## Tonhöhe

Mit diesem Effekt ändert man die Tonhöhe eines Geräuschs, ohne dass sich die Geschwindigkeit ändert. So kann man aus einer Glocke mehrere Glocken machen oder aus einem einzelnen Wolf ein Rudel.

Die Tonhöhe kann fest oder zufällig in einem bestimmten Bereich gewählt werden.

## Lautstärke (dB)

Hier ändert man die Lautstärke noch einmal, aber nicht im Verhältnis zur normal eingestellten Lautstärke, sondern in absoluten Schritten. So kann man ein Geräusch auch lauter als normal abspielen.

Man kann eine feste Lautstärke wählen oder beim Abspielen zufällig eine wählen lassen.

## Hall

Mit diesem Effekt erzeugt man einen Hall wie in einem großen Raum. Die Einstellungen sind etwas schwieriger: Die Verzögerung (die Nachhallzeit) muss zur Länge des Geräuschs passen, normalerweise muss man die Lautstärke verringern, und oft muss man etwas herumprobieren, bis alles passt.

## Lautsprecher

Hier ordnet man das Geräusch fest einem oder zwei Lautsprechern zu, zum Beispiel dem linken hinteren Lautsprecher einer Surround-Anlage. Man kann den Lautsprecher auch zufällig wählen lassen.

Ein freies Mischen der Lautsprecher oder eine Bewegung von einem Lautsprecher zum anderen ist leider nicht möglich. Außerdem muss der Lautsprecher beim Abspielen natürlich vorhanden sein.

Die Zuordnung zu einem einzelnen Lautsprecher geht nur bei Mono-Dateien; bekommt man beim Abspielen eine Fehlermeldung, dass der Lautsprecher nicht verfügbar ist, liegt es vielleicht daran, dass die Datei Stereo ist. Mit einer Lautsprecherzuordnung kann man nicht gleichzeitig eine Balance wählen.

## Tempo

Mit diesem Effekt ändert man die Geschwindigkeit, mit der ein Geräusch abgespielt wird. Das Tempo wird in Prozent angegeben: Werte kleiner als null bedeuten langsamer, Werte größer als null schneller. 0 % ist also das ursprüngliche Tempo und 100 % doppelt so schnell.
