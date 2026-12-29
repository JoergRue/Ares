# Ares Player Web API

The Player (`Ares.Player` and `Ares.CmdLinePlayer`) offers an HTTP interface for controllers: REST requests for commands and queries, and a Server-Sent Events stream for everything that changes. The web controller (`Ares.WebController`) is served by the same server, at the root URL.

- Default port: **11113** (setting `WebTcpPort`, command line `--WebTcpPort`). The server listens on all interfaces.
- No authentication: anybody on the local network can control the player.
- JSON with camelCase names. Enumerations are strings.
- The OpenAPI description is at `/openapi/v1.json`.
- Discovery: the player announces itself over mDNS/DNS-SD as service type `_ares-web._tcp` (instance name = machine name, TXT records `version` and `path=/`). It also broadcasts once a second over UDP (port 8009, setting `UdpPort`) the UTF-8 string `machineName|0|ipAddress|5|false|useWeb|webPort`; the `0` and `false` are the fields of the removed legacy protocol (older players send `machineName|tcpPort[|ipAddress]|4|useLegacy|useWeb|webPort`).
- CORS: requests from the Android app's origins (`http://localhost`, `https://localhost`, `capacitor://localhost`) are allowed, and from the origins in the setting `WebAllowedOrigins` (Player: settings page "Network"; command line `--WebOrigins`; origins such as `http://localhost:30000` separated by spaces or commas, `*` = any), e.g. the Foundry VTT module's page. The web controller in the browser uses the player's own origin.

## State

`GET /api/state` returns the full state. The event stream sends the same object first, and afterwards one event per part that changed.

```json
{
  "player":  { "name": "gm-laptop", "version": "4.0.0" },
  "project": { "title": "Drachenhort", "fileName": "Drachenhort.ares" },
  "modes": [
    { "title": "Kampf", "key": 114, "keyName": "F3",
      "elements": [ { "id": 12, "title": "Kampfmusik", "key": 49, "keyName": "1" } ] }
  ],
  "activeMode": "Kampf",
  "activeElements": [ 12 ],
  "music": { "id": 87, "title": "Battle Theme", "longTitle": "Artist - Album - Battle Theme" },
  "musicList": { "id": 30, "titles": [ { "id": 87, "title": "Battle Theme" } ] },
  "volume": { "overall": 100, "music": 80, "sounds": 90 },
  "repeat": false,
  "tagCategories": [ { "id": 1, "name": "Ort", "tags": [ { "id": 4, "name": "Dschungel" } ] } ],
  "tags": { "active": [ 4 ], "combination": "any", "fadeTime": 2000, "fadeOnlyOnChange": true },
  "musicOnAllSpeakers": false,
  "previousNextFading": { "mode": "none", "time": 500 },
  "importProgress": null,
  "audioStream": false
}
```

- `project` is `null` when no project is loaded; `modes` then is empty.
- Only mode elements that are visible in the player are listed. `key` is the stored key code (Windows virtual-key code) or `null`; `keyName` its display name.
- `music` and `musicList` are `null` when nothing plays.
- `tags.combination`: `any` (music has one of the tags), `oneOfEachCategory`, `all`.
- `previousNextFading.mode`: `none`, `fade`, `crossFade`.
- `importProgress` is `{ "percent": 40, "info": "…" }` while a packed project (`.apkg`) is imported.
- `audioStream`: whether `GET /api/audio` streams the player's output (setting `WebAudioStream`).

## Events

`GET /api/events` is a Server-Sent Events stream (`text/event-stream`). Every event's data is JSON.

| Event | Data |
|---|---|
| `state` | the full state, as above. Sent first, and again when the project changes |
| `activeMode`, `activeElements`, `music`, `musicList`, `volume`, `repeat`, `tagCategories`, `tags`, `musicOnAllSpeakers`, `previousNextFading`, `importProgress`, `audioStream` | the new value of that part of the state |
| `message` | `{ "type": "error", "text": "…" }`: an error the player reports |
| `ping` | `{}`, every 20 seconds, so that dead connections are noticed |

## Commands

All commands answer `204 No Content`, `400` for invalid input and `404` for unknown ids.

| Request | Body | Effect |
|---|---|---|
| `POST /api/keys/{key}` | | Presses a key (key code, as in the state) |
| `POST /api/stop` | | Stops everything (like the Escape key) |
| `POST /api/previous`, `POST /api/next` | | Previous / next music title |
| `PUT /api/repeat` | `{ "value": true }` | Repeats the current music title |
| `PUT /api/volume/{target}` | `{ "value": 80 }` | `target`: `overall`, `music` or `sounds`; value 0–100 |
| `PUT /api/activeMode` | `{ "value": "Kampf" }` | Switches to the mode with this title |
| `POST /api/elements/{id}/switch` | | Starts the mode element, or stops it if it is running |
| `POST /api/music/{id}/play` | | Plays this title of the current music list |
| `PUT /api/tags/{id}` | `{ "value": true }` | Activates or deactivates a music tag |
| `DELETE /api/tags` | | Deactivates all music tags |
| `PUT /api/tags/combination` | `{ "value": "all" }` | How the tags of several categories combine |
| `PUT /api/tags/fading` | `{ "time": 2000, "onlyOnChange": true }` | Fading when the tags change the music |
| `PUT /api/musicOnAllSpeakers` | `{ "value": true }` | Plays music on all speakers |
| `PUT /api/previousNextFading` | `{ "mode": "crossFade", "time": 500 }` | Fading for previous / next |
| `GET /api/projects` | | `{ "files": [ "Drachenhort.ares", "Oneshot.apkg" ] }`: projects in the folder of the current project |
| `PUT /api/project` | `{ "value": "Drachenhort.ares" }` | Opens (or, for `.apkg`, imports) a project from that list |
| `PUT /api/audioStream` | `{ "value": true }` | Turns the audio stream (`GET /api/audio`) on or off; stored in the settings |

## Audio stream

`GET /api/audio` streams everything the player plays as an endless Ogg Opus stream (`audio/ogg; codecs=opus`, 48 kHz stereo, 128 kbit/s, one Ogg page per 100 ms), while `audioStream` is on; otherwise it answers `409`. The Foundry VTT module passes it on to the players' browsers.

- A new client first gets the stream's header pages (OpusHead, OpusTags), then the pages from the current position on: the granule positions don't start at 0.
- The output goes through one mixer then (as for streaming to Icecast); the player still plays it itself. Elements that already played before the mixer started aren't in the stream.
- The stream ends (the response completes) when the setting is turned off, when everything is stopped while only the Icecast streaming uses the mixer, or when a client falls more than about 20 seconds behind. Clients connect again.
- The player keeps the encoder running only while clients are connected.
