# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What Ares is

Ares ("Aural RPG Experience System") plays music and sound effects during tabletop RPG sessions.

- **Editor**: the GM builds a *project* (`*.ares`, XML). A project holds *modes* (e.g. "Combat", "Tavern"). Each mode holds *mode elements* (music lists, sound effects, macros…), each fired by a key or by another element finishing.
- **Player**: loads a project and plays elements when triggered. It runs as a WinForms GUI (`Ares.Player`), a console or daemon app (`Ares.CmdLinePlayer`, .NET 10, also on Linux/Raspberry Pi), or an Android app (`Ares.Player_Android`, Xamarin).
- **Controller**: remote control for the Player, over a custom TCP protocol (Java Android app). The browser controller (ServiceStack pages) was removed in step 2; a new web app follows in step 5.

The code dates from about 2010–2017 (last release 3.4.0). It is GPL-licensed. Comments and identifiers are in English; UI strings come in English and German.

## Modernization roadmap (in progress)

Each step gets its own branch and is merged into **`AresNext`**. The old code stays on `master`.

1. ✅ Remove unwanted components (branch `step1-remove-components`): the Java Swing controller, the Tasker plugin, the MeisterGeister and MediaPortal plugins, the .NET controller library `Ares.Controllers`, and the online tags database server (GlobalDB). The `MEDIAPORTAL` code paths and the "update the MeisterGeister plugin" logic in `Ares.Online` went with them. The setup no longer has a Controller component (setup types are now "Editor and Player" and "Player only").
2. ✅ Move the .NET code to **.NET 10** (branch `step2-dotnet10`). Decisions and results:
   - One SDK-style project per module, solution `Ares.slnx`. Common settings (version, output folder `bin/<Configuration>/`, TFMs) in `Directory.Build.props`; `Directory.Build.targets` copies the native BASS libraries. The GUI projects target `net10.0-windows` (WinForms, until step 3), everything else `net10.0`.
   - The `*_Mono.csproj`/`*_Android.csproj` variants and the old `.sln` files are gone. `MONO` no longer exists: Windows-only GUI code kept its Windows branch, shared code checks `OperatingSystem.IsWindows()` at runtime (e.g. settings shared memory in `Ares.Settings`). `ANDROID` code paths are kept for step 6.
   - **Bass.Net → ManagedBass** (NuGet). Native BASS 2.4.18 and add-ons per runtime in `Libraries/native/<rid>` (win-x64, linux-x64, linux-arm64, linux-arm; see the README there). Streaming uses BASSenc's own Ogg/MP3/Opus encoders and casting instead of external encoder executables; WAV/WMA streaming is gone. bass_fx's old reverb is replaced by Freeverb (`FilePlayer.CreateReverbParameters`); volume dB uses BASS's own volume effect. Tags/duration come from `Ares.ModelInfo.AudioFileTags`.
   - **System.Data.SQLite → Microsoft.Data.Sqlite**. `Ares.Tags/DbUtils.cs` emulates two System.Data.SQLite behaviours the code relies on: commands join the connection's current transaction (`BeginTrackedTransaction`), and parameters bind null values and match names case-insensitively (`NullTolerantCommand`). Create commands only through `DbUtils.CreateDbCommand`.
   - **RestSharp → HttpClient + System.Text.Json** (Freesound plugin, AcoustID/MusicBrainz, rpgmusictags.org client). ServiceStack.Text stays for the JSV tag export format.
   - **ServiceStack web host removed** (`WebNetwork.cs`, Razor views). `UseWebNetwork` has no effect until step 5; UDP discovery reports `useWeb=false`.
   - **BinaryFormatter** removed: `Ares.Ipc.SharedMemory` serializes as JSON.
   - DockPanelSuite 3.1 (VS2005 theme), HtmlRenderer.WinForms 1.5.2, SharpZipLib 1.4, firewall COM late-bound in `Ares.WinSecurity`.
   - The Xamarin Android player can't be built until step 6 (sources and `Libraries_Android` kept).
3. Replace WinForms with **Avalonia** (Editor, Player GUI, CommonGUI, Online dialogs)
4. Replace the hand-written TCP protocol with a standard one
5. Replace the ServiceStack/Razor/jQuery Mobile web pages with a modern web app
6. Rework the Android app to use the new web app
7. Replace the InnoSetup installer with something modern

