# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What Ares is

Ares ("Aural RPG Experience System") plays music and sound effects during tabletop RPG sessions.

- **Editor**: the GM builds a *project* (`*.ares`, XML). A project holds *modes* (e.g. "Combat", "Tavern"). Each mode holds *mode elements* (music lists, sound effects, macros…), each fired by a key or by another element finishing.
- **Player**: loads a project and plays elements when triggered. It runs as a WinForms GUI (`Ares.Player`), a console or daemon app (`Ares.CmdLinePlayer`, also on Linux/Raspberry Pi via Mono), or an Android app (`Ares.Player_Android`, Xamarin).
- **Controller**: remote control for the Player, over a custom TCP protocol (Java Swing app, Java Android app, .NET plugins) or in a browser (pages served by the Player through ServiceStack).

The code dates from about 2010–2017 (last release 3.4.0). It is GPL-licensed. Comments and identifiers are in English; UI strings come in English and German.

## Modernization roadmap (in progress)

Each step gets its own branch and is merged into **`AresNext`**. The old code stays on `master`.

1. Remove the Java controller app (`Ares.Controller/Ares.Controller`, the Swing GUI), plus these components that are no longer wanted:
   - the Tasker plugin (`Ares.Controller/locale_plugin`)
   - the MeisterGeister plugin (`Ares.MGPlugin`, `MPControllerTest`, `Ares.Controllers.sln`, `Ares.Online/Ares.Online_MG.csproj`)
   - the MediaPortal plugin (`Ares.Plugin`, `Ares_MediaPortal.sln`, the `*_MP.csproj` variants, `Libraries_MP`, the `MEDIAPORTAL`/`MEDIA_PORTAL` code paths)
   - the .NET controller library `Ares.Controllers` (only those two plugins used it)
   - the online tags database server (`Ares.GlobalDB.Service`, `Ares.GlobalDB.StandaloneHost`, `Ares.GlobalDb.Web`, `Ares.GlobalDB.sln`, `Ares.Tags/Ares.Tags_Web.csproj`)
2. Move the .NET code to **.NET 10** (SDK-style projects)
3. Replace WinForms with **Avalonia** (Editor, Player GUI, CommonGUI, Online dialogs)
4. Replace the hand-written TCP protocol with a standard one
5. Replace the ServiceStack/Razor/jQuery Mobile web pages with a modern web app
6. Rework the Android app to use the new web app
7. Replace the InnoSetup installer with something modern

Keep this file up to date as each step lands. Record decisions here, such as which protocol or web framework was chosen.

### Things to watch for in the roadmap

- **Step 1**: the Android controller (`Ares.Controller/Android`) depends on the shared Java library `Ares.Controller/Ares.Controllers`. Removing the Swing app must **not** remove that library until step 6. Removing the GlobalDB *server* does not remove the Editor's *client* for rpgmusictags.org (`Ares.TagsImport/GlobalDB.cs`, the Editor's online-DB dialogs). Keep `Ares.GlobalDbImportTest` and `Ares.GlobalDbUploadTest` too: they test `Ares.Tags` import/export logic, not the server. Whether rpgmusictags.org still runs, and so whether the client should stay, is an open question. Also update `Setup/Ares_Setup.iss` (the "Controller" component, the `[Run]` entry, the type "Controller_only"), `Build_All.cmd`/`Prepare_Setup.cmd` (ant calls), `build.xml` (the `Version.java` replacement), `HowToBuild.md` and `Modules.md`.
- **Step 2**: every module has several `.csproj` files that compile the *same* sources with different symbols (see below). On .NET 10 these should become one SDK-style project per module, multi-targeted where needed. The native-binary folders `Libraries*` (BASS, SQLite, chromaprint) need to become NuGet packages or `runtimes/<rid>/native` assets.
- **Step 2/3**: Windows-only code. `Ares.Ipc` uses Win32 shared memory and window messages via P/Invoke. `Ares.WinSecurity` configures the firewall through COM. `Ares.Player` has global keyboard hooks via `MouseKeyboardActivityMonitor.dll`. The Editor uses the DockPanel Suite (`WeifenLuo.WinFormsUI.Docking`). `HtmlRenderer` and `System.Data.SQLite` are also involved. Each needs a cross-platform replacement.
- **Step 4/5**: three ways into the player currently exist side by side behind the `INetwork` interface (see "Player ↔ Controller communication"). After step 1, the Android controller is the only remaining client that speaks the legacy protocol (the Android player hosts it as a server).
- No .NET SDK or Mono is installed on the dev machine yet (only `java`). Install the .NET 10 SDK before step 2.

