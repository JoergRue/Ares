# Ares module for Foundry VTT

Plays Ares in [Foundry VTT](https://foundryvtt.com/) (v13 and v14):

- An **"Ares" tab** in Foundry's sidebar (Ares's helmet, only for game masters) controls the Ares player like the web controller: modes and their elements, music list, tags, volume, projects. A right click on the tab button opens it as a window. With the module setting "Keep the Ares tab visible" the controls stay below the other sidebar tabs too.
- The player's **music and sounds play in all players' browsers**, at the Playlists volume of each player's Foundry. Nobody needs an Icecast server or a second connection: the game master's browser passes the audio on.

## How it works

The Ares player (`Ares.Player` or `Ares.CmdLinePlayer`) runs on the game master's computer, as without Foundry, and plays everything itself.

1. The module in the game master's browser talks to the player's web API (`http://localhost:11113/` by default): commands, and the state as Server-Sent Events.
2. When the player offers its audio stream, the game master's browser reads it (`GET /api/audio`, Ogg Opus), decodes it with WebCodecs and sends it over WebRTC to every other user who is logged in. Foundry's own connection carries the WebRTC setup (the module's socket).
3. The other users' browsers play it in Foundry's music context, so the Playlists volume slider applies.

The delay from the player to the players' speakers is about half a second. The game master's upload needs about 140 kbit/s per player.

## Setup

1. Install the module (manifest URL `https://github.com/JoergRue/Ares/releases/latest/download/module.json`), enable it in the world and reload.
2. In the Ares player's settings:
   - page "Network": keep the web server on, and enter the address of the Foundry page under "Other web pages that may use the player", e.g. `http://localhost:30000` for a Foundry on the same computer with its default port, or the address of a hosted Foundry (exactly the origin: scheme, host and port, no path). The Ares tab shows the address to enter when it can't reach the player.
   - page "Output": turn on "Audio stream for the web API". The Ares tab can switch it too (page "Audio").
   - The command line player takes `--WebOrigins=http://localhost:30000` and `--WebAudio=true`.
3. In Foundry's module settings (game master): the address of the Ares player, if it doesn't run on the same computer as the browser or uses another port; optionally "Keep the Ares tab visible" (off by default: like Foundry's own tabs, the Ares tab only shows while it is selected) and "Show key assignments" (off by default: the keys of modes and elements work only in the Ares player, or everywhere with its global keys, not in Foundry).
4. Click once into Foundry after loading: browsers play audio only after a user action. This is the same for Foundry's own playlists.

The game master hears the Ares player directly, not through Foundry.

### Notes

- A Foundry page served over HTTPS may call the player at `http://localhost`. Chrome may ask the game master once whether the page may access devices in the local network. A player on another computer in the local network can't be reached from an HTTPS page (mixed content); run the browser on the player's computer then.
- WebRTC finds a way between the browsers with STUN servers (module setting; by default the same ones as Foundry's audio/video: Google's and Twilio's). Without STUN servers, only users in the same network get the audio. Some networks need a TURN relay: the module uses the one entered in Foundry's audio/video settings ("Custom relay server").
- Only one game master should pass the audio on (module setting "Pass on the player's audio").
- Without WebCodecs (very old browsers) the game master's browser plays the stream with an audio element, which adds one or two seconds of delay.
- Elements that were already playing before the audio stream started go on playing on the game master's computer only.

## Building

See [HowToBuild.md](../../HowToBuild.md#foundry-vtt-module).
