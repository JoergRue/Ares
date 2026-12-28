#!/usr/bin/env python3
# Copyright (c) 2026 [Joerg Ruedenauer]
#
# This file is part of Ares.
#
# Ares is free software; you can redistribute it and/or modify
# it under the terms of the GNU General Public License as published by
# the Free Software Foundation; either version 2 of the License, or
# (at your option) any later version.
#
# Ares is distributed in the hope that it will be useful,
# but WITHOUT ANY WARRANTY; without even the implied warranty of
# MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
# GNU General Public License for more details.
#
# You should have received a copy of the GNU General Public License
# along with Ares; if not, write to the Free Software
# Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
"""Endless MP3 "web radio" stream that can be broken on purpose.

Serves an Icecast-like endless MP3 stream (no Content-Length) on the stream
port and takes commands on the control port, so the players' recovery from
broken web radio streams can be tested deterministically.

Stream:   http://localhost:8765/stream   (any path works)
          http://localhost:8765/finite?s=N   N seconds with a Content-Length (a file, not a station)
Control:  curl http://localhost:8766/<command>
  drop[?rst=1]    close all open stream connections now (rst=1: with a TCP reset)
  stall[?s=N]     stop sending without closing (for N seconds, default: until 'resume')
  resume          end a stall
  refuse?s=N      drop the connections and refuse new ones (TCP) for N seconds
  error?s=N       drop the connections and answer new ones with HTTP 503 for N seconds
  accept-drop?n=N accept the next N connections, but close each one after about a second
  status          print the state and the connections
Without --file the stream carries silent MP3 frames (128 kbit/s, 44.1 kHz).
With --file it loops the MP3 frames of that file.
"""

import argparse
import select
import socket
import struct
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs

MP3_BITRATES = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0]
MP3_RATES = [44100, 48000, 32000, 0]


def log(msg):
    print(time.strftime("%H:%M:%S") + f".{int(time.time() * 1000) % 1000:03d} " + msg, flush=True)


def silent_frames():
    """Two MPEG-1 Layer III frames (128 kbit/s, 44.1 kHz, mono) with zero side info: silence."""
    frames = []
    for padding in (0, 1):
        header = bytes([0xFF, 0xFB, 0x90 | (padding << 1), 0xC4])
        length = 144 * 128000 // 44100 + padding
        frames.append(header + bytes(length - 4))
    # 417.96 bytes per frame on average: one padded frame in about 25
    seq = []
    acc = 0.0
    for _ in range(1000):
        acc += 144 * 128000 / 44100 - 417
        if acc >= 1.0:
            acc -= 1.0
            seq.append(frames[1])
        else:
            seq.append(frames[0])
    return seq, 1152 / 44100


def file_frames(path):
    data = open(path, "rb").read()
    pos = 0
    if data[:3] == b"ID3":
        size = (data[6] << 21) | (data[7] << 14) | (data[8] << 7) | data[9]
        pos = 10 + size
    frames = []
    duration = None
    while pos + 4 <= len(data):
        if data[pos] != 0xFF or (data[pos + 1] & 0xE0) != 0xE0:
            pos += 1
            continue
        version = (data[pos + 1] >> 3) & 3   # 3 = MPEG-1
        layer = (data[pos + 1] >> 1) & 3     # 1 = Layer III
        br = MP3_BITRATES[data[pos + 2] >> 4]
        rate = MP3_RATES[(data[pos + 2] >> 2) & 3]
        padding = (data[pos + 2] >> 1) & 1
        if version != 3 or layer != 1 or br == 0 or rate == 0:
            pos += 1
            continue
        length = 144 * br * 1000 // rate + padding
        frames.append(data[pos:pos + length])
        duration = 1152 / rate
        pos += length
    if not frames:
        raise SystemExit(f"no MPEG-1 Layer III frames found in {path}")
    return frames, duration