Keep this file up to date as each step lands. Record decisions here, such as which protocol or web framework was chosen.

### Things to watch for in the roadmap

- **Left over from step 1**: the Editor still has a *client* for rpgmusictags.org (`Ares.TagsImport/GlobalDB.cs`, `Ares.Editor/Dialogs/OnlineDbPage.cs`, `OnlineDbResultDialog.cs`, and calls in `MainForm.cs` and `FileTagsEditor.cs`), and `Ares.GlobalDbImportTest`/`Ares.GlobalDbUploadTest` test the matching `Ares.Tags` import/export logic. Whether rpgmusictags.org still runs, and so whether the client should stay, is an open question. The shared Java library `Ares.Controller/Ares.Controllers` stays because the Android controller uses it (until step 6).
- **Left over from step 2** (not verifiable on Linux, check on Windows): the WinForms Editor and Player were only compiled, never run, on .NET 10. Risks: clipboard and drag & drop of `[Serializable]` objects (Editor `FileExplorer.cs`, `ProjectExplorer.cs`; .NET 10 restricts BinaryFormatter-based clipboard data), DockPanelSuite 2.9 → 3.1 layout files, HtmlRenderer, the shared-memory IPC. The NAnt/`Build_All.cmd`/InnoSetup scripts still expect the old build (step 7). The test harnesses' reference logs were made on Windows: on Linux, paths with `\` and SQL result order differ.
- **Step 3**: Windows-only code that needs replacing: `Ares.Ipc` (Win32 shared memory, window messages), `Ares.Player`'s global keyboard hooks (`MouseKeyboardActivityMonitor.dll`), the DockPanel Suite and HtmlRenderer in the Editor. Then all apps can target `net10.0`.
- **Step 4/5**: the player has the legacy TCP protocol behind the `INetwork` interface (see "Player ↔ Controller communication"); the web part was removed in step 2. The Android controller is the only remaining client that speaks the legacy protocol (the Android player hosts it as a server).

## Repository layout

