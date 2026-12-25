# Datenschutzerklärung für Ares Editor und Ares Player

Stand: Dezember 2026

Diese Datenschutzerklärung gilt für die Programme Ares Editor, Ares Player und den Kommandozeilen-Player (Ares CmdLinePlayer) für Windows und Linux. Ares („Aural RPG Experience System“) spielt Musik und Geräusche bei Rollenspielrunden ab: Im Editor stellen Sie ein Projekt zusammen, der Player spielt es ab. Ares ist freie Software unter der GNU General Public License. Für die Android-App „Ares Controller“ gilt eine [eigene Datenschutzerklärung](datenschutz.md).

Kurz gesagt: Die Programme arbeiten auf Ihrem Rechner und in Ihrem lokalen Netzwerk. Sie sammeln keine Nutzungsdaten und enthalten keine Werbung, kein Tracking und keine Absturzberichte. Verbindungen ins Internet bauen sie nur für die unten beschriebenen Funktionen auf: die Suche nach Updates, die Neuigkeiten, und im Editor die Erkennung von Musik, die gemeinsame Tag-Datenbank und die Suche bei Freesound. Bis auf die Update-Suche starten Sie diese Funktionen selbst. Die Update-Suche können Sie abschalten.

## 1. Verantwortlicher

Jörg Rüdenauer\
Schurwaldstraße 23\
71642 Ludwigsburg\
E-Mail: j.ruedenauer@googlemail.com

## 2. Daten auf Ihrem Rechner

Die Programme speichern ihre Daten nur auf Ihrem Rechner:

- **Projekte** (`*.ares`, `*.apkg`) dort, wo Sie sie speichern.
- **Einstellungen** in der Datei `Ares.Editor.Settings.xml`, normalerweise im Benutzerprofil (Windows: `%APPDATA%\Ares`), in der portablen Version neben den Programmen. Dazu gehören unter anderem die Musik- und Geräuschordner, zuletzt geöffnete Projekte, Fenster-Layout, Netzwerk-Ports, gegebenenfalls Adresse und Passwort eines Streaming-Servers sowie der Benutzername für die Tag-Datenbank (siehe 4.2). Das Streaming-Passwort und der Benutzername stehen unverschlüsselt in dieser Datei.
- **Die lokale Tag-Datenbank** (eine SQLite-Datei im Musikordner) mit den Tags Ihrer Musikdateien und den Informationen, die der Editor zu diesen Dateien ermittelt hat (Interpret, Album, Titel, AcoustID).

Editor und Player auf demselben Rechner tauschen Projekt und Einstellungen über lokale Mechanismen des Betriebssystems aus (Named Pipes und Sperrdateien). Dabei werden keine Daten über das Netzwerk übertragen.

Sie können diese Daten jederzeit selbst ändern oder löschen. Beim Deinstallieren bleiben Einstellungen, Projekte und die Tag-Datenbank erhalten. Löschen Sie die Dateien bei Bedarf selbst.

## 3. Player: lokales Netzwerk

Damit Sie den Player von einem Smartphone, Tablet oder anderen Rechner aus steuern können, stellt er Funktionen im lokalen Netzwerk bereit. Sie können sie in den Einstellungen des Players abschalten (beim Kommandozeilen-Player mit `--WebTcpPort=-1`).

### 3.1 Web-Server für die Fernsteuerung

Der Player startet einen Web-Server (standardmäßig Port 11113). Über ihn liefert er die Fernsteuerung im Browser aus, nimmt Befehle entgegen und teilt seinen Zustand mit: das geladene Projekt mit seinen Modi und Elementen, die gespielte Musik, Tags, Lautstärken, Meldungen und die Projektdateien im Ordner des aktuellen Projekts.

Der Server verlangt keine Anmeldung und überträgt unverschlüsselt (HTTP). Jedes Gerät, das Ihren Rechner im Netzwerk erreicht, kann den Player daher steuern und seinen Zustand mitlesen. Nutzen Sie diese Funktion deshalb nur in Netzwerken, denen Sie vertrauen. Unter Windows richtet die Installation auf Wunsch eine Freigabe in der Windows-Firewall für diesen Port ein.

