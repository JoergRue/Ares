# Datenschutzerklärung für die App „Ares Controller“

Stand: Dezember 2026

Diese Datenschutzerklärung gilt für die Android-App „Ares Controller“ (Paketname `ares.controller.android`). Die App ist eine Fernbedienung für den Ares Player, ein Programm, das Musik und Geräusche bei Rollenspielrunden abspielt. Ares ist freie Software unter der GNU General Public License.

Kurz gesagt: Die App sammelt keine personenbezogenen Daten, übermittelt keine Daten an den Entwickler oder an Dritte und kommuniziert ausschließlich mit Ares Playern in Ihrem lokalen Netzwerk.

## 1. Verantwortlicher

Jörg Rüdenauer\
Schurwaldstraße 23\
71642 Ludwigsburg\
E-Mail: j.ruedenauer@googlemail.com

## 2. Welche Daten die App verarbeitet

### 2.1 Kommunikation mit dem Ares Player

Die App steuert einen Ares Player, der auf einem Computer in Ihrem lokalen Netzwerk läuft. Dabei sendet sie Befehle an den Player (zum Beispiel Modus wechseln, Musik starten oder stoppen, Lautstärke ändern, Projekt öffnen) und empfängt von ihm dessen Zustand: das geladene Projekt mit seinen Modi und Elementen, die gespielte Musik, Tags, Lautstärken und Meldungen.

Diese Daten werden nur zwischen der App und dem von Ihnen genutzten Player ausgetauscht. Sie verlassen Ihr lokales Netzwerk nicht und werden weder an den Entwickler noch an Dritte übermittelt. Die App speichert sie nicht dauerhaft.

Die Verbindung zum Player ist nicht verschlüsselt (HTTP), weil der Player nur im lokalen Netzwerk erreichbar sein soll. Andere Geräte im selben Netzwerk könnten die Kommunikation daher grundsätzlich mitlesen. Nutzen Sie die App deshalb nur in Netzwerken, denen Sie vertrauen.

### 2.2 Suche nach Playern im lokalen Netzwerk

Um Player automatisch zu finden, wertet die App zwei Arten von Nachrichten aus, die Ares Player in Ihrem lokalen Netzwerk versenden:

- Ankündigungen per mDNS/DNS-SD (Dienst `_ares-web._tcp`) und
- UDP-Broadcasts des Players (standardmäßig an Port 8009).

Diese Nachrichten enthalten den Rechnernamen, die IP-Adresse und den Port des Players. Die App zeigt die gefundenen Player in ihren Einstellungen an und verbindet sich mit einem davon. Sie sucht nur, solange sie im Vordergrund ist. Die Liste der gefundenen Player wird nicht gespeichert.

### 2.3 Einstellungen auf Ihrem Gerät

Die App speichert ihre Einstellungen lokal auf Ihrem Gerät:

- die Verbindungsart („automatisch“ oder eine von Ihnen eingegebene Adresse mit Port),
- den UDP-Port für die Suche,
- welche Meldungen angezeigt werden,
- welche Lautstärke die Lautstärketasten ändern.

Diese Einstellungen verlassen Ihr Gerät nicht. Sie werden gelöscht, wenn Sie die App deinstallieren oder in den Android-Einstellungen die Daten der App löschen.

### 2.4 Lautstärketasten

Wenn Sie es in den Einstellungen gewählt haben, ändern die Lautstärketasten Ihres Geräts die Lautstärke des Players. Die App wertet die Tasten dafür nur aus, solange sie im Vordergrund ist und mit einem Player verbunden ist. Es werden keine Tastendrücke gespeichert oder weitergegeben.

### 2.5 Was die App nicht tut

Die App

- verlangt kein Benutzerkonto,
- enthält keine Werbung,
- verwendet keine Analyse-, Tracking- oder Absturzberichtsdienste,
- lädt keine Inhalte aus dem Internet nach (die Oberfläche ist in der App enthalten),
- greift nicht auf Ihren Standort, Ihre Kontakte, Fotos, Dateien, das Mikrofon oder die Kamera zu.

