# Modell

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Modell.md)

## Geräusche und Musik

Geräusche und Musik sind in Ares logisch voneinander getrennt, obwohl beides im Endeffekt einfach Sounddateien sind, die abgespielt werden. Der Grund ist, dass man Geräusche für ganz andere Dinge verwendet als Musik. Die Unterscheidung ist nicht kompliziert und wirkt sich an ein paar Stellen aus:

- Man kann für Geräusche und Musik unterschiedliche Lautstärken einstellen. Selbst wenn die Musik eher leise im Hintergrund läuft, kann man die Geräusche noch laut genug machen, damit sie nicht überhört werden.
- Es wird immer nur ein Musikstück gleichzeitig abgespielt, aber viele Geräusche gleichzeitig. Wenn ein neues Musikstück startet, wird das letzte also immer gestoppt.
- Man legt in den Einstellungen von Ares unterschiedliche Oberverzeichnisse für Musik und Geräusche fest (man kann auch das gleiche Verzeichnis für beide nehmen, das ist aber wenig sinnvoll). Man sollte die Dateien auf der Festplatte also auch nach Musik und Geräuschen sortieren.
- Es gibt im [Editor](Editor.md) unterschiedliche Explorer für Musik und Geräusche.

Ares ordnet eine Datei nicht nach ihrem Inhalt als Geräusch oder Musik ein, sondern nach ihrer Herkunft: Wählt man sie über den Geräusch-Explorer aus, ist es ein Geräusch; wählt man sie über den Musik-Explorer, ist es ein Musikstück.

## Musik-Tags

Diese sind [hier](Tags.md) beschrieben.

## Ares-Projekte

Ein Ares-Projekt ist im Großen und Ganzen hierarchisch aufgebaut. Es besteht aus Modi, die wiederum Elemente enthalten, die selbst wieder Unterelemente enthalten können. Das hört sich komplex an, ist es aber in Wirklichkeit nicht (solange man nicht will).

### Modi

Ein Projekt besteht aus einer Reihe von Modi. Ein Modus ist einfach eine Gruppierung von Elementen, damit man einen besseren Überblick hat. Im [Player](Player.md) und im [Controller](Controller.md) wählt man immer erst einen Modus, bevor man ein Element des Modus startet. Es ist daher sinnvoll, in einem Modus die Elemente zusammenzufassen, die man in einer Spielsituation braucht, zum Beispiel einen Modus für den Kampf, einen für den Stadtbesuch, einen für den Dungeoncrawl usw. Ich persönlich habe gerne einen eigenen Modus, in dem ich alle Musiklisten zusammenfasse.

Für jeden Modus kann man eine Taste wählen. Natürlich können keine zwei Modi die gleiche Taste haben. Mit dieser Taste wählt man den Modus im [Player](Player.md).

### Modus-Elemente

Die Elemente eines Modus sind die wichtigsten Teile eines Projekts. Sie sind das, was gestartet wird, wenn man im [Player](Player.md) eine Taste drückt oder im [Controller](Controller.md) einen Button antippt. Für jedes Element zeigen Player und Controller einen Button an.

Für jedes Element im Modus kann man eine Taste wählen, und auch hier können keine zwei Elemente im gleichen Modus die gleiche Taste haben. Mit der Taste startet man das Element im [Player](Player.md).

Es gibt verschiedene Arten von Elementen. Man fügt sie im Editor über das Kontextmenü des Modus hinzu.

#### Musikauswahl über Tags

Hier wählt man keine Musikdateien direkt aus, sondern nur die [Tags](Tags.md), die die Musik haben soll. Der Player wählt dann zufällig Musik aus, die zu den Tags passt. Über der Tagauswahl stellt man ein, wie Tags aus unterschiedlichen Kategorien verknüpft werden und ob die Musik beim Wechsel geblendet wird.

#### Zufällige Musiklisten

Eine zufällige Musikliste ist eine Auswahl von Musikdateien. Üblicherweise lässt man sie in einer Endlosschleife laufen. Man kann den Dateien unterschiedliche Chancen für die Auswahl geben. So eine Liste ist normalerweise genau das, was man als Hintergrundmusik für eine bestimmte Stimmung braucht.

#### Sequentielle Musiklisten