| Path | Purpose |
|---|---|
| `Ares.Data` | Data model (project, modes, elements, effects, triggers, macros), XML persistence, `.apkg` packed import/export. Entry point: static `DataModule` (ProjectManager, ElementFactory, ElementRepository, MacroFactory) |
| `Ares.Settings` | Settings in `Ares.Editor.Settings.xml`; `BasicSettings` (`Ares.Editor.BasicSettings.xml`) says where those live. Portable mode = settings next to the exe, otherwise `%APPDATA%/Ares`. Samba helpers for Android |
| `Ares.Playing` | Playback engine on Un4seen **BASS** / ManagedBass (`BassInit`, `FilePlayer`, `MusicPlayer`, `MacroPlayer`, `StartElementPlayer`, Icecast/Shoutcast `BassStreamer`). Static `PlayingModule`; callback interfaces `IProjectPlayingCallbacks` and `IElementPlayingCallbacks`. The Editor uses it too, to preview elements |
| `Ares.ModelChecks` (assembly `Ares.ModelInfo`) | Project validation (missing files, references), import/export, playlists, file search, `AudioFileTags` (tags/duration via BASS) |
| `Ares.Tags` | Music-tag database (SQLite file in the music root, Microsoft.Data.Sqlite; schema in `Tags.uxf`, UMLet). |
| `Ares.TagsImport` | Editor: tag import from MusicBrainz and rpgmusictags.org (Chromaprint/AcoustID fingerprinting) |
| `Ares.AudioSource`, `Ares.AudioSource.Freesound` | Plugin interface plus a Freesound.org search plugin for the Editor (loaded from `plugins/*.dll` by `Ares.Editor/PluginManager.cs`). The API key goes in `ApiKey.cs` (gitignored; see `ApiKey.example.cs`) |
| `Ares.Ipc` | Single-instance check and shared memory between Editor and Player (Win32) |
| `Ares.Online` | Update/news check against SourceForge, plus WinForms dialogs |
| `Ares.CommonGUI` | WinForms dialogs shared by Editor and Player (settings, about, progress) |
| `Ares.Players` | Shared player logic: `PlayingControl` (wraps the engine), `Network.cs` (UDP discovery and legacy TCP protocol) |
| `Ares.Player` | WinForms player GUI (`Player.cs` implements `INetworkClient`) |
| `Ares.CmdLinePlayer` | Console/daemon player (NDesk.Options: `--TcpPort`, `--WebTcpPort`, `--UdpPort`, `--Daemon`, `--NonInteractive`, …). Also implements `INetworkClient`, largely duplicating `Ares.Player` |
| `Ares.Player_Android` | Xamarin.Android player (package `de.joerg_ruedenauer.ares_player`, `PlayerService`). Not buildable until step 6 |
| `Ares.Editor`, `Ares.Editor.Controls`, `Ares.Editor.Actions` | WinForms Editor (~37k lines). `Actions` implements the command pattern for undo/redo (`Action`, `Actions`); `Controls` holds the element editor controls; `Editor` has `MainForm`, the docking windows, `ElementEditors/` and `Dialogs/` |
| `Ares.WinSecurity` | Small elevated exe: firewall rule and URL ACL for the web port. Run by the setup and the Player |
| `Ares.*Test` | Console-exe test harnesses with `Testcases/` folders (no unit-test framework) |
| `Ares.Controller/Ares.Controllers` | Java: shared controller library (network, model), used by the Android controller. `ant/build.xml` there regenerates its localized resources |
| `Ares.Controller/Android` | Java Android controller (old ant/Eclipse layout, `android-15`, minSdk 7, library ref `../Ares.Controllers`). `Ares.Controller/.idea` is the IntelliJ project for both; `ares_keystore` is its signing key store |
| `Libraries/native/<rid>` | Native BASS libraries per runtime plus `win-x64/chromaprint.dll` (Chromaprint 1.6.2, built with `build_chromaprint.sh`: the releases ship no library), copied into the output by `Directory.Build.targets`. On Linux, Chromaprint comes from the system (`libchromaprint.so.1`) |
| `Libraries`, `Libraries_Android` | Remaining checked-in binaries: `MouseKeyboardActivityMonitor.dll`; Android libraries for step 6 |
| `Setup/Ares_Setup.iss` | InnoSetup script (components Player, Editor) |
| `Ares.build` | NAnt build (msbuild + copy into `build/`) |
| `Build_All.cmd`, `Prepare_Setup.cmd`, `build.xml` | Windows release scripts; `build.xml` (ant) stamps version numbers into `Directory.Build.props`, `.iss` and `Version.java`. Only `build.xml` works with the .NET 10 build |
| `Ares_Portable` | Template folders for the portable zips |

### Solution and platform differences

- `Ares.slnx` contains every .NET project (folders Core, Player, Editor, GUI, Tests).
- Platform differences in shared code: runtime checks (`OperatingSystem.IsWindows()`). The preprocessor symbol `ANDROID` still marks Xamarin Android code (Samba file access, `AndroidStringResources.cs` replacing `.resx`); these files are excluded from the .NET 10 projects. `DEBUG_SAMBA` is a debug switch.

## Data model essentials

- `IProject` → `IMode` (with `KeyCode`) → `IModeElement` (with an `ITrigger`: `KeyTrigger`, `ElementFinishTrigger` or `NoTrigger`; flags such as `IsVisibleInPlayer`) → wraps an `IElement`.
- Element kinds (see `IElementVisitor`): file element, web radio, sequential/parallel/choice containers, sequential/random background music lists, background sounds, macros (with commands such as wait/start/stop/tag and conditions), references, music-by-tags.
- `IEffects` on file elements: volume, fades, crossfade, pitch, balance and panning, volume dB, speaker assignment, reverb, tempo, cue in/out.
- Elements have integer IDs, used across the network to identify music list entries and mode elements.
- Files: project `*.ares` (XML via `XmlHelpers`); packed project `*.apkg` (zip with project and media, importable through the Player/Controller with progress reporting).

## Player ↔ Controller communication (current state)

`Ares.Players.Networks` holds the `INetwork` implementations, chosen by the settings `UseLegacyNetwork` and `UseWebNetwork` (the latter has no effect since step 2):