## Repository layout

| Path | Purpose |
|---|---|
| `Ares.Data` | Data model (project, modes, elements, effects, triggers, macros), XML persistence, `.apkg` packed import/export. Entry point: static `DataModule` (ProjectManager, ElementFactory, ElementRepository, MacroFactory) |
| `Ares.Settings` | Settings in `Ares.Editor.Settings.xml`; `BasicSettings` (`Ares.Editor.BasicSettings.xml`) says where those live. Portable mode = settings next to the exe, otherwise `%APPDATA%/Ares`. Samba helpers for Android |
| `Ares.Playing` | Playback engine on Un4seen **BASS** / Bass.Net (`BassInit`, `FilePlayer`, `MusicPlayer`, `MacroPlayer`, `StartElementPlayer`, Icecast/Shoutcast `BassStreamer`). Static `PlayingModule`; callback interfaces `IProjectPlayingCallbacks` and `IElementPlayingCallbacks`. The Editor uses it too, to preview elements |
| `Ares.ModelChecks` (assembly `Ares.ModelInfo`) | Project validation (missing files, references), import/export, playlists, file search |
| `Ares.Tags` | Music-tag database (SQLite file in the music root; schema in `Tags.uxf`, UMLet). Also used by the online GlobalDB server (until step 1) |
| `Ares.TagsImport` | Editor: tag import from MusicBrainz and rpgmusictags.org (Chromaprint/AcoustID fingerprinting) |
| `Ares.AudioSource`, `Ares.AudioSource.Freesound` | Plugin interface plus a Freesound.org search plugin for the Editor (loaded from `plugins/*.dll` by `Ares.Editor/PluginManager.cs`). The API key goes in `ApiKey.cs` (gitignored; see `ApiKey.example.cs`) |
| `Ares.Ipc` | Single-instance check and shared memory between Editor and Player (Win32) |
| `Ares.Online` | Update/news check against SourceForge, plus WinForms dialogs |
| `Ares.CommonGUI` | WinForms dialogs shared by Editor and Player (settings, about, progress) |
| `Ares.Players` | Shared player logic: `PlayingControl` (wraps the engine), `Network.cs` (UDP discovery and legacy TCP protocol), `WebNetwork.cs` (ServiceStack self-host plus Razor views in `Views/`) |
| `Ares.Player` | WinForms player GUI (`Player.cs` implements `INetworkClient`) |
| `Ares.CmdLinePlayer` | Console/daemon player (NDesk.Options: `--TcpPort`, `--WebTcpPort`, `--UdpPort`, `--Daemon`, `--NonInteractive`, …). Also implements `INetworkClient`, largely duplicating `Ares.Player` |
| `Ares.Player_Android` | Xamarin.Android player (package `de.joerg_ruedenauer.ares_player`, `PlayerService`) |
| `Ares.Editor`, `Ares.Editor.Controls`, `Ares.Editor.Actions` | WinForms Editor (~37k lines). `Actions` implements the command pattern for undo/redo (`Action`, `Actions`); `Controls` holds the element editor controls; `Editor` has `MainForm`, the docking windows, `ElementEditors/` and `Dialogs/` |
| `Ares.WinSecurity` | Small elevated exe: firewall rule and URL ACL for the web port. Run by the setup and the Player |
| `Ares.Controllers` | .NET controller client library (legacy TCP protocol) — **to be removed (step 1)** |
| `Ares.MGPlugin`, `MPControllerTest` | Controller plugin for the "MeisterGeister" app, plus a test app — **to be removed (step 1)** |
| `Ares.Plugin` | MediaPortal plugin (.NET 3.5): a proxy that starts a CmdLinePlayer — **to be removed (step 1)** |
| `Ares.GlobalDB.*`, `Ares.GlobalDb.Web` | Online tags DB server (rpgmusictags.org), ServiceStack 3.9 / IIS. Separate product — **to be removed (step 1)** |
| `Ares.*Test` | Console-exe test harnesses with `Testcases/` folders (no unit-test framework) |
| `Ares.Controller/Ares.Controllers` | Java: shared controller library (network, model) |
| `Ares.Controller/Ares.Controller` | Java: Swing controller (ant, launch4j, Synthetica L&F jars) — **to be removed** |
| `Ares.Controller/Android` | Java Android controller (old ant/Eclipse layout, `android-15`, minSdk 7, library ref `../Ares.Controllers`) |
| `Ares.Controller/locale_plugin` | Tasker/Locale plugin (gradle), uses the `Ares.Controllers` jar — **to be removed (step 1)** |
| `Libraries`, `Libraries_Linux*`, `Libraries_Android`, `Libraries_MP` | Checked-in third-party binaries, per platform (BASS, ServiceStack, SQLite, DockPanel…) |
| `Setup/Ares_Setup.iss` | InnoSetup script (components Player, Editor, Controller) |
| `Ares.build` | NAnt build (msbuild + copy into `build/`) |
| `Build_All.cmd`, `Prepare_Setup.cmd`, `build.xml` | Windows release scripts; `build.xml` (ant) stamps version numbers into `AssemblyInfo.cs`, `.iss` and `Version.java` |
| `Ares_Portable` | Template folders for the portable zips |