class State:
    def __init__(self):
        self.lock = threading.Lock()
        self.cond = threading.Condition(self.lock)
        self.stall_until = 0.0       # >now: stalled; inf: until resume
        self.refuse_until = 0.0
        self.error_until = 0.0
        self.accept_drop = 0
        self.generation = 0          # bumped by 'drop': connections of older generations end
        self.reset = False           # end dropped connections with a TCP reset
        self.connections = {}        # id -> description
        self.next_id = 1


STATE = State()
FRAMES = []
FRAME_DURATION = 0.0


class StreamHandler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.0"

    def log_message(self, fmt, *args):
        pass

    def do_GET(self):
        now = time.time()
        with STATE.lock:
            conn_id = STATE.next_id
            STATE.next_id += 1
            generation = STATE.generation
            error = STATE.error_until > now
            drop_soon = False
            if STATE.accept_drop > 0:
                STATE.accept_drop -= 1
                drop_soon = True
        extra = " ".join(f"{k}={v}" for k, v in self.headers.items() if k.lower() in ("range", "icy-metadata", "user-agent"))
        log(f"stream #{conn_id}: GET {self.path} from {self.client_address[0]}:{self.client_address[1]} {extra}")
        if error:
            log(f"stream #{conn_id}: answering 503")
            self.send_response(503, "Service Unavailable")
            self.send_header("Content-Type", "text/plain")
            self.end_headers()
            self.wfile.write(b"stream temporarily unavailable\n")
            return
        url = urlparse(self.path)
        limit = None
        if url.path.startswith("/finite"):
            q = parse_qs(url.query)
            limit = max(1, int(float(q["s"][0]) / FRAME_DURATION)) if "s" in q else int(10 / FRAME_DURATION)
        self.send_response(200, "OK")
        self.send_header("Content-Type", "audio/mpeg")
        if limit is None:
            self.send_header("icy-name", "Ares test stream")
            self.send_header("Cache-Control", "no-cache")
        else:
            self.send_header("Content-Length", str(sum(len(FRAMES[i % len(FRAMES)]) for i in range(limit))))
        self.end_headers()
        with STATE.lock:
            STATE.connections[conn_id] = f"{self.client_address[0]}:{self.client_address[1]}"
        sent = 0
        index = 0
        start = time.time()
        burst = int(2.0 / FRAME_DURATION)    # like Icecast: a burst of 2 s first
        reason = "?"
        try:
            while True:
                with STATE.lock:
                    if STATE.generation != generation:
                        reason = "dropped by command"
                        break
                    stalled = STATE.stall_until > time.time()
                if drop_soon and time.time() - start > 1.0:
                    reason = "dropped (accept-drop)"
                    break
                if stalled:
                    # keep the connection open, send nothing; restart the clock afterwards
                    readable, _, _ = select.select([self.connection], [], [], 0)
                    if readable and not self.connection.recv(1024):
                        reason = "client closed while stalled"
                        break
                    with STATE.lock:
                        STATE.cond.wait(0.2)
                    start = time.time() - (index - burst) * FRAME_DURATION if index > burst else time.time()
                    continue
                if limit is not None and index >= limit:
                    reason = "complete"
                    break
                due = start + (index - burst) * FRAME_DURATION
                delay = due - time.time()
                if delay > 0:
                    time.sleep(min(delay, 0.2))
                    continue
                frame = FRAMES[index % len(FRAMES)]
                self.wfile.write(frame)
                sent += len(frame)
                index += 1
        except (BrokenPipeError, ConnectionResetError, OSError) as e:
            reason = f"client closed ({e.__class__.__name__})"
        finally:
            with STATE.lock:
                STATE.connections.pop(conn_id, None)
            log(f"stream #{conn_id}: end after {sent} bytes, {time.time() - start:.1f} s: {reason}")
            if reason.startswith("dropped"):
                try:
                    if STATE.reset:
                        self.connection.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, struct.pack("ii", 1, 0))
                    else:
                        self.connection.shutdown(socket.SHUT_RDWR)
                except OSError:
                    pass


class StreamServer(ThreadingHTTPServer):
    daemon_threads = True
    allow_reuse_address = True


