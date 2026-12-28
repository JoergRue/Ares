# Tags

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Tags.md)

## Konzept

Mit Tags kann man Musik in Ares einordnen und auswählen. Ein Tag ist eine kurze Beschreibung der Musik, z. B. „spannend“ oder „orientalisch“. Hat man Tags vergeben, kann man Musik über sie suchen und vor allem während des Spiels die Musik über sie auswählen.

Tags gehören zu Kategorien: Jedes Tag gehört zu genau einer Kategorie. Mit den Kategorien findet man Tags leichter, und sie spielen auch beim Abspielen eine Rolle (siehe unten). Kategorien sind zum Beispiel „Stimmung“ oder „Situation“.

Jedes Tag und jede Kategorie hat außerdem eine Sprache, kann aber in andere Sprachen übersetzt werden.

Tags sind unabhängig von Projekten, sie gelten also für alle Projekte. Man kann aber für jedes Projekt festlegen, welche Tags im Player und im Controller angezeigt werden.

## Editor

### Tags festlegen

Um Tags für Musik festzulegen, wählt man die Dateien (oder Verzeichnisse) im Musik-Explorer aus und wählt im Kontextmenü „Tags festlegen …“. Dann hat man mehrere Möglichkeiten:

- **Tags herunterladen** aus der gemeinsamen Ares-Tag-Datenbank, mit „Herunterladen …“. Dazu müssen die Musikdateien zuerst erkannt werden. Das geschieht über einen akustischen Fingerabdruck und eine Anfrage im Internet ([AcoustID](https://acoustid.org/)) und kann daher etwas dauern. Normalerweise muss eine Datei nur einmal erkannt werden; das Ergebnis wird gespeichert. Dann wird die Tag-Datenbank abgefragt, und gefundene Tags werden den Dateien zugeordnet.

  Wird für eine Datei keine Kennung gefunden, kann man sie bei [AcoustID](https://acoustid.org/) selbst eintragen; bei MusicBrainz gibt es [eine Beschreibung](https://musicbrainz.org/doc/AcoustID), wie das geht. Dateien ohne Kennung werden beim nächsten Mal wieder gesucht, falls sie inzwischen jemand eingetragen hat.
- **Tags selbst wählen:** Kennt man die Musik, wählt man die passenden Tags über die Häkchen aus. Will man ein Tag festlegen, das es noch nicht gibt, klickt man auf „Tag hinzufügen …“, wählt die Kategorie (oder gibt eine neue ein) und gibt den Namen ein.

  Hat man mehrere Dateien ausgewählt, die nicht alle die gleichen Tags haben, werden die Häkchen der Tags, die nicht zu allen Dateien gehören, grau angezeigt. Lässt man sie unverändert, ändert sich für die Dateien bei diesen Tags nichts.
- **Tags aus ID3-Informationen holen** („Aus ID3 holen …“): Für die ausgewählten Dateien werden Tags aus den ID3-Informationen gelesen, die in den Dateien gespeichert sind. Als Kategorien kann man Interpret, Album, Genre und Stimmung verwenden. Für Rollenspiele ist „Stimmung“ am nützlichsten, aber leider in Dateien nur selten gesetzt.
- **Tags von [MusicBrainz](https://musicbrainz.org/) holen:** Auch dafür müssen die Dateien erkannt werden. Dann kann die Datenbank von MusicBrainz nach Interpret und Album gefragt werden.

Man kann auch Tags für alle Dateien einer vorhandenen Musikliste festlegen. Dazu wählt man im Projekt-Explorer im Kontextmenü der Liste „Tags …“.

Hat man Dateien verschoben oder umbenannt, findet „In DB suchen …“ sie in der Tag-Datenbank wieder, sodass ihre Tags erhalten bleiben.

### Tags teilen

Hat man Tags festgelegt oder heruntergeladen, kann man sie in die gemeinsame Ares-Tag-Datenbank hochladen und so mit anderen teilen. Je mehr Leute ihre Tags teilen, desto größer wird die Datenbank und desto größer die Chance, für neue Dateien gleich passende Tags zu bekommen. Die Ares-Tag-Datenbank ersetzt die frühere Datenbank auf rpgmusictags.org und enthält deren Daten.

Zum Hochladen nimmt man den Button „Teilen …“. Dabei muss man einen Benutzernamen angeben (z. B. eine E-Mail-Adresse); mit ihm wird gezählt, wie viele Benutzer ein Tag einer bestimmten Datei gegeben haben (siehe unten „Abstimmung“). Der Benutzername selbst wird nicht übertragen, sondern nur ein daraus berechneter Prüfwert. Auch zum Hochladen müssen die Dateien erkannt sein; hat man vorher Tags für sie heruntergeladen, ist das schon geschehen. Was genau übertragen wird, steht in der [Datenschutzerklärung](../datenschutz-editor-player.md).

In den Einstellungen des Editors kann man auf der Seite „Online Tags DB“ den Benutzernamen (Feld „E-Mail Adresse“) festlegen und wählen, ob nach dem Hoch- und Herunterladen eine Meldung erscheint. Dort kann man statt der Ares-Tag-Datenbank auch eine Test-Datenbank (für die Entwicklung) oder einen anderen Server wählen.

### Abstimmung

Was, wenn man mit den heruntergeladenen Tags nicht einverstanden ist? Dann entfernt man das Tag einfach von der Datei. Ares merkt sich das, und beim nächsten Herunterladen bleibt das Tag entfernt. Lädt man Tags hoch, merkt sich auch die Datenbank, dass man das Tag entfernt hat. Sobald mehr Leute ein Tag entfernt als vergeben haben, wird es an andere Benutzer nicht mehr ausgeliefert.

Ist man dagegen mit den heruntergeladenen Tags einverstanden, sollte man „Bestätigen“ wählen. Dann werden die Tags so behandelt, als hätte man sie selbst vergeben. Das heißt erstens, dass sie beim nächsten Herunterladen nicht von der Datei entfernt werden, selbst wenn inzwischen mehr Leute das Tag entfernt als vergeben haben. Zweitens gibt man dem Tag beim nächsten Hochladen seine Stimme. Bestätigt man die Tags nicht, werden sie beim Hochladen nicht berücksichtigt; man muss also ausdrücklich bestätigen, dass man mit der Zuordnung einverstanden ist, um für sie zu stimmen.

### Suche mit Tags

Im Musik-Explorer kann man die Anzeige über Tags filtern. Den Filter wählt man mit dem Button rechts in der Werkzeugleiste des Musik-Explorers. Der Dialog ähnelt dem, mit dem man Tags festlegt; man wählt einfach die Tags, deren Dateien man sehen möchte. Normalerweise werden die Dateien angezeigt, die irgendeines der gewählten Tags haben. Im unteren Teil des Dialogs kann man aber auch „Kategorie-UND“ wählen: Dann müssen die Dateien aus allen Kategorien (in denen ein Tag gewählt ist) ein Tag haben. So kann man zum Beispiel alle Dateien des Interpreten (eine Kategorie) „Erdenstern“ (ein Tag) suchen, die die Stimmung (Kategorie) „düster“ oder „spannend“ (wieder Tags) haben. Mit „UND“ müssen die Dateien sogar alle gewählten Tags haben, also etwa sowohl „düster“ als auch „spannend“ sein.

Um den Filter zu ändern, wählt man den Button noch einmal. Um ihn aufzuheben, wählt man den Button und im Dialog „Zeige alle Dateien (Filter abschalten)“. Die dritte Möglichkeit ist, nur Dateien ohne Tags anzuzeigen; so findet man leicht Dateien, für die man vielleicht noch Tags vergeben möchte.

### Musik über Tags während des Spiels

Während des Spiels kann man die Tags direkt im Player oder Controller wählen (siehe unten). Braucht man eine bestimmte Auswahl öfter und möchte sie auf einen Button legen, nimmt man ein Element „Musikauswahl über Tags“. Es wird im Projekt-Explorer über das Kontextmenü eines Modus hinzugefügt.

### Tags verwalten

Über „Ansicht“ → „Tags“ oder F5 öffnet man ein Fenster, in dem man Tags und Kategorien verwaltet: Man kann neue anlegen und vorhandene umbenennen (z. B. um Tippfehler zu korrigieren) oder löschen. Mit dem Häkchen „Versteckt“ verhindert man, dass sie im Player und Controller angezeigt werden; diese Einstellung wird pro Projekt gespeichert.

Im unteren Teil des Fensters übersetzt man die Tags in andere Sprachen. Das ist nützlich, wenn man Tags aus einer anderen Sprache bekommt (z. B. durch den Import eines Projekts) oder sie mit jemandem teilen will, der eine andere Sprache spricht.

Außerdem wählt man, in welcher Sprache die Tags im Projekt angezeigt werden. Außer im Fenster für die Verwaltung werden immer nur Kategorien und Tags mit Namen in dieser Sprache angezeigt.

### Makros

In [Makros](Modell.md#makros) gibt es besondere Befehle, mit denen man die Tag-Auswahl während des Spiels ändert und so die gewünschte Musik spielt.

## Player und Controller

Im Player und im Controller kann man das Programm Dateien mit bestimmten Tags suchen lassen; dann wird immer eine dieser Dateien zufällig ausgewählt und gespielt. Schaltet man zum Beispiel die Tags „düster“ und „spannend“ ein, kommen alle Musikdateien in Frage, die das Tag „düster“ oder das Tag „spannend“ (oder beide) haben.

Im Player wählt man die Tags in einem eigenen Bereich, im Controller auf der Seite „Tags“. Man wählt zuerst die Kategorie und schaltet dann die Tags der Kategorie ein oder aus.

Wie beim Filter im Musik-Explorer kann man außerdem wählen, wie die Tags verknüpft werden: ob die Musik irgendeines der eingeschalteten Tags haben muss („ODER“), ein Tag aus jeder gewählten Kategorie („Kategorie-UND“) oder alle eingeschalteten Tags („UND“). Wählt man „Kategorie-UND“ und hat die Tags „spannend“ und „düster“ aus der Kategorie „Stimmung“ sowie das Tag „Dungeon“ aus der Kategorie „Ort“ eingeschaltet, wird nur Musik gespielt, die die Tags „Dungeon“ und „düster“ oder „Dungeon“ und „spannend“ hat. Wählt man dagegen „ODER“, wird Musik gespielt, die irgendeines der drei Tags hat. Mit „UND“ muss die Musik alle drei Tags haben.

Man kann auch wählen, ob die Musik beim Wechsel aus- und eingeblendet wird. Soll gar nicht geblendet werden, stellt man die Blendzeit auf 0. Soll nur geblendet werden, wenn sich die Musik ändert, weil man andere Tags gewählt hat, setzt man das entsprechende Häkchen. (Aus technischen Gründen wirken sich Änderungen hier erst auf das nächste Musikstück aus, nicht auf das gerade gespielte.)

Man kann Musik nicht gleichzeitig über Tags und über Musiklisten auswählen. Wählt man Musik auf eine der beiden Arten, wird die andere ausgeschaltet: Eine Musikliste wird gestoppt, wenn man ein Tag wählt, und alle Tags werden ausgeschaltet, wenn man eine Musikliste startet.

## Technische Informationen

Die Tags werden in der Datei „Ares.sqlite“ im Musikverzeichnis gespeichert. Das Format ist eine [SQLite](https://www.sqlite.org/)-Datenbank; das Schema ist [hier](../Screenshots/Tags_Schema.png) zu sehen.

Zur Erkennung von Musikdateien wird der Dienst von [AcoustID](https://acoustid.org/) verwendet, die Fingerabdrücke berechnet [Chromaprint](https://acoustid.org/chromaprint).
