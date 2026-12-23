# How to build Ares

Ares consists of several different applications (Editor, Player, Controller) for several different platforms (Windows, Linux, Android) and built with several different technologies (.NET, TypeScript, Kotlin). Therefore, you'll need different programs to build the various applications and plugins. There are also some scripts (described below) to build most of the applications / plugins automatically in preparation for a release.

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

Optional files that are not in the repository:

- `Ares.AudioSource.Freesound/ApiKey.cs` with your Freesound API key (copy `ApiKey.example.cs`); without it, the template is compiled.
- `Ares.AudioSource.Test/Resources/music.mp3` and `sound.mp3`, embedded into the test audio source plugin if present.

The tag fingerprinting in the Editor needs the [Chromaprint](https://acoustid.org/chromaprint) library: on Windows `Libraries/native/win-x64/chromaprint.dll` (copied automatically; rebuild it with `Libraries/native/build_chromaprint.sh`), on Linux the system's `libchromaprint.so.1` (package `libchromaprint1`).

### Setup for Windows

The Setup program for Windows is built with [InnoSetup](http://www.jrsoftware.org/isinfo.php). If you don't have a certificate to sign the setup, you'll have to adapt the Setup script (Setup/Ares_Setup.iss) and remove the SignTool setting. If you do have a certificate, include it in the CodeSigning directory as described at the end of this document.

The Setup can only be built / tested by using the build scripts (see below).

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

Without that file the release builds stop with an error. The app is not built by the build scripts.

## Build Scripts

**Note:** the build scripts below still use the old Visual Studio / NAnt build and do not work with the .NET 10 projects. They will be replaced together with the setup in a later step of the modernization.

### Build\_All.cmd

The Build\_All.cmd builds most of the applications in preparations for a release. For it to work, you need to have several build tools installed (see also above). Adapt the paths to those tools in the top part of the build script. Additionally, you'll need some more build tools:

- [Apache Ant](https://ant.apache.org/) and a JDK, used by build.xml to stamp the version numbers into the sources (Directory.Build.props and the setup script; the web controller and the Android app read Directory.Build.props).
- [Nant](http://sourceforge.net/projects/nant/). Note: Under Windows 10, you need to install the Windows SDK for Windows __8__ (in particular, the .NET Framework 4.5 SDK, strange as that sounds) for Nant to work correctly.
- [Git for Windows](https://desktop.github.com/)

The script needs as parameter the version of the release (three version numbers) and will adapt file versions if necessary. If everything works, it will generate a Windows setup program, several zip files for Ares Portable (one per OS / architecture) and a zip of the sources in the directory build/output.

### Prepare\_Setup.cmd

The Prepare\_Setup.cmd is similar to the Build\_All.cmd except that it doesn't create the zip files and the setup. I.e., it already builds everything in preparation for the setup. Then the setup script can be edited and manually tested.

## Signing

The Ares.WinSecurity.exe and the setup can be signed with a digital certificate so that Windows presents the known origin in the dialog asking for elevated rights. If you don't have a certificate, the Ares.WinSecurity project should build without problems, but the setup script must be adapted (see above). If you do have a certificate, copy it into the CodeSigning directory with the name ares\_code\_signing\_certificate.pfx. Also, create a script CodeSigning\\signing\_password.cmd which just temporarily puts the password for the certificate into an environment variable called SIGNPASS:
```
@echo off
set SIGNPASS=MyPassword
```
