# Controller

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Controller.md)

## General

With the Controller you choose from another device which music and which sounds (more precisely: which [mode elements](Modell.md)) the [Player](Player.md) plays. The Controller comes in two forms:

- **In the browser:** the Player serves the Controller itself. Just open the web address that the Player shows under "Network" (for example `http://192.168.1.20:11113/`) in the browser of a smartphone, tablet or computer. The easiest way is to scan the QR code that the button next to the address shows. The command line player shows address and QR code at start-up.
- **As an Android app:** the app ["Ares Controller"](https://play.google.com/store/apps/details?id=ares.controller.android) searches the network for players by itself and connects to the first one it finds.

The device with the Controller needs neither the project nor the music and sound files. They are on the computer with the Player; the Controller gets everything it needs from the Player. Several controllers can be connected at the same time.

Device and Player must be in the same network. If the Controller doesn't find the Player, there can be several reasons:

- The Player isn't running, or the web controller is turned off in its settings.
- One of the devices isn't in the network, or the Wi-Fi keeps the devices apart (e.g. a guest network).
- A firewall on the Player's computer blocks the connection. On Windows the setup adds the rule if you want.
- Player and app use different UDP ports for the search.

The Controller asks for no password and doesn't encrypt. Anyone in the same network can control the Player; so use it only in networks you trust.

## Pages

At the bottom there are tabs for the pages. You can also swipe left and right to get from one page to the next; each mode has a page of its own.

- **Player:** the volumes (overall, music, sounds), the music title playing, the current mode and the running elements, and buttons for "Stop all", the previous and next title and "Repeat title".
- **Modes:** at the top the modes of the project, below them the elements of the mode shown, as buttons with which you start and stop them. Swiping only shows another mode; if you tap a mode at the top, the Player switches to that mode too.
- **Music:** the titles of the running music list; tap a title to play it.
- **Tags:** choosing the music by [tags](Tags.md#player-and-controller): categories and tags, how tags of different categories are combined, the fade time and "Remove all tags".
- **Project:** the loaded project and the projects in the same folder, between which you can switch; also settings for playback (play music on all speakers, fading on the previous or next title).

The menu (⋮) at the top right leads to the settings and information about the Controller.

## The Android App

In the settings of the app you choose

- the **player connection:** "auto" (the app searches the network for players) or a fixed address like `192.168.1.20:11113`. The players found are shown in a list;
- the **UDP port** for the search (normally 8009, as in the Player);
- what the phone's **volume keys** change: the phone's volume or one of the Player's volumes.

At the first start, Android asks whether the app may access devices in the local network ("nearby devices"). Without this permission it can't reach any player. The app only searches while it is in front. The versions of the app and the Player must match.