Im Unterschied zur zufälligen Liste wird die sequentielle Liste in einer festen Reihenfolge abgespielt. Man kann auch festlegen, in welchem Abstand die Stücke gespielt werden. Gut zum Beispiel für ein Konzert; man kann sie aber auch nehmen, wenn man nur ein einziges Stück abspielen will.

#### Web-Radio

Ein Web-Radio-Element spielt den Stream eines Internetradio-Senders als Musik ab. Man gibt dazu die Adresse des Streams an.

#### Hintergrundgeräusche

Hintergrundgeräusche sind genau das, was der Name sagt: eine Auswahl an Geräuschen, die ständig im Hintergrund abgespielt wird. Genauer gesagt besteht das Element aus mehreren Unterauswahlen. Warum? Normalerweise gibt es Geräusche, die ständig in einer Endlosschleife laufen (z. B. Wind, Wellen, Gemurmel einer Menschenmenge), und andere, die nur ab und zu einmal zu hören sind (z. B. Knarren eines Schiffes, Vogelzwitschern, Lachen). Für solche Geräusche legt man jeweils eine eigene Auswahl an. In der Geräuschauswahl legt man dann fest, wie häufig eines der Geräusche abgespielt wird (mit festem und/oder zufälligem Abstand) und welche Chance ein Geräusch hat, ausgewählt zu werden. Für die Endlosschleife der Wellen nimmt man typischerweise nur ein Geräusch in die Auswahl, für das Vogelzwitschern vielleicht fünf verschiedene, damit nicht immer der gleiche Vogel zwitschert.

Ein Tipp: Bei der Geräuschauswahl eher lange Abstände festlegen. Beim Bearbeiten ist man gerne zu begeistert, aber während des Spiels sollte man zufällige Geräusche sparsam einsetzen.

#### Makros

Mit Makros kann man automatisch auf unterschiedliche Situationen reagieren und mehrere Elemente nacheinander starten oder stoppen. In einem Makro kann man Elemente starten und stoppen, warten, bis ein Element läuft oder beendet ist oder eine bestimmte Zeit vergangen ist, und Musik-Tags setzen oder entfernen. Jeden Befehl kann man davon abhängig machen, ob ein bestimmtes Element gerade läuft. Beispiele sind ein „Sturm“-Makro, das je nachdem, ob gerade Meeresrauschen oder Waldgeräusche laufen, unterschiedliche Geräusche startet, oder das Abspielen eines besonderen Musikstücks, nach dem wieder zur normalen Hintergrundmusik gewechselt wird.

#### Listen

Listen fassen andere Elemente zusammen, und mit ihnen erreicht man eine große Flexibilität. Zu jeder Liste kann man die oben beschriebenen Elemente und weitere Listen hinzufügen. Es gibt Listen in drei Varianten:

- Sequentiell: Die Unterelemente werden nacheinander ausgeführt. Eine solche Liste könnte zum Beispiel erst ein besonderes Geräusch (einen Donnerschlag) abspielen und dann Hintergrundgeräusche (für Regen).
- Parallel: Alle Unterelemente werden gleichzeitig gestartet, zum Beispiel eine Musikliste und eine Geräuschauswahl.
- Zufällig: Ein Element wird zufällig ausgewählt und abgespielt.

Tipp: Eine Liste (egal welche) mit einem einzigen Geräusch ist auch das Mittel der Wahl für einen einmaligen Effekt (z. B. ein Türknarren oder eine Explosion).

#### Szenarien

Ein Szenario fasst Hintergrundgeräusche und eine Musikauswahl über Tags zusammen, sodass man beides mit einem Knopfdruck starten kann. Im Endeffekt ist ein Szenario nur eine Abkürzung, um eine parallele Liste mit einer Musikauswahl über Tags und Hintergrundgeräuschen anzulegen.

#### Links

Ein Link zeigt auf ein anderes Element, ähnlich wie eine Verknüpfung. Wenn der Player auf einen Link trifft, spielt er das Element ab, auf das der Link zeigt. So kann man Elemente in anderen Elementen wiederverwenden. Zum Beispiel kann man allgemeine Musik in eine zufällige Liste packen und sie entweder direkt aus dem Modus starten oder am Ende eines anderen Elements über eine sequentielle Liste abspielen.

Einen Link erstellt man, indem man das ursprüngliche Element kopiert und an der gewünschten Stelle im Kontextmenü „Als Link einfügen“ wählt, oder durch Ziehen mit gedrückter Strg- und Umschalttaste.