### Solutions

- `Ares.sln`: Windows Editor and Player (.NET Framework 4.0/4.5)
- `Ares.MonoPlayer.sln`: Linux build, using the `*_Mono.csproj` files
- `Ares.AndroidPlayer.sln`: Xamarin Android player (`*_Android.csproj`)
- `Ares.Controllers.sln`: MeisterGeister plugin
- `Ares_MediaPortal.sln`: MediaPortal plugin (`*_MP.csproj`, .NET 3.5)
- `Ares.GlobalDB.sln`: online tags DB
- `Ares_Test.sln`: tag import/upload test harnesses

### Multi-platform via parallel csproj files and symbols

The same `.cs` files are compiled by several project files. Platform differences go through preprocessor symbols:

- `MONO`: Linux/Mono build (`#if !MONO` appears about 70 times)
- `ANDROID` (always together with `MONO`): Xamarin Android. Samba file access, `AndroidStringResources.cs` replacing `.resx`
- `MEDIAPORTAL`: .NET 3.5 subset
- `DEBUG_SAMBA`, `DEBUG_SERVICE_STACK`: debug switches

When editing shared code, keep every variant compiling, or remove a variant deliberately as part of a roadmap step.

## Data model essentials

- `IProject` → `IMode` (with `KeyCode`) → `IModeElement` (with an `ITrigger`: `KeyTrigger`, `ElementFinishTrigger` or `NoTrigger`; flags such as `IsVisibleInPlayer`) → wraps an `IElement`.
- Element kinds (see `IElementVisitor`): file element, web radio, sequential/parallel/choice containers, sequential/random background music lists, background sounds, macros (with commands such as wait/start/stop/tag and conditions), references, music-by-tags.
- `IEffects` on file elements: volume, fades, crossfade, pitch, balance and panning, volume dB, speaker assignment, reverb, tempo, cue in/out.
- Elements have integer IDs, used across the network to identify music list entries and mode elements.
- Files: project `*.ares` (XML via `XmlHelpers`); packed project `*.apkg` (zip with project and media, importable through the Player/Controller with progress reporting).

## Player ↔ Controller communication (current state)

