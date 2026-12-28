# Web radio test: broken streams

Tools for testing how the players recover when a web radio stream breaks. Real stations break only once in a while, so `stream_server.py` serves an endless MP3 stream that can be broken on purpose. The recovery itself is in `Ares.Playing/WebRadioSource.cs`.

| File | Purpose |
|---|---|
| `stream_server.py` | Endless MP3 stream like an Icecast server (Python 3, standard library only), plus a control port for breaking it |
| `WebRadioTest.ares` | Project with one mode and two web radio elements: id 2 (key 1) plays the endless `http://localhost:8765/stream`, id 4 (key 2) the 20-second `/finite?s=20` |
| `run_breaks.sh` | Breaks the stream in every supported way, one after another, and checks after each break that the player plays again (about 5 minutes) |

## Stream server

```bash
python3 Ares.WebRadioTest/stream_server.py [--port 8765] [--control-port 8766] [--file music.mp3]
```

Without `--file` the stream is silence (128 kbit/s MP3 frames); with `--file` the server loops the frames of an MP3 file (MPEG-1 Layer III), so you can hear the breaks. The server paces the data in real time after an initial 2-second burst, like Icecast. `http://localhost:8765/finite?s=20` serves 20 seconds with a `Content-Length` (a file, not a station): the element must end normally after it.

Commands, given on the control port (only on localhost), for example `curl localhost:8766/drop`:

| Command | Effect |
|---|---|
| `drop` | Closes all stream connections; `drop?rst=1` with a TCP reset |
| `stall`, `stall?s=N` | Stops sending but keeps the connections open (until `resume`, or for N seconds) |
| `resume` | Ends a stall |
| `refuse?s=N` | Drops the connections and refuses new ones (closed port) for N seconds |
| `error?s=N` | Drops the connections and answers new ones with HTTP 503 for N seconds |
| `accept-drop?n=N` | Drops the connections, then closes each of the next N connections after a second |
| `status` | Open connections and the current state |

The server logs every connection (with the request headers that matter) and why it ended.

## Running the test

Use a copy of the program folder with portable settings, so that the test doesn't change your own settings:

```bash
mkdir -p /tmp/aresradio && cd /tmp/aresradio
cp -r ~/projekte/Ares/bin/Debug player
cp ~/projekte/Ares/Ares_Portable/Ares/*.xml player/
mkdir -p Music Sounds
python3 ~/projekte/Ares/Ares.WebRadioTest/stream_server.py > server.log 2>&1 &
player/Ares.CmdLinePlayer --Daemon --MessageLevel=0 --WebTcpPort=11199 --UdpPort=18009 \
    ~/projekte/Ares/Ares.WebRadioTest/WebRadioTest.ares > player.log 2>&1 &
PLAYER=http://localhost:11199 ~/projekte/Ares/Ares.WebRadioTest/run_breaks.sh
```

`run_breaks.sh` starts the element (through the player's web API) if it isn't playing and prints `ok` or `FAILED` for each step; its exit code is the number of failures. The player's log shows the recovery messages ("Connection to web radio … lost. Reconnecting in 1 s.", "Reconnected …"), the server's log the connections. Stop the player and the server with `kill` afterwards.

To try a single failure by hand, start the element with `curl -X POST localhost:11199/api/elements/2/switch` (again to stop it) and send commands to the control port. Two checks that `run_breaks.sh` leaves out:

- **Normal end**: element 4 plays `/finite?s=20` and must end after 20 seconds without reconnecting.
- **Giving up**: `curl "localhost:8766/refuse?s=330"` while element 2 plays; after 5 minutes the player reports an error and the element ends.

## What the player does

- **Connection closed or reset**: the stream ends once the buffered audio has been played (a second or two later); the player reconnects after 1 s.
- **Stall** (no data, connection open): after 10 s without new data the player closes the connection and reconnects.
- **Refused or HTTP 503**: new attempts after 1, 2, 4, 8, 15 and then every 30 s. A connection that breaks again within 20 s counts as a failed attempt too, so the delays keep growing; one that works for 20 s starts again at 1 s.
- **Giving up**: after 5 minutes without a working connection the player reports an error and the element ends.
- **Stopping**: stopping the element (or the music) ends the reconnecting at once, also while the player waits for the next attempt.
- During a break the element stays active and plays silence; effects, volume and fades continue on the same channel.
