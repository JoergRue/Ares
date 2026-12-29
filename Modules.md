# Ares Modules

Ares consists of several modules to

* enable reuse for several applications or plugins
* separate concerns clearly
* provide structure 

Those modules and their purpose are described here for a quick reference and overview over the Ares architecture.

## .NET modules (assemblies) for Editor and Players

### Ares.Data

Contains the data model for the Editor and Player. Persistency of the model is in a simple XML format; there are some helper functions to read and write it.

### Ares.Settings

Contains the settings for the Editor and Player (what can be changed in the settings dialog). Of particular importance are the music and sound directories. The 'basic' settings store where to find the other settings. The settings are also stored in a simple XML file.

### Ares.Tags

Contains the code to deal the music tags database, which is a [SQLite](https://www.sqlite.org/) database file located in the music root directory (accessed through Microsoft.Data.Sqlite); the schema can be seen in the file Tags.uxf which can be viewed e.g. with [UMLet](http://www.umlet.com/).

### Ares.CommonGUI

Contains GUI used both by the Editor and the Player (Avalonia): in particular the settings dialog and the about dialog, but also some utilities such as message boxes and file pickers. Both applications use the [Semi](https://github.com/irihitech/Semi.Avalonia) theme and [Material Design Icons](https://pictogrammers.com/library/mdi/) (`AresIcons`, `IconStyles.axaml`).

### Ares.Ipc

Contains logic to ensure a single instance of Editor and Player and to share data (especially settings) between them, using named pipes.

### Ares.ModelChecks

Contains checks which test the model for errors which are shown in the Editor error window or in the Player messages.

### Ares.Online

Contains code to communicate with web servers: GitHub releases for the update mechanism (new versions), and the news page on the homepage (GitHub Pages).

### Ares.WinSecurity

Contains a small executable that opens the web port in the Windows firewall. This must be a separate executable because it needs elevated rights. It receives the input through command-line parameters and writes output (if there are errors) to a temporary file.

### Ares.Playing

Contains all the logic to actually play the elements in the projects. The low-level playing of the files and applying effects to the individual files is made using the [Un4Seen Bass](http://www.un4seen.com/) library wrapped by [ManagedBass](https://github.com/ManagedBass/ManagedBass). Streaming to Icecast / Shoutcast servers uses the BASSenc add-ons. This module is also used in the Editor so that the user can test the elements there.

## .NET modules (assemblies) for Players

### Ares.Players

Contains common code for the players, in particular the communication with the Controllers:

- the web API (REST commands plus Server-Sent Events, see [WebApi.md](WebApi.md)), hosted with ASP.NET Core (Kestrel) in `Web/`. The same server delivers the web controller. The player announces itself over mDNS (service `_ares-web._tcp`);
- the UDP broadcast with which controllers find players.

### Ares.Player

Contains the Player GUI, an [Avalonia](https://avaloniaui.net/) program. Global keys are captured with [SharpHook](https://github.com/TolikPylypchuk/SharpHook).

### Ares.CmdLinePlayer

Contains the command line player executable. Based on Ares.Players. Handles input (mainly command line parameters) and output (to the console).

## Web controller

### Ares.WebController

The controller for browsers on phones, tablets and computers: a [Svelte](https://svelte.dev/) app (TypeScript, built with [Vite](https://vite.dev/)). The players serve it from their folder `WebController`; it talks to the player through the web API only. Swiping left and right goes through its pages (player, one page per mode, music, tags, project).

### Ares.WebController/android

The Android app: the same web controller, bundled with [Capacitor](https://capacitorjs.com/). A Kotlin plugin (`AresNativePlugin`) finds players through mDNS and the players' UDP broadcast, asks for the local network permission (Android 17) and passes the volume keys to the web controller, and opens web pages (the privacy policy) in the phone's browser. In the app, the controller's settings page also chooses the player.

## .NET modules (assemblies) for the Editor

### Ares.TagsImport

Contains the code for the Editor to communicate with various online services to import tags. Tags can be imported from [MusicBrainz](https://musicbrainz.org/), and uploaded to and downloaded from the online tags database of the Ares tags service (`Ares.TagsService`, formerly rpgmusictags.org). The music is identified using the [Chromaprint](https://acoustid.org/chromaprint) fingerprinting algorithm, or by artist and title.

### Ares.Editor.Actions

Contains most of the logic of the Editor in form of action classes which follow the command pattern. Using this pattern allows a simple implementation of undo and redo functionality.

### Ares.Editor.Controls

Contains Avalonia controls to edit the different elements of a Ares project. The actual editors are composed of these controls.

### Ares.Editor

Contains the Editor executable, including the main GUI, File and Project Explorer windows, editor windows for the project elements and several dialogs. The main GUI uses [Dock.Avalonia](https://github.com/wieslawsoltes/Dock) for the window management.

## Server

### Ares.TagsService

The tags service: an ASP.NET Core minimal API that hosts the global tags database, from which Editor users download tags and to which they upload theirs. It runs in Azure App Service against Azure SQL (a test and a production instance), or locally against a SQLite file, and uses the merge logic of Ares.Tags. Setup and API: [Ares.TagsService/README.md](Ares.TagsService/README.md).