`Ares.Players.Networks` combines up to two `INetwork` implementations, chosen by the settings `UseLegacyNetwork` and `UseWebNetwork`:

1. **UDP discovery**: the player broadcasts to `255.255.255.255:UdpPort` (default **8009**) the UTF-8 string
   `machineName|tcpPort[|ipAddress]|PLAYER_VERSION(=4)|useLegacy|useWeb|webPort`.
2. **Legacy TCP** (`CustomIpNetwork` in `Network.cs`, default port **11112**): one client at a time.
   - Handshake: the client sends 4 ASCII digits (length), then its UTF-8 name.
   - Client → player: 1 command byte plus payload. Ints are 32-bit big-endian, strings are 16-bit length + UTF-8.
     0 key (2-byte key code), 1 disconnect, 2 volume (target, value), 5 ping, 6 open project (string), 7 select music element, 8 switch mode element, 9 repeat, 10 switch tag (cat, tag, on), 11 remove all tags, 12 tag category combination, 13 request project list, 14 tag fading (time, onlyOnChange), 15 music on all speakers, 16 previous/next fading (option, time).
   - Player → client: 1 message-ID byte plus payload. 0 mode changed, 1 element active/inactive, 2 music info (long/short title), 3 error, 4 volume, 5 disconnect, 6 project changed, 7 all stopped, 8 music list (multi-packet), 9 ping (carries the player version), 10 repeat, 11 possible tags (categories/tags, multi-packet), 12 active tags, 13 tag changed, 14 category combination, 15 project list, 16 project model (start/mode/element/end packets), 17 tag fading, 18 music on all speakers, 19 previous/next fading, 20 import progress.
   - Ping every 10 s; watchdog disconnects after 50 s without a ping. Keys are mapped between `Ares.Data.Keys` and protocol key codes (`PrepareKeysMaps`).
   - Clients that implement this protocol: `Ares.Controller/Ares.Controllers` (Java), `Ares.Controllers` (.NET), `Ares.Plugin` (proxy).
3. **Web** (`WebNetwork.cs`, default port **11113**): a ServiceStack `AppHostHttpListenerBase` with `CultureAwareRazorFormat` (views `*.cshtml` / `*.de.cshtml` in `Ares.Players/Views`, jQuery 2.1 + jQuery Mobile 1.4.5). REST routes include `/Control`, `/Modes`, `/Elements`, `/Tags`, `/Playlist`, `/Settings`, `/GetProjects`, `/changeVolume`, `/selectMode`, `/triggerElement`, `/mainControl`, `/switchTag`, …. Push to the browser goes through `ServerEventsFeature` (SSE) with channels such as "Tags". On Windows the `http://+:port/` listener needs a URL ACL, which is why `Ares.WinSecurity` exists.

The player hosts (`Ares.Player`, `Ares.CmdLinePlayer`, `Ares.Player_Android`) implement `INetworkClient`. Through it the network layer calls back into the host for key presses, volume changes, project switches, tag changes and so on.

## Building (legacy, before step 2)

- The original tools are Windows-only: Visual Studio 2015, Xamarin Studio, NAnt, ant/JDK, launch4j and InnoSetup 5, with hard-coded `D:\…` paths in `Build_All.cmd`.
- Native and third-party DLLs are copied from `Libraries*` into the output by hand or by `Ares.build`. They are not NuGet references.
- See `HowToBuild.md` for details. Releases go to `build/output` (gitignored).
- Signing: `CodeSigning/sign.cmd` plus a gitignored `.pfx` and `signing_password.cmd`.

## Conventions

- C# sources use **CRLF** line endings and a GPL license header. Keep both when editing existing files.
- Localization: `.resx` with a `.de.resx` sibling (`StringResources`). Android uses `Resources/values` and `values-de`. Razor views have `.de.cshtml` variants. Add German translations alongside English for any new UI text.
- User-visible changes are recorded in `ChangeLog.txt` **and** `ChangeLog_de.txt`.
- Commit or push only when asked. Each roadmap step goes on its own branch off `AresNext`.
