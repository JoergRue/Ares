# Player

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Player.md)

## General

The Player plays the music and the sounds when a key is pressed or a button is used. You open a project through "Project" → "Open ..."; a packed project (`.apkg`) through "Project" → "Import ...".

At the top left the Player has three sliders for the volumes. The Player remembers the settings for the next start. With the sliders for music and sounds you can't get louder than with the overall volume; so it makes sense to set the overall volume rather high and music and sounds somewhat lower.

Below them, under "State", the Player shows

- which project is loaded,
- which mode is selected,
- which elements of the mode are running,
- which music title is playing,
- which sounds are playing.

Under "Network" the Player shows whether controllers are connected and the web address at which the [Controller](Controller.md) reaches it. The button next to it shows the address as a QR code that you can scan with your phone.

On the right, the Player shows the modes of the project in a list. When you select a mode, its elements appear next to it as buttons with which you start and stop them. When a music list is running, the Player shows its titles; selecting one plays it. There is also an area for choosing the music by [tags](Tags.md#player-and-controller).

## Control

You select modes and start elements with the keys defined in the project, or with the buttons.

You stop elements that run endlessly (like background music) by pressing the key or the button again. There are also some fixed keys:

| Key | Effect |
|---|---|
| Esc | stops everything |
| Up / Down arrow | overall volume up / down |
| Page Up / Page Down | sounds volume up / down |
| Insert / Delete | music volume up / down |
| Right / Left arrow | next / previous title of the current music list |

Through "Extras" → "Global Key Capture" the Player also reacts to keys when another program is in front. Where that isn't possible (for example on Wayland without access to the input devices), the Player says so and only reacts to the keys in its own window. "Extras" → "Show Keys" writes the keys of the modes and elements on the buttons.

## Settings

You open the settings through "Extras" → "Settings ...":

- **General:** the folders for music and sounds, where the settings are stored, the update check at start-up and the appearance (light, dark or like the system).
- **Network:** whether the web controller is enabled, the port (normally 11113), the IP address shown if the computer has several, and the UDP port through which controllers find the Player (normally 8009). You only need to change the ports if another program already uses them; you also need them if you have to open a firewall. On Windows the Player sets up the Windows Firewall rule when you change the port.
- **Streaming:** see [below](#streaming); also the audio output device.
- **Music:** whether music plays on all speakers and how it fades on a change to the next or previous title.

## Messages

The messages window opens either through the menu or by itself when a warning or an error occurs. The Player shows such messages when something doesn't fit or went wrong. With the filter you choose which kinds of messages are shown.

## Streaming

On the "Streaming" page of the settings you can have the music and sounds sent to an Icecast streaming server. [Icecast](https://icecast.org/) must of course be installed and running. Address, port, user name and password must match the settings in `icecast.xml`. Ogg, MP3 and Opus are available as formats.

When streaming, it can take a few seconds until changes reach the listeners. That isn't Ares's doing: Icecast and the listeners' players buffer the stream for a while, and the network can add a delay.

## Command Line Player

Besides the Player with its window there is the command line player (`Ares.CmdLinePlayer`, on Linux also `ares-cmdlineplayer`). It runs without a window, for example on a Raspberry Pi without a screen, and is controlled through the [Controller](Controller.md). It uses the same settings as the Player with the window; at start-up it shows the web address, in a terminal also as a QR code.

You pass it the project as an argument; without an argument it opens the project used last. Options:

| Option | Meaning |
|---|---|
| `--WebTcpPort=<port>` | port for the web controller; `-1` turns it off |
| `--UdpPort=<port>` | port to which the Player sends its announcement |
| `--OutputDevice=<no>` | output device (-1: default, 0: last used, 1: first device, …) |
| `--MessageLevel=<0–3>` | which messages it shows, from 0 (debug) to 3 (error) |
| `--Language=<de\|en>` | language of the messages |
| `--NonInteractive` | doesn't wait for a key in the console, and closes when the last controller disconnects |
| `--Daemon` | runs until it is stopped (for services) |
| `--help` | shows the options |

Without `--NonInteractive` or `--Daemon`, a key pressed in the console closes the Player. How to set it up as a service on Linux is described on the [download page](../download.md#linux).