Diese Daten bleiben zwischen dem Player und den Geräten, die ihn steuern. Sie werden nicht an den Entwickler oder an Dritte übermittelt.

### 3.2 Ankündigung im lokalen Netzwerk

Damit Fernsteuerungen den Player finden, kündigt er sich an, solange der Web-Server läuft:

- per mDNS/DNS-SD (Dienst `_ares-web._tcp`) und
- jede Sekunde per UDP-Broadcast (standardmäßig an Port 8009).

Diese Nachrichten enthalten den Rechnernamen, die IP-Adresse und den Port des Players. Alle Geräte im lokalen Netzwerk können sie empfangen. Sie verlassen das lokale Netzwerk normalerweise nicht.

### 3.3 Streaming

Wenn Sie in den Einstellungen das Streaming einschalten, sendet der Player die gespielte Musik an den Icecast- oder Shoutcast-Server, den Sie dort angegeben haben. Für die Verarbeitung der Daten auf diesem Server ist dessen Betreiber verantwortlich.

## 4. Verbindungen ins Internet

### 4.1 Updates und Neuigkeiten

Editor und Player prüfen beim Start, ob es eine neue Version gibt. Dazu fragen sie bei GitHub die neueste veröffentlichte Version von Ares ab (`api.github.com`) und laden gegebenenfalls die Liste der Änderungen (`raw.githubusercontent.com`). Der Editor lädt außerdem eine Seite mit Neuigkeiten über Ares von SourceForge (`aresrpg.sourceforge.net`). Sie können beides auch über das Menü selbst auslösen.

Übertragen werden dabei nur die technisch nötigen Daten: Ihre IP-Adresse und die Kennung „Ares/“ mit der Versionsnummer des Programms. Es wird keine Kennung Ihres Rechners oder Ihrer Installation übertragen. Wenn Sie ein Update herunterladen, öffnet sich die Download-Seite in Ihrem Browser.

Die automatische Prüfung beim Start können Sie in den Einstellungen abschalten („Prüfe beim Programmstart auf Updates“).

Anbieter:

- GitHub Inc., 88 Colin P. Kelly Jr. Street, San Francisco, CA 94107, USA, ein Unternehmen von Microsoft. GitHub verarbeitet die Daten nach seiner [Datenschutzerklärung](https://docs.github.com/de/site-policy/privacy-policies/github-general-privacy-statement); die Übermittlung in die USA stützt sich auf das EU-US Data Privacy Framework.
- SourceForge, betrieben von Slashdot Media, USA ([Datenschutzerklärung](https://slashdotmedia.com/privacy-statement/)).

Rechtsgrundlage ist unser berechtigtes Interesse, Sie über neue Versionen und Fehlerbehebungen zu informieren (Art. 6 Abs. 1 lit. f DSGVO).

### 4.2 Gemeinsame Tag-Datenbank (Editor)

Im Editor können Sie Ihren Musikdateien Tags geben (zum Beispiel Stimmung oder Genre) und diese Tags mit anderen Ares-Nutzern teilen. Dazu dient die Ares-Tag-Datenbank, ein Dienst des Entwicklers. Er ersetzt die frühere Datenbank auf rpgmusictags.org und enthält deren Daten. Der Editor verbindet sich nur mit ihr, wenn Sie selbst Tags hoch- oder herunterladen.

**Beim Hochladen** überträgt der Editor für die ausgewählten Dateien:

- Interpret, Album, Titel und, falls ermittelt, die AcoustID der Datei (aber nicht den Dateinamen oder den Speicherort),
- die Tags der Datei und Tags, die Sie entfernt haben, mit den Namen der Tags und Kategorien in den Sprachen, in denen Sie sie angelegt haben,
- einen Prüfwert (MD5-Hash) Ihres Benutzernamens.

Den Benutzernamen geben Sie auf der Seite „Online-Tag-DB“ der Einstellungen an. Das kann eine E-Mail-Adresse sein, muss es aber nicht. Der Benutzername selbst verlässt Ihren Rechner nicht; der Dienst erhält nur den Prüfwert. Mit ihm werden Ihre Tags gezählt, wenn mehrere Nutzer einer Datei unterschiedliche Tags geben, und die Zahl der Nutzer in der Statistik ermittelt. Der Prüfwert ist ein Pseudonym, keine vollständige Anonymisierung: Wer Ihren Benutzernamen kennt, kann denselben Prüfwert berechnen. Verwenden Sie daher, wenn Sie das nicht möchten, einen Benutzernamen, der nicht auf Sie schließen lässt.

**Beim Herunterladen** überträgt der Editor für die ausgewählten Dateien Interpret, Album, Titel und AcoustID und erhält die Tags, die in der Datenbank zu diesen Dateien gespeichert sind.

**Speicherung:** Die hochgeladenen Daten werden dauerhaft in der Tag-Datenbank gespeichert, damit andere Nutzer sie herunterladen können. Gespeichert werden die Dateiangaben, die Tags und der Prüfwert des Benutzernamens bei den Tags, die Sie hochgeladen haben. Andere Nutzer erhalten nur die Dateiangaben und die Tags, nicht die Prüfwerte. Öffentlich abrufbar ist außerdem eine Statistik mit Gesamtzahlen (Dateien, Tags, Nutzer, Alben, Interpreten).

**Betrieb:** Der Dienst läuft bei Microsoft Azure (Microsoft Ireland Operations Limited, One Microsoft Place, South County Business Park, Leopardstown, Dublin 18, Irland) in einem Rechenzentrum in Schweden. Microsoft verarbeitet die Daten als Auftragsverarbeiter nach den Datenschutzbestimmungen für Microsoft-Produkte und -Dienste ([Datenschutzerklärung von Microsoft](https://www.microsoft.com/de-de/privacy/privacystatement)). Bei jeder Anfrage verarbeitet der Dienst technisch Ihre IP-Adresse. Er verwendet sie nur im Arbeitsspeicher, um die Zahl der Anfragen pro Minute zu begrenzen und Missbrauch zu verhindern. Sie wird nicht gespeichert und nicht protokolliert. Der Dienst protokolliert nur die Zahl der übertragenen Dateien und Tags.

In den Einstellungen können Sie statt der Ares-Tag-Datenbank eine Test-Datenbank (für die Entwicklung, ebenfalls beim Entwickler) oder einen anderen Server wählen. Für einen anderen Server ist dessen Betreiber verantwortlich.

Rechtsgrundlage ist Ihre Nutzung der Funktion, die Sie selbst auslösen (Art. 6 Abs. 1 lit. b DSGVO), und unser berechtigtes Interesse an einer gemeinsamen, vor Missbrauch geschützten Tag-Datenbank (Art. 6 Abs. 1 lit. f DSGVO).

### 4.3 Erkennung von Musik (Editor)

Wenn Sie im Editor Informationen zu Musikdateien aus MusicBrainz importieren, berechnet der Editor auf Ihrem Rechner einen akustischen Fingerabdruck jeder ausgewählten Datei (mit Chromaprint). An den Dienst AcoustID sendet er diesen Fingerabdruck und die Dauer der Datei und erhält die AcoustID und die MusicBrainz-Kennung der Aufnahme. Mit dieser Kennung fragt er bei MusicBrainz Interpret, Album und Titel ab. Weder die Musikdatei noch ihr Name werden übertragen.

Anbieter:

- AcoustID OÜ, Estland ([Datenschutzerklärung](https://acoustid.org/privacy)),
- MusicBrainz, ein Projekt der MetaBrainz Foundation, USA ([Datenschutzerklärung](https://metabrainz.org/privacy)).

Beide erhalten dabei Ihre IP-Adresse und die Kennung „Ares“ mit der Versionsnummer. Rechtsgrundlage ist Ihre Nutzung der Funktion (Art. 6 Abs. 1 lit. b DSGVO).

### 4.4 Suche bei Freesound (Editor)

Im Fenster für die Suche nach Audioquellen können Sie die Geräusch-Datenbank Freesound durchsuchen. Der Editor sendet Ihre Suchbegriffe und einen Programmschlüssel von Ares an Freesound und lädt Vorschaubilder und Hörproben der Ergebnisse. Wenn Sie ein Geräusch übernehmen, lädt er dessen Hörprobe in Ihren Geräusche- oder Musikordner.

Anbieter ist Freesound, ein Projekt der Music Technology Group der Universitat Pompeu Fabra, Plaça de la Mercè 10–12, Barcelona, Spanien ([Datenschutzerklärung](https://freesound.org/help/privacy/)). Freesound erhält dabei Ihre IP-Adresse. Rechtsgrundlage ist Ihre Nutzung der Funktion (Art. 6 Abs. 1 lit. b DSGVO).

### 4.5 Webradio, Hilfe und Links

- Wenn Sie ein Webradio-Element abspielen, verbinden sich Editor oder Player mit dem Server des Senders, den Sie eingetragen haben. Für die Verarbeitung der Daten dort ist der Betreiber des Senders verantwortlich.
- Hilfe, Homepage, Forum und andere Links öffnen sich in Ihrem Browser. Dabei gelten die Datenschutzbestimmungen der jeweiligen Seite.

## 5. Was die Programme nicht tun

Die Programme

- verlangen kein Benutzerkonto,
- enthalten keine Werbung,
- verwenden keine Analyse-, Tracking- oder Absturzberichtsdienste,
- übertragen keine Musikdateien, Projekte oder Dateinamen an den Entwickler oder an Dritte (Ausnahme: der Streaming-Server, den Sie selbst einrichten),
- greifen nicht auf Mikrofon oder Kamera zu.

Die Tastatur wertet der Player aus, um Elemente auf Tastendruck abzuspielen, auf Wunsch auch, wenn ein anderes Programm im Vordergrund ist. Tastendrücke werden nicht gespeichert oder weitergegeben.

## 6. Bezug der Programme

Wenn Sie Ares von GitHub oder SourceForge herunterladen, verarbeiten diese Anbieter Daten über Ihren Download nach ihren eigenen Datenschutzbestimmungen. Darauf hat der Entwickler keinen Einfluss.

## 7. Diese Seite

Diese Datenschutzerklärung wird über GitHub Pages bereitgestellt, einen Dienst der GitHub Inc. (Anschrift siehe 4.1). Wenn Sie diese Seite aufrufen, verarbeitet GitHub technisch notwendige Daten wie Ihre IP-Adresse, um die Seite auszuliefern und den Dienst abzusichern. Näheres finden Sie in der [Datenschutzerklärung von GitHub](https://docs.github.com/de/site-policy/privacy-policies/github-general-privacy-statement).

## 8. Kontaktaufnahme

Wenn Sie den Entwickler per E-Mail kontaktieren, werden Ihre E-Mail-Adresse und der Inhalt Ihrer Nachricht nur zur Bearbeitung Ihres Anliegens verwendet (Art. 6 Abs. 1 lit. b bzw. f DSGVO) und gelöscht, sobald sie dafür nicht mehr benötigt werden, sofern keine gesetzlichen Aufbewahrungspflichten bestehen.

## 9. Ihre Rechte

Nach der Datenschutz-Grundverordnung (DSGVO) haben Sie das Recht auf Auskunft (Art. 15), Berichtigung (Art. 16), Löschung (Art. 17), Einschränkung der Verarbeitung (Art. 18), Datenübertragbarkeit (Art. 20) und Widerspruch (Art. 21).

Personenbezogene Daten liegen beim Entwickler nur in der Tag-Datenbank vor, und dort nur als Prüfwert Ihres Benutzernamens bei den Tags, die Sie hochgeladen haben. Wenn Sie Auskunft möchten oder Ihre Beiträge gelöscht haben möchten, schreiben Sie an die oben genannte Adresse und nennen Sie den Benutzernamen, den Sie im Editor verwendet haben. Daraus lässt sich der Prüfwert berechnen und Ihre Beiträge finden. Ohne den Benutzernamen können Ihre Beiträge nicht zugeordnet werden.

Sie haben außerdem das Recht, sich bei einer Datenschutz-Aufsichtsbehörde zu beschweren (Art. 77 DSGVO).

## 10. Kinder

Die Programme richten sich nicht gezielt an Kinder. Der Entwickler erhebt keine Daten, mit denen er Nutzer identifizieren könnte, auch nicht von Kindern.

## 11. Änderungen

Wenn sich die Programme so ändern, dass sie Daten anders verarbeiten, wird diese Datenschutzerklärung angepasst. Es gilt die jeweils auf dieser Seite veröffentlichte Fassung.
