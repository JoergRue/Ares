# Privacy Policy for the App "Ares Controller"

Last updated: December 2026

This is a translation of the [German privacy policy](datenschutz.md). If the two differ, the German version applies.

This privacy policy applies to the Android app "Ares Controller" (package name `ares.controller.android`). The app is a remote control for the Ares Player, a program that plays music and sounds during role-playing sessions. Ares is free software under the GNU General Public License.

In short: the app collects no personal data, transmits no data to the developer or to third parties and communicates exclusively with Ares Players in your local network.

## 1. Controller

Jörg Rüdenauer\
Schurwaldstraße 23\
71642 Ludwigsburg\
Germany\
E-mail: j.ruedenauer@googlemail.com

## 2. What data the app processes

### 2.1 Communication with the Ares Player

The app controls an Ares Player running on a computer in your local network. It sends commands to the Player (for example switching the mode, starting or stopping music, changing the volume, opening a project) and receives its state from it: the loaded project with its modes and elements, the music being played, tags, volumes and messages.

This data is exchanged only between the app and the Player you use. It doesn't leave your local network and is not transmitted to the developer or to third parties. The app does not store it permanently.

The connection to the Player is not encrypted (HTTP), because the Player is meant to be reachable only in the local network. Other devices in the same network could therefore in principle read the communication. Use the app only in networks you trust.

### 2.2 Searching for players in the local network

To find players automatically, the app evaluates two kinds of messages that Ares Players send in your local network:

- announcements through mDNS/DNS-SD (service `_ares-web._tcp`) and
- UDP broadcasts of the Player (to port 8009 by default).

These messages contain the computer name, the IP address and the port of the Player. The app shows the players found in its settings and connects to one of them. It searches only while it is in the foreground. The list of players found is not stored.

### 2.3 Settings on your device

The app stores its settings locally on your device:

- the type of connection ("auto" or an address with port that you entered),
- the UDP port for the search,
- which messages are shown,
- which volume the volume keys change.

These settings don't leave your device. They are deleted when you uninstall the app or clear the app's data in the Android settings.

### 2.4 Volume keys

If you chose this in the settings, the volume keys of your device change the volume of the Player. The app reads the keys for this only while it is in the foreground and connected to a Player. No key presses are stored or passed on.

### 2.5 What the app doesn't do

The app

- requires no user account,
- contains no advertising,
- uses no analytics, tracking or crash reporting services,
- loads no content from the internet (the user interface is included in the app),
- doesn't access your location, contacts, photos, files, the microphone or the camera.

## 3. Permissions

The app requests the following Android permissions:

| Permission | Purpose |
|---|---|
| Nearby devices / local network (`ACCESS_LOCAL_NETWORK`) | Connecting to Ares Players in your local network. Android asks you for it at the first start; without this permission the app can't reach any Player. |
| Network access (`INTERNET`) | Technically required for any network connection, including the one to the Player in the local network. The app doesn't connect to servers on the internet. |
| Network and Wi-Fi state (`ACCESS_NETWORK_STATE`, `ACCESS_WIFI_STATE`) | Finding out whether there is a network connection. |
| Wi-Fi multicast (`CHANGE_WIFI_MULTICAST_STATE`) | Receiving the Players' announcements (mDNS and UDP broadcast) while the app is in the foreground. |

## 4. Getting the app from app stores

If you download the app from an app store such as Google Play, its operator processes data about your download and your device according to its own privacy terms. The developer has no influence on this. From the store, the developer receives at most aggregated statistics (for example the number of installations) and crash reports that Android sends to the store, if you have agreed to this on your device.

## 5. This page

This privacy policy is provided through GitHub Pages, a service of GitHub Inc., 88 Colin P. Kelly Jr. Street, San Francisco, CA 94107, USA. When you open this page, also from within the app, GitHub processes technically necessary data such as your IP address in order to deliver the page and to secure the service. You can find details in [GitHub's privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).

## 6. Contacting the developer

If you contact the developer by e-mail, your e-mail address and the content of your message are used only to deal with your request (Art. 6(1)(b) or (f) GDPR) and are deleted as soon as they are no longer needed for this, unless legal retention obligations apply.

## 7. Your rights

Under the General Data Protection Regulation (GDPR) you have the right of access (Art. 15), rectification (Art. 16), erasure (Art. 17), restriction of processing (Art. 18), data portability (Art. 20) and to object (Art. 21). As the developer receives no personal data from you through the app, there is usually no data held by the developer to which these rights could apply. You can change or delete your settings on the device yourself at any time.

You also have the right to lodge a complaint with a data protection supervisory authority (Art. 77 GDPR).

## 8. Children

The app is not specifically aimed at children and collects personal data from no one, including children.

## 9. Changes

If the app changes in a way that it processes data differently, this privacy policy will be adapted. The version published on this page applies.