class StreamListener:
    """Owns the stream port's server; closing it makes the port refuse connections."""

    def __init__(self, port):
        self.port = port
        self.server = None
        self.lock = threading.Lock()

    def open(self):
        with self.lock:
            if self.server is None:
                self.server = StreamServer(("", self.port), StreamHandler)
                threading.Thread(target=self.server.serve_forever, daemon=True).start()
                log(f"stream port {self.port} open")

    def close(self):
        with self.lock:
            if self.server is not None:
                self.server.shutdown()
                self.server.server_close()
                self.server = None
                log(f"stream port {self.port} closed (connections refused)")


LISTENER = None


def drop_all(reset=False):
    with STATE.lock:
        STATE.reset = reset
        STATE.generation += 1
        STATE.stall_until = 0.0
        STATE.cond.notify_all()


class ControlHandler(BaseHTTPRequestHandler):
    def log_message(self, fmt, *args):
        pass

    def reply(self, text):
        body = (text + "\n").encode()
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        url = urlparse(self.path)
        cmd = url.path.strip("/")
        q = parse_qs(url.query)
        seconds = float(q["s"][0]) if "s" in q else None
        now = time.time()
        if cmd == "drop":
            reset = q.get("rst", ["0"])[0] == "1"
            drop_all(reset)
            log("control: drop" + (" with TCP reset" if reset else ""))
            self.reply("dropped")
        elif cmd == "stall":
            with STATE.lock:
                STATE.stall_until = now + seconds if seconds else float("inf")
            log(f"control: stall {seconds if seconds else 'until resume'}")
            self.reply("stalled")
        elif cmd == "resume":
            with STATE.lock:
                STATE.stall_until = 0.0
                STATE.cond.notify_all()
            log("control: resume")
            self.reply("resumed")
        elif cmd == "refuse":
            seconds = seconds or 10.0
            log(f"control: refuse for {seconds} s")
            drop_all()
            LISTENER.close()
            threading.Timer(seconds, LISTENER.open).start()
            self.reply(f"refusing for {seconds} s")
        elif cmd == "error":
            seconds = seconds or 10.0
            with STATE.lock:
                STATE.error_until = now + seconds
            drop_all()
            log(f"control: HTTP 503 for {seconds} s")
            self.reply(f"503 for {seconds} s")
        elif cmd == "accept-drop":
            n = int(q["n"][0]) if "n" in q else 1
            with STATE.lock:
                STATE.accept_drop = n
            drop_all()
            log(f"control: drop, then accept and drop the next {n} connections")
            self.reply(f"accept-drop {n}")
        elif cmd == "status":
            with STATE.lock:
                stall = STATE.stall_until - now if STATE.stall_until > now else 0
                text = (f"connections: {len(STATE.connections)} {list(STATE.connections.values())}\n"
                        f"last: {max(STATE.connections) if STATE.connections else 0}\n"
                        f"stalled: {stall:.1f} s, refusing: {LISTENER.server is None}, "
                        f"503: {max(0.0, STATE.error_until - now):.1f} s, accept-drop: {STATE.accept_drop}")
            self.reply(text)
        else:
            self.send_error(404, "unknown command")


def main():
    global FRAMES, FRAME_DURATION, LISTENER
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--port", type=int, default=8765, help="stream port (default 8765)")
    parser.add_argument("--control-port", type=int, default=8766, help="control port (default 8766)")
    parser.add_argument("--file", help="MP3 file to loop (default: silence)")
    args = parser.parse_args()
    if args.file:
        FRAMES, FRAME_DURATION = file_frames(args.file)
        log(f"looping {len(FRAMES)} frames of {args.file}")
    else:
        FRAMES, FRAME_DURATION = silent_frames()
        log("streaming silence")
    LISTENER = StreamListener(args.port)
    LISTENER.open()
    control = ThreadingHTTPServer(("127.0.0.1", args.control_port), ControlHandler)
    control.daemon_threads = True
    log(f"control port {args.control_port}")
    try:
        control.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
