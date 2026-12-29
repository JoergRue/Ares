# Download

[Overview](index.md) · [Features](features.md) · [Screenshots](screenshots.md) · [Download](download.md) · [Help](hilfe/Start.md) · [Support](support.md) · [Links](links.md) · [Deutsch](../download.md)

Here you can get the [programs](#programs) and some [sound scenarios](#scenarios).

## Programs

The current version is **4.1.0**; its files are here and on **[GitHub under "Releases"](https://github.com/JoergRue/Ares/releases/latest)**. The [change log](https://github.com/JoergRue/Ares/blob/master/ChangeLog.txt) lists what each version changed.

Ares is free software under the [GNU General Public License](https://www.gnu.org/licenses/gpl-2.0.html). The programs bring everything they need; .NET doesn't have to be installed.

| File | For |
|---|---|
| [`Ares-4.1.0-Setup.exe`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/Ares-4.1.0-Setup.exe) | Windows 10 and 11 (64-bit): installs Editor and Player |
| [`Ares-4.1.0-win-x64-portable.zip`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/Ares-4.1.0-win-x64-portable.zip) | Windows: [portable version](#portable) |
| [`ares_4.1.0_amd64.deb`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares_4.1.0_amd64.deb), [`ares-4.1.0-1.x86_64.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares-4.1.0-1.x86_64.rpm) | Linux on PCs (x86-64): package for Debian/Ubuntu or Fedora/openSUSE |
| [`ares_4.1.0_arm64.deb`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares_4.1.0_arm64.deb), [`ares-4.1.0-1.aarch64.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares-4.1.0-1.aarch64.rpm) | Linux on 64-bit ARM, e.g. Raspberry Pi 4 and 5 with a 64-bit system |
| [`ares_4.1.0_armhf.deb`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares_4.1.0_armhf.deb), [`ares-4.1.0-1.armv7hl.rpm`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/ares-4.1.0-1.armv7hl.rpm) | Linux on 32-bit ARM, e.g. older Raspberry Pis |
| [`Ares-4.1.0-linux-x64-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/Ares-4.1.0-linux-x64-portable.tar.gz) | Linux on PCs (x86-64): [portable version](#portable) |
| [`Ares-4.1.0-linux-arm64-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/Ares-4.1.0-linux-arm64-portable.tar.gz) | Linux on 64-bit ARM: [portable version](#portable) |
| [`Ares-4.1.0-linux-arm-portable.tar.gz`](https://github.com/JoergRue/Ares/releases/download/v4.1.0/Ares-4.1.0-linux-arm-portable.tar.gz) | Linux on 32-bit ARM: [portable version](#portable) |

You don't need to download the **Controller**: the Player serves it to any browser in the local network. For Android there is also the app **["Ares Controller" on Google Play](https://play.google.com/store/apps/details?id=ares.controller.android)**.

For **Foundry VTT** there is a [module](#foundry), which Foundry installs directly from its manifest URL.

Older versions (up to 3.4.0, with the Java controller and the Android player) are still on [SourceForge](https://sourceforge.net/projects/aresrpg/files/). The sources are on [GitHub](https://github.com/JoergRue/Ares).

### Windows

The setup asks whether to install Editor and Player or only the Player, and whether for all users or only for the current one. An older Ares version is replaced.

So that you can control the Player from other devices, the Windows Firewall has to allow the access. The setup offers to add the rule; if you change the port later in the Player's settings, the Player adds the rule again (Windows asks for administrator rights).

The setup program isn't digitally signed: a cost-free code signing certificate isn't available for small projects like Ares. So Windows (SmartScreen) may warn when you start it that the app comes from an unknown publisher. To install Ares anyway, click "More info" and then "Run anyway". To be safe, download the setup only from the [GitHub releases](https://github.com/JoergRue/Ares/releases) that this page links to.

### Linux

The packages install Ares into `/opt/ares`, with entries in the application menu and the commands `ares-editor`, `ares-player` and `ares-cmdlineplayer`. Install them for example with

```
sudo apt install ./ares_4.1.0_amd64.deb
sudo dnf install ./ares-4.1.0-1.x86_64.rpm
```

The package manager installs the libraries needed. To identify music files in the Editor (MusicBrainz), Ares needs the Chromaprint library (`libchromaprint1` or `chromaprint`), which the package recommends.

On a Raspberry Pi without a screen, the command line player can run as a service. It then opens the project used last; you control it through the browser or the app:

```
systemctl --user enable --now ares-player
loginctl enable-linger $USER    # start at boot, without logging in
```

### Foundry VTT {#foundry}

The module (Ares 4.1.0 or later, Foundry VTT 13 and 14) controls the Player from a tab in Foundry's sidebar and plays the Player's music and sounds in all players' browsers. Install it in Foundry under "Add-on Modules" → "Install Module" with the manifest URL

```
https://github.com/JoergRue/Ares/releases/latest/download/module.json
```

Then enable the module in the world, and in the Player enter the address of the Foundry page (e.g. `http://localhost:30000`) and turn on the audio stream; the details are in the [module's README](https://github.com/JoergRue/Ares/blob/master/Ares.WebController/foundry/README.md).

### Portable version {#portable}

The portable version needs no installation. It stores its settings in the program folder and expects the music and sounds next to it. The archive contains the folders `Ares` (the programs), `Music` and `Sounds`. With it you can, for example, take a project to another computer on a USB stick:

1. Download the portable version and unpack it onto the USB stick.
2. Export the project in the Editor through "Project" → "Export ..." and copy it onto the stick as well.
3. Start the Player from the stick (`Ares/Ares.Player.exe` or `Ares/Ares.Player`).
4. Import the packed project in the Player through "Project" → "Import ..." and save the unpacked project on the stick.

It's best to try this at home. Then the project is already unpacked (that can take a while with a lot of music) and you see that everything works.

On Linux, the portable version needs the ICU and OpenSSL libraries, which almost every distribution already includes.

## Scenarios

Here are some sound scenarios that Ares users have provided to the community. Many thanks! To use them:

1. Unpack the file into a folder.
2. In the Project Explorer of the Editor, choose "Import ..." from the context menu of a mode (not "Import ..." in the "Project" menu, that's for whole projects).
3. Choose the unpacked file with the ending `apkg` and confirm.
4. Rename the new element (F2) or assign a key to it (F3) if you like.

If you'd also like to provide scenarios, just send me an e-mail; please mind the licences of the files.

| Name | Description | Licence | Author |
|---|---|---|---|
| [Basar.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Basar.zip/download) | On the bazaar | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [AufDemSchiff.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/AufDemSchiff.zip/download) | On a ship | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Kampf.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Kampf.zip/download) | Sword fight | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Sumpf.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Sumpf.zip/download) | In a swamp | [CC BY-NC](https://creativecommons.org/licenses/by-nc/3.0/) | Garin |
| [Taverne.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Taverne.zip/download) | In a tavern | [Creative Commons](https://creativecommons.org/licenses/) | Kerstin |
| [Stadt.zip](https://sourceforge.net/projects/aresrpg/files/Contrib/Sounds/Stadt.zip/download) | In a small town | [Creative Commons](https://creativecommons.org/licenses/) | Cem al Ehi |

---
[Imprint and privacy](imprint.md)
