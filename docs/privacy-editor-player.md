# Privacy Policy for Ares Editor and Ares Player

Last updated: December 2026

This is a translation of the [German privacy policy](datenschutz-editor-player.md). If the two differ, the German version applies.

This privacy policy applies to the programs Ares Editor, Ares Player and the command line player (Ares CmdLinePlayer) for Windows and Linux. Ares ("Aural RPG Experience System") plays music and sounds during role-playing sessions: you put a project together in the Editor, and the Player plays it. Ares is free software under the GNU General Public License. The Android app "Ares Controller" has its [own privacy policy](privacy.md).

In short: the programs work on your computer and in your local network. They collect no usage data and contain no advertising, no tracking and no crash reporting. They connect to the internet only for the features described below: the update check, the news, and in the Editor the identification of music, the shared tags database and the Freesound search. Except for the update check, you start these features yourself. You can switch the update check off.

## 1. Controller

Jörg Rüdenauer\
Schurwaldstraße 23\
71642 Ludwigsburg\
Germany\
E-mail: j.ruedenauer@googlemail.com

## 2. Data on your computer

The programs store their data only on your computer:

- **Projects** (`*.ares`, `*.apkg`) wherever you save them.
- **Settings** in the file `Ares.Editor.Settings.xml`, normally in your user profile (Windows: `%APPDATA%\Ares`), in the portable version next to the programs. They include, among other things, the music and sound folders, recently opened projects, the window layout, network ports, the address and password of a streaming server if you use one, and the user name for the tags database (see 4.2). The streaming password and the user name are stored unencrypted in this file.
- **The local tags database** (an SQLite file in the music folder) with the tags of your music files and the information the Editor has found out about these files (artist, album, title, AcoustID).

The Editor and the Player on the same computer exchange the project and settings through local mechanisms of the operating system (named pipes and lock files). No data is sent over the network for this.

You can change or delete this data yourself at any time. Uninstalling keeps settings, projects and the tags database. Delete the files yourself if you want to.

## 3. Player: local network

So that you can control the Player from a phone, a tablet or another computer, it offers features in your local network. You can switch them off in the Player's settings ("Enable Web Controller"; for the command line player with `--WebTcpPort=-1`).

### 3.1 Web server for remote control

The Player starts a web server (port 11113 by default). Through it, it serves the remote control for the browser, receives commands and reports its state: the loaded project with its modes and elements, the music being played, tags, volumes, messages and the project files in the folder of the current project.

The server requires no login and does not encrypt (HTTP). Any device that can reach your computer in the network can therefore control the Player and read its state. Use this feature only in networks you trust. On Windows, the installer can add a rule for this port to the Windows Firewall if you choose to.

This data stays between the Player and the devices that control it. It is not sent to the developer or to third parties.

### 3.2 Announcement in the local network

So that remote controls can find the Player, it announces itself while the web server is running:

- through mDNS/DNS-SD (service `_ares-web._tcp`) and
- every second through a UDP broadcast (to port 8009 by default).

These messages contain the computer name, the IP address and the port of the Player. All devices in the local network can receive them. They normally don't leave the local network.

### 3.3 Streaming

If you switch on streaming in the settings, the Player sends the music being played to the Icecast or Shoutcast server you entered there. The operator of that server is responsible for the processing of the data on it.

## 4. Connections to the internet

### 4.1 Updates and news

At start-up, the Editor and the Player check whether there is a new version. To do so, they ask GitHub for the latest published version of Ares (`api.github.com`) and, if there is a new one, load the list of changes (`raw.githubusercontent.com`). The Editor also loads a page with news about Ares from SourceForge (`aresrpg.sourceforge.net`). You can also start both yourself from the menu.

Only the technically necessary data is transmitted: your IP address and the identifier "Ares/" with the program's version number. No identifier of your computer or your installation is transmitted. If you download an update, the download page opens in your browser.

You can switch off the automatic check at start-up in the settings ("Check for update at program start").

Providers:

- GitHub Inc., 88 Colin P. Kelly Jr. Street, San Francisco, CA 94107, USA, a Microsoft company. GitHub processes the data according to its [privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement); the transfer to the USA is based on the EU-US Data Privacy Framework.
- SourceForge, operated by Slashdot Media, USA ([privacy statement](https://slashdotmedia.com/privacy-statement/)).

The legal basis is our legitimate interest in informing you about new versions and bug fixes (Art. 6(1)(f) GDPR).

### 4.2 Shared tags database (Editor)

In the Editor you can give your music files tags (for example mood or genre) and share these tags with other Ares users. This is what the Ares tags database is for, a service run by the developer. It replaces the former database at rpgmusictags.org and contains its data. The Editor connects to it only when you upload or download tags yourself.

**When uploading**, the Editor transmits for the selected files:

- artist, album, title and, if known, the AcoustID of the file (but not the file name or its location),
- the tags of the file and tags you have removed, with the names of the tags and categories in the languages in which you created them,
- a hash value (MD5) of your user name.

You enter the user name on the "Online Tags DB" page of the settings. It can be an e-mail address, but doesn't have to be. The user name itself doesn't leave your computer; the service only receives the hash value. It is used to count your tags when several users give a file different tags, and to count the users in the statistics. The hash value is a pseudonym, not a complete anonymisation: anyone who knows your user name can compute the same hash value. If you don't want that, use a user name that doesn't point to you.

**When downloading**, the Editor transmits artist, album, title and AcoustID of the selected files and receives the tags stored in the database for these files.

**Storage:** the uploaded data is stored permanently in the tags database so that other users can download it. The file information, the tags and, with the tags you uploaded, the hash value of your user name are stored. Other users receive only the file information and the tags, not the hash values. A statistic with totals (files, tags, users, albums, artists) is also publicly available.

**Operation:** the service runs on Microsoft Azure (Microsoft Ireland Operations Limited, One Microsoft Place, South County Business Park, Leopardstown, Dublin 18, Ireland) in a data centre in Sweden. Microsoft processes the data as a processor under the data protection terms for Microsoft products and services ([Microsoft privacy statement](https://www.microsoft.com/en-us/privacy/privacystatement)). With every request, the service technically processes your IP address. It uses it only in memory, to limit the number of requests per minute and to prevent abuse. It is neither stored nor logged. The service logs only the number of files and tags transferred.

In the settings you can choose a test database (for development, also run by the developer) or another server instead of the Ares tags database. The operator of another server is responsible for it.

The legal basis is your use of the feature, which you start yourself (Art. 6(1)(b) GDPR), and our legitimate interest in a shared tags database protected against abuse (Art. 6(1)(f) GDPR).

### 4.3 Identification of music (Editor)

When you import information about music files from MusicBrainz in the Editor, the Editor computes an acoustic fingerprint of each selected file on your computer (with Chromaprint). It sends this fingerprint and the file's duration to the AcoustID service and receives the AcoustID and the MusicBrainz identifier of the recording. With this identifier it asks MusicBrainz for artist, album and title. Neither the music file nor its name is transmitted.

Providers:

- AcoustID OÜ, Estonia ([privacy policy](https://acoustid.org/privacy)),
- MusicBrainz, a project of the MetaBrainz Foundation, USA ([privacy policy](https://metabrainz.org/privacy)).

Both receive your IP address and the identifier "Ares" with the version number. The legal basis is your use of the feature (Art. 6(1)(b) GDPR).

### 4.4 Freesound search (Editor)

In the window for searching audio sources you can search the sound database Freesound. The Editor sends your search terms and a program key of Ares to Freesound and loads preview images and sound previews of the results. When you take over a sound, it downloads its preview into your sound or music folder.

The provider is Freesound, a project of the Music Technology Group of Universitat Pompeu Fabra, Plaça de la Mercè 10–12, Barcelona, Spain ([privacy policy](https://freesound.org/help/privacy/)). Freesound receives your IP address. The legal basis is your use of the feature (Art. 6(1)(b) GDPR).

### 4.5 Web radio, help and links

- When you play a web radio element, the Editor or the Player connects to the server of the station you entered. The operator of the station is responsible for the processing of the data there.
- Help, homepage, forums and other links open in your browser. The privacy terms of the respective site apply there.

## 5. What the programs don't do

The programs

- require no user account,
- contain no advertising,
- use no analytics, tracking or crash reporting services,
- don't transmit music files, projects or file names to the developer or to third parties (exception: the streaming server you set up yourself),
- don't access the microphone or the camera.

The Player reads the keyboard to play elements when you press a key, if you wish also while another program is in the foreground. Key presses are neither stored nor passed on.

## 6. Obtaining the programs

When you download Ares from GitHub or SourceForge, these providers process data about your download according to their own privacy terms. The developer has no influence on this.

## 7. This page

This privacy policy is provided through GitHub Pages, a service of GitHub Inc. (address see 4.1). When you open this page, GitHub processes technically necessary data such as your IP address in order to deliver the page and to secure the service. You can find details in [GitHub's privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).

## 8. Contacting the developer

If you contact the developer by e-mail, your e-mail address and the content of your message are used only to deal with your request (Art. 6(1)(b) or (f) GDPR) and are deleted as soon as they are no longer needed for this, unless legal retention obligations apply.

## 9. Your rights

Under the General Data Protection Regulation (GDPR) you have the right of access (Art. 15), rectification (Art. 16), erasure (Art. 17), restriction of processing (Art. 18), data portability (Art. 20) and to object (Art. 21).

The developer holds personal data only in the tags database, and there only as the hash value of your user name with the tags you uploaded. If you would like information or want your contributions deleted, write to the address above and give the user name you used in the Editor. From it, the hash value can be computed and your contributions found. Without the user name, your contributions cannot be attributed to you.

You also have the right to lodge a complaint with a data protection supervisory authority (Art. 77 GDPR).

## 10. Children

The programs are not specifically aimed at children. The developer collects no data with which users could be identified, including from children.

## 11. Changes

If the programs change in a way that they process data differently, this privacy policy will be adapted. The version published on this page applies.