1. **UDP discovery**: the player broadcasts to `255.255.255.255:UdpPort` (default **8009**) the UTF-8 string
   `machineName|tcpPort[|ipAddress]|PLAYER_VERSION(=4)|useLegacy|useWeb|webPort`.
2. **Legacy TCP** (`CustomIpNetwork` in `Network.cs`, default port **11112**): one client at a time.
   - Handshake: the client sends 4 ASCII digits (length), then its UTF-8 name.
   - Client → player: 1 command byte plus payload. Ints are 32-bit big-endian, strings are 16-bit length + UTF-8.
     0 key (2-byte key code), 1 disconnect, 2 volume (target, value), 5 ping, 6 open project (string), 7 select music element, 8 switch mode element, 9 repeat, 10 switch tag (cat, tag, on), 11 remove all tags, 12 tag category combination, 13 request project list, 14 tag fading (time, onlyOnChange), 15 music on all speakers, 16 previous/next fading (option, time).
   - Player → client: 1 message-ID byte plus payload. 0 mode changed, 1 element active/inactive, 2 music info (long/short title), 3 error, 4 volume, 5 disconnect, 6 project changed, 7 all stopped, 8 music list (multi-packet), 9 ping (carries the player version), 10 repeat, 11 possible tags (categories/tags, multi-packet), 12 active tags, 13 tag changed, 14 category combination, 15 project list, 16 project model (start/mode/element/end packets), 17 tag fading, 18 music on all speakers, 19 previous/next fading, 20 import progress.
   - Ping every 10 s; watchdog disconnects after 50 s without a ping. Keys are mapped between `Ares.Data.Keys` and protocol key codes (`PrepareKeysMaps`).
   - Client that implements this protocol: `Ares.Controller/Ares.Controllers` (Java, used by the Android controller).
3. **Web** (removed in step 2, to be replaced in step 5; this described the old version, default port **11113**): a ServiceStack `AppHostHttpListenerBase` with `CultureAwareRazorFormat` (views `*.cshtml` / `*.de.cshtml` in `Ares.Players/Views`, jQuery 2.1 + jQuery Mobile 1.4.5). REST routes include `/Control`, `/Modes`, `/Elements`, `/Tags`, `/Playlist`, `/Settings`, `/GetProjects`, `/changeVolume`, `/selectMode`, `/triggerElement`, `/mainControl`, `/switchTag`, …. Push to the browser goes through `ServerEventsFeature` (SSE) with channels such as "Tags". On Windows the `http://+:port/` listener needs a URL ACL, which is why `Ares.WinSecurity` exists.

The player hosts (`Ares.Player`, `Ares.CmdLinePlayer`, `Ares.Player_Android`) implement `INetworkClient`. Through it the network layer calls back into the host for key presses, volume changes, project switches, tag changes and so on.

## Building

- .NET 10 SDK: `dotnet build Ares.slnx` (output in `bin/Debug`, Editor plugins in `bin/Debug/plugins`). The WinForms projects build on Linux too (`EnableWindowsTargeting`) but run only on Windows. Self-contained player: `dotnet publish Ares.CmdLinePlayer -c Release -r linux-arm64 --self-contained`.
- Tests: `bin/Debug/Ares.TagsImportTest <copy of Ares.TagsImportTest/Testcases>` (likewise `Ares.GlobalDbImportTest`, `Ares.GlobalDbUploadTest`). They write result files next to the test cases, so run them on a copy.
- Legacy release tooling (still Windows-only, not yet adapted): NAnt `Ares.build`, `Build_All.cmd`, `Prepare_Setup.cmd`, InnoSetup 5. See `HowToBuild.md`. Releases go to `build/output` (gitignored).
- Signing: `CodeSigning/sign.cmd` plus a gitignored `.pfx` and `signing_password.cmd`.

## Conventions

- C# sources use **CRLF** line endings and a GPL license header. Keep both when editing existing files.
- Localization: `.resx` with a `.de.resx` sibling (`StringResources`). Android uses `Resources/values` and `values-de`. Add German translations alongside English for any new UI text.
- User-visible changes are recorded in `ChangeLog.txt` **and** `ChangeLog_de.txt`.
- Commit or push only when asked. Each roadmap step goes on its own branch off `AresNext`.
