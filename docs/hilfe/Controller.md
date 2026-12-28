# Controller

[Hilfe](Start.md) · [Modell](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effekte](effekte.md) · [Homepage](../index.md) · [English](../en/hilfe/Controller.md)

## Allgemein

Mit dem Controller wählt man von einem anderen Gerät aus, welche Musik und welche Geräusche (genauer: welche [Modus-Elemente](Modell.md)) der [Player](Player.md) spielt. Den Controller gibt es auf zwei Arten:

- **Im Browser:** Der Player liefert den Controller selbst aus. Man öffnet einfach die Web-Adresse, die der Player unter „Netzwerk“ anzeigt (zum Beispiel `http://192.168.1.20:11113/`), im Browser eines Smartphones, Tablets oder Rechners. Am einfachsten scannt man dazu den QR-Code, den der Button neben der Adresse zeigt. Der Kommandozeilen-Player zeigt Adresse und QR-Code beim Start an.
- **Als Android-App:** Die App [„Ares Controller“](https://play.google.com/store/apps/details?id=ares.controller.android) sucht Player im Netzwerk von selbst und verbindet sich mit dem ersten, den sie findet.

Auf dem Gerät mit dem Controller braucht man weder das Projekt noch die Musik- und Geräuschdateien. Sie liegen auf dem Rechner mit dem Player; der Controller holt sich alles Nötige vom Player. Es können mehrere Controller gleichzeitig verbunden sein.

Gerät und Player müssen im gleichen Netzwerk sein. Findet der Controller den Player nicht, kann das mehrere Gründe haben:

- Der Player läuft nicht, oder der Web Controller ist in seinen Einstellungen ausgeschaltet.
- Eines der Geräte ist nicht im Netzwerk, oder das WLAN trennt die Geräte voneinander (z. B. ein Gäste-WLAN).
- Eine Firewall auf dem Rechner des Players blockiert die Verbindung. Unter Windows richtet die Installation die Freigabe auf Wunsch ein.
- Player und App verwenden unterschiedliche UDP-Ports für die Suche.

Der Controller verlangt kein Passwort und überträgt unverschlüsselt. Jeder im gleichen Netzwerk kann den Player also steuern; man sollte ihn deshalb nur in Netzwerken verwenden, denen man vertraut.

## Seiten

Unten gibt es Reiter für die Seiten. Man kann auch nach links und rechts wischen, um von einer Seite zur nächsten zu kommen; dabei hat jeder Modus eine eigene Seite.

- **Player:** die Lautstärken (Gesamt, Musik, Geräusche), das gerade gespielte Musikstück, der aktuelle Modus und die laufenden Elemente, sowie Buttons für „Alles stoppen“, den vorigen und nächsten Titel und „Titel wiederholen“.
- **Modi:** oben die Modi des Projekts, darunter die Elemente des angezeigten Modus als Buttons, mit denen man sie startet und stoppt. Wischen zeigt nur einen anderen Modus an; tippt man auf einen Modus oben, wechselt auch der Player in diesen Modus.
- **Musik:** die Stücke der laufenden Musikliste; tippt man auf ein Stück, wird es gespielt.
- **Tags:** die Auswahl der Musik über [Tags](Tags.md#player-und-controller): Kategorien und Tags, wie Tags verschiedener Kategorien verknüpft werden, die Überblendzeit und „Alle Tags entfernen“.
- **Projekt:** das geladene Projekt und die Projekte im gleichen Ordner, zwischen denen man wechseln kann; außerdem Einstellungen für die Wiedergabe (Musik auf allen Lautsprechern, Blenden beim vorigen oder nächsten Titel).

Über das Menü (⋮) oben rechts erreicht man die Einstellungen und Informationen über den Controller.

## Die Android-App

In den Einstellungen der App wählt man

- die **Verbindung zum Player:** „auto“ (die App sucht Player im Netzwerk) oder eine feste Adresse wie `192.168.1.20:11113`. Die gefundenen Player werden in einer Liste angezeigt;
- den **UDP-Port** für die Suche (normalerweise 8009, wie im Player);
- was die **Lautstärketasten** des Handys ändern: die Lautstärke des Handys oder eine der Lautstärken des Players.

Beim ersten Start fragt Android, ob die App auf Geräte im lokalen Netzwerk zugreifen darf („Geräte in der Nähe“). Ohne diese Berechtigung kann sie keinen Player erreichen. Die App sucht nur, solange sie im Vordergrund ist. Version der App und des Players müssen zusammenpassen.
