# How to build Ares

Ares consists of several different applications (Editor, Player, Controller) for several different platforms (Windows, Linux, Android) and built with several different technologies (.NET, TypeScript, Kotlin). Therefore, you'll need different programs to build the various applications and plugins. The release files (Windows setup, Linux packages, portable archives, Android bundle) are built by `Setup/Release.proj`, locally or by a GitHub workflow (see [Releases](#releases)).

## Applications

### Editor / Player (.NET 10)

All .NET applications are built with the [.NET 10 SDK](https://dotnet.microsoft.com/download) from the solution `Ares.slnx`:

```
dotnet build Ares.slnx
dotnet build Ares.slnx -c Release
```

The output of all projects goes to `bin/Debug` or `bin/Release`; Editor plugins go to the `plugins` subfolder. The native BASS libraries are copied automatically from `Libraries/native/<runtime>` (see the README there); nothing has to be copied by hand any more.

All applications (Editor, Player and command line player, `net10.0`) run on Windows and Linux; the GUIs use [Avalonia](https://avaloniaui.net/). Only the small helper Ares.WinSecurity (`net10.0-windows`) runs only on Windows, but it compiles on Linux too. On Linux, the Player's global keys need access to the input devices (X11, or Wayland with the user in the `input` group); otherwise the Player only reacts to keys in its own window.

To build a self-contained command line player for another platform, e.g. a Raspberry Pi:

```
dotnet publish Ares.CmdLinePlayer -c Release -r linux-arm64 --self-contained
```

Supported runtimes for the native libraries are `win-x64`, `linux-x64`, `linux-arm64` and `linux-arm`.

Player and command line player need the ASP.NET Core runtime besides the .NET runtime (it is part of the .NET SDK, and of self-contained builds).

### Web controller

The web controller (`Ares.WebController`, Svelte and Vite) needs [Node.js](https://nodejs.org/) 20.19 or newer (24 or newer for the Android app, see below). `dotnet build` builds it automatically if `node` and `npm` are found (the first time it runs `npm ci`), and copies it to the folder `WebController` in the output and publish folders. Without Node.js the build only warns, and the player shows a hint instead of the controller. `-p:BuildWebController=false` skips the npm build.

To work on the web controller, start a player and run the Vite development server, which forwards `/api` to the player on `localhost:11113` (or to the address in the environment variable `ARES_PLAYER`):

```
cd Ares.WebController
npm run dev
```

`npm run check` checks the types. The API is described in [WebApi.md](WebApi.md).

The Freesound search plugin needs a Freesound API key (apply for one at https://freesound.org/apiv2/apply/). Freesound doesn't allow the key in the published sources, but in compiled programs, so the build compiles it in. It takes the first of:

- the property `FreesoundApiKey` (`dotnet build -p:FreesoundApiKey=...`),
- the environment variable `FREESOUND_API_KEY` (the GitHub workflow uses this),
- the file `freesound-api-key` (just the key) in your Ares folder: `~/.config/Ares/` on Linux, `%APPDATA%\Ares\` on Windows. Save it once; every checkout and worktree uses it.

Without a key the build warns, and the plugin reports the missing key when you search.

Optional files that are not in the repository:

- `Ares.AudioSource.Test/Resources/music.mp3` and `sound.mp3`, embedded into the test audio source plugin if present.

The tag fingerprinting in the Editor needs the [Chromaprint](https://acoustid.org/chromaprint) library: on Windows `Libraries/native/win-x64/chromaprint.dll` (copied automatically; rebuild it with `Libraries/native/build_chromaprint.sh`), on Linux the system's `libchromaprint.so.1` (package `libchromaprint1`).

### Foundry VTT module

The module for [Foundry VTT](https://foundryvtt.com/) (v13 and v14) lives in `Ares.WebController/foundry` and reuses the web controller's views and API client. Build it into `Ares.WebController/foundry/dist`, which is the module's folder:

```
cd Ares.WebController
npm run foundry:build
```

To try it, link that folder into Foundry's data folder (`ln -s "$PWD/foundry/dist" ~/.local/share/FoundryVTT/Data/modules/ares`, on Windows a junction into `%LOCALAPPDATA%\FoundryVTT\Data\modules`), enable the module in a world and reload after each build. How it works and how to set it up: [Ares.WebController/foundry/README.md](Ares.WebController/foundry/README.md).

### Controller for Android

The Android app (`Ares.WebController/android`) is the web controller packaged with [Capacitor](https://capacitorjs.com/), plus a small Kotlin plugin for finding players (mDNS and UDP broadcast), the local network permission and the volume keys. It keeps the old app's package name `ares.controller.android`, so it installs as an update of the old Java app; its version comes from `Directory.Build.props` (versionCode = major × 10000 + minor × 100 + patch).

You need Node.js 24 or newer (for the Capacitor CLI), the Android SDK (platform 37) and a full JDK (e.g. the one bundled with [Android Studio](https://developer.android.com/studio)). Set `ANDROID_HOME` to the SDK and `JAVA_HOME` to the JDK, then:

```
cd Ares.WebController
npm run android:debug      # app-debug.apk
npm run android:release    # app-release.apk (signed)
npm run android:bundle     # app-release.aab (signed), for Google Play
```

All three build the web controller, copy it into the Android project (`cap sync android`) and run Gradle; the APKs are in `android/app/build/outputs/apk`, the bundle in `android/app/build/outputs/bundle/release`. To open the project in Android Studio, run `npm run android:sync` and open the `android` folder.

Release builds are signed with the key store `android/ares_keystore.p12` (PKCS#12, alias `ares`, the old app's key). Copy `android/keystore.properties.example` to `android/keystore.properties` (not in the repository) and enter the passwords:

```
storeFile=ares_keystore.p12
storePassword=...
keyAlias=ares
keyPassword=...
```

Without that file the release builds stop with an error. `dotnet msbuild Setup/Release.proj -t:Android` builds the bundle into the release folder (see [Releases](#releases)).

### Tags service

The tags service (`Ares.TagsService`) hosts the online tags database for the Editor's "Upload tags" / "Download tags". `dotnet build` builds it into `bin/<Configuration>/TagsService`; `dotnet run --project Ares.TagsService --urls http://localhost:5000` runs it locally with a SQLite file. It runs in Azure (App Service and Azure SQL, a test and a production instance) and is deployed by the GitHub workflow `.github/workflows/tags-service.yml`. Setup, configuration and tests: [Ares.TagsService/README.md](Ares.TagsService/README.md).

## Releases

`Setup/Release.proj` builds all release files into `build/release/output`. It publishes Editor, Player and command line player self-contained (with the .NET and ASP.NET Core runtimes, so users need no .NET installation) into one folder per platform (`build/release/publish/<runtime>`), and packages those folders. The version is the `<Version>` in `Directory.Build.props` (the web controller and the Android app read it too); the GitHub workflow sets it from the release tag.

```
dotnet msbuild Setup/Release.proj -t:Linux      # .deb, .rpm, portable .tar.gz for linux-x64, linux-arm64, linux-arm
dotnet msbuild Setup/Release.proj -t:Windows    # setup and portable .zip for win-x64
dotnet msbuild Setup/Release.proj -t:Android    # signed .aab (see Controller for Android)
dotnet msbuild Setup/Release.proj -t:Foundry    # Foundry VTT module: module.json and ares-foundry-module.zip
dotnet msbuild Setup/Release.proj -t:Publish -p:Rids=linux-x64   # only the publish folder, e.g. for a quick test
dotnet msbuild Setup/Release.proj -t:Clean
```

`-p:LinuxRids=linux-x64` limits the Linux target to one platform. All targets need Node.js for the web controller.

| File | Contents |
|---|---|
| `Ares-<version>-Setup.exe` | Windows setup ([Inno Setup](https://jrsoftware.org/isinfo.php) 7, `Setup/Ares_Setup.iss`): "Editor and Player" or "Player only", for all users or only the current one, file types `.ares`/`.apkg`, optional firewall rule for the web controller (Ares.WinSecurity). It replaces an installed Ares 3.x. |
| `ares_<version>_<arch>.deb`, `ares-<version>-1.<arch>.rpm` | Linux packages ([nfpm](https://nfpm.goreleaser.com/), `Setup/linux`): everything in `/opt/ares`, commands `ares-editor`, `ares-player`, `ares-cmdlineplayer`, menu entries, file types, and a systemd user service for the command line player (`systemctl --user enable --now ares-player`; with `loginctl enable-linger` it starts at boot, e.g. on a Raspberry Pi). They need ICU and OpenSSL from the distribution. |
| `Ares-<version>-<runtime>-portable.zip` / `.tar.gz` | Ares Portable: `Ares/` with the settings next to the programs (template `Ares_Portable/Ares`), plus `Music/` and `Sounds/` |
| `Ares-Controller-<version>.aab` | Android app for Google Play |
| `module.json`, `ares-foundry-module.zip` | Foundry VTT module. Foundry installs it from the manifest URL `https://github.com/JoergRue/Ares/releases/latest/download/module.json`, whose `download` names the zip of the same release |

Tools:

- Windows setup: Inno Setup 7. On Windows it's found in the program folders; on Linux it runs through [Wine](https://www.winehq.org/) (install Inno Setup into Wine, and pass `-p:InnoSetupCompiler=<Windows path of ISCC.exe>` if it isn't in `C:\Program Files\Inno Setup 7`).
- Linux packages: nfpm in the `PATH` (or `-p:Nfpm=<path>`), and `file` (checks that the packages contain the programs of the right architecture). They are built on Linux; publishing itself works for every platform on Windows and Linux.

### GitHub workflow

`.github/workflows/release.yml` runs the same targets on GitHub's runners: Linux packages on Ubuntu, the setup on Windows (Inno Setup 7 from its GitHub release; Chocolatey only has Inno Setup 6), the Android bundle on Ubuntu.

- A tag `v<major>.<minor>.<patch>` (e.g. `v3.5.0`; minor and patch below 100, for the Android version code) builds everything with that version and creates a **draft** release with all files; check and publish it on GitHub. The workflow writes the version into `Directory.Build.props` in its checkout; keep the file's version current anyway, for local builds. A manual run uses the version in the file. The update check of Editor and Player looks for the latest published release. After publishing, change the version in the download pages (`docs/download.md`, `docs/en/download.md`: the links to the release files and the install commands) on master.
- "Run workflow" on the Actions page builds everything without a release; the files are attached to the run as artifacts.

Optional secrets: `FREESOUND_API_KEY` (a secret of the environment `build`, which the Linux and Windows jobs use); repository secrets `SIGNPATH_API_TOKEN` for signing the Windows files (see Signing); `ANDROID_KEYSTORE_PASSWORD` and `ANDROID_KEY_PASSWORD` for the Android bundle (skipped without them).

## Signing

**Signing is currently off:** the SignPath Foundation didn't approve the project, so the Windows files are unsigned (Windows SmartScreen may warn when the setup is started). The workflow keeps the steps; they only run when the repository variable `SIGNPATH_ENABLED` is `true`.

Release builds on GitHub can be signed through [SignPath](https://signpath.org), which signs open-source projects for free (the certificate belongs to the SignPath Foundation, which Windows shows as the publisher). The Windows job uploads Ares's own programs and libraries, signs them, builds the setup and the portable zip from the signed files and then signs the setup. Set up once:

1. Apply for the SignPath Foundation's open-source programme and install SignPath's GitHub app for the repository.
2. In SignPath, create the project (slug `Ares`) with this repository as trusted build system, and two artifact configurations with the slugs `programs` and `setup`, using the contents of `Setup/signpath/programs.xml` and `setup.xml`.
3. In the GitHub repository, add the secret `SIGNPATH_API_TOKEN` (a CI user's token) and the variable `SIGNPATH_ORGANIZATION_ID`; `SIGNPATH_PROJECT_SLUG` and `SIGNPATH_SIGNING_POLICY_SLUG` (default `release-signing`) only if they differ.

4. Set the repository variable `SIGNPATH_ENABLED` to `true`.

Without the variable or the token the files stay unsigned. With the `release-signing` policy, each request waits for approval in SignPath (the job waits up to 10 minutes). The setup's uninstaller isn't signed this way.

Local builds are unsigned. A sign command can be passed as `-p:SignCommand=...` (or the environment variable `SignCommand`); Inno Setup then signs the setup and its uninstaller with it (Inno Setup syntax: `$q` for quotes, `$f` for the file).