## 3. Berechtigungen

Die App fordert folgende Android-Berechtigungen an:

| Berechtigung | Zweck |
|---|---|
| Geräte in der Nähe / lokales Netzwerk (`ACCESS_LOCAL_NETWORK`) | Verbindung zu Ares Playern in Ihrem lokalen Netzwerk. Android fragt Sie beim ersten Start danach; ohne diese Berechtigung kann die App keinen Player erreichen. |
| Netzwerkzugriff (`INTERNET`) | Technisch nötig für jede Netzwerkverbindung, auch für die zum Player im lokalen Netzwerk. Die App verbindet sich nicht mit Servern im Internet. |
| Netzwerk- und WLAN-Status (`ACCESS_NETWORK_STATE`, `ACCESS_WIFI_STATE`) | Feststellen, ob eine Netzwerkverbindung besteht. |
| WLAN-Multicast (`CHANGE_WIFI_MULTICAST_STATE`) | Empfang der Ankündigungen der Player (mDNS und UDP-Broadcast), solange die App im Vordergrund ist. |

## 4. Bezug der App über App-Stores

Wenn Sie die App über einen App-Store wie Google Play herunterladen, verarbeitet dessen Betreiber Daten über Ihren Download und Ihr Gerät nach seinen eigenen Datenschutzbestimmungen. Darauf hat der Entwickler keinen Einfluss. Der Entwickler erhält vom Store gegebenenfalls nur zusammengefasste Statistiken (zum Beispiel Anzahl der Installationen) und Absturzberichte, die Android dem Store meldet, sofern Sie dem auf Ihrem Gerät zugestimmt haben.

## 5. Diese Seite

Diese Datenschutzerklärung wird über GitHub Pages bereitgestellt, einen Dienst der GitHub Inc., 88 Colin P. Kelly Jr. Street, San Francisco, CA 94107, USA. Wenn Sie diese Seite aufrufen, auch aus der App heraus, verarbeitet GitHub technisch notwendige Daten wie Ihre IP-Adresse, um die Seite auszuliefern und den Dienst abzusichern. Näheres finden Sie in der [Datenschutzerklärung von GitHub](https://docs.github.com/de/site-policy/privacy-policies/github-general-privacy-statement).

## 6. Kontaktaufnahme

Wenn Sie den Entwickler per E-Mail kontaktieren, werden Ihre E-Mail-Adresse und der Inhalt Ihrer Nachricht nur zur Bearbeitung Ihres Anliegens verwendet (Art. 6 Abs. 1 lit. b bzw. f DSGVO) und gelöscht, sobald sie dafür nicht mehr benötigt werden, sofern keine gesetzlichen Aufbewahrungspflichten bestehen.

## 7. Ihre Rechte

Nach der Datenschutz-Grundverordnung (DSGVO) haben Sie das Recht auf Auskunft (Art. 15), Berichtigung (Art. 16), Löschung (Art. 17), Einschränkung der Verarbeitung (Art. 18), Datenübertragbarkeit (Art. 20) und Widerspruch (Art. 21). Da der Entwickler über die App keine personenbezogenen Daten von Ihnen erhält, liegen bei ihm in der Regel keine Daten vor, auf die sich diese Rechte beziehen könnten. Ihre Einstellungen auf dem Gerät können Sie jederzeit selbst ändern oder löschen.

Sie haben außerdem das Recht, sich bei einer Datenschutz-Aufsichtsbehörde zu beschweren (Art. 77 DSGVO).

## 8. Kinder

Die App richtet sich nicht gezielt an Kinder und erhebt von niemandem personenbezogene Daten, auch nicht von Kindern.

## 9. Änderungen

Wenn sich die App so ändert, dass sie Daten anders verarbeitet, wird diese Datenschutzerklärung angepasst. Es gilt die jeweils auf dieser Seite veröffentlichte Fassung.
