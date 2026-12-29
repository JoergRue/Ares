// Plays the player's Ogg Opus stream (GET /api/audio) with little delay: fetch reads it,
// WebCodecs decodes the Opus packets, and the decoded audio is scheduled on an AudioContext
// with a short buffer. An audio element would buffer one or two seconds before it plays.

/** Delay between receiving and playing: room for the network's and the decoder's jitter. */
const BUFFER_S = 0.25;
/** More audio than this waiting to be played (e.g. after the tab was in the background): start anew. */
const MAX_AHEAD_S = 1.5;

/** Whether this browser can decode Opus with WebCodecs. */
export async function canDecodeOpus(): Promise<boolean> {
  if (typeof AudioDecoder === 'undefined') return false;
  try {
    const support = await AudioDecoder.isConfigSupported({ codec: 'opus', sampleRate: 48000, numberOfChannels: 2 });
    return support.supported === true;
  } catch {
    return false;
  }
}

/** Splits an Ogg stream into packets (see RFC 3533). */
class OggPackets {
  private buffer = new Uint8Array(0);
  private partial: Uint8Array[] = [];

  /** Adds data and returns the packets that are complete now. */
  push(data: Uint8Array): Uint8Array[] {
    const joined = new Uint8Array(this.buffer.length + data.length);
    joined.set(this.buffer);
    joined.set(data, this.buffer.length);
    const packets: Uint8Array[] = [];
    let pos = 0;
    while (joined.length - pos >= 27) {
      if (joined[pos] !== 0x4f || joined[pos + 1] !== 0x67 || joined[pos + 2] !== 0x67 || joined[pos + 3] !== 0x53) {
        pos++; // not at "OggS": look for the next page
        continue;
      }
      const segments = joined[pos + 26];
      if (joined.length - pos < 27 + segments) break;
      let size = 0;
      for (let i = 0; i < segments; i++) size += joined[pos + 27 + i];
      if (joined.length - pos < 27 + segments + size) break;
      if ((joined[pos + 5] & 0x01) === 0) this.partial = []; // no continued packet: drop a broken one
      let offset = pos + 27 + segments;
      for (let i = 0; i < segments; i++) {
        const lacing = joined[pos + 27 + i];
        this.partial.push(joined.subarray(offset, offset + lacing));
        offset += lacing;
        if (lacing < 255) {
          packets.push(concat(this.partial));
          this.partial = [];
        }
      }
      pos += 27 + segments + size;
    }
    this.buffer = joined.slice(pos);
    return packets;
  }
}

function concat(parts: Uint8Array[]): Uint8Array {
  const result = new Uint8Array(parts.reduce((n, p) => n + p.length, 0));
  let offset = 0;
  for (const p of parts) {
    result.set(p, offset);
    offset += p.length;
  }
  return result;
}

function startsWith(packet: Uint8Array, text: string): boolean {
  return packet.length >= text.length && [...text].every((c, i) => packet[i] === c.charCodeAt(0));
}

export interface OpusStreamEvents {
  /** The first audio was scheduled. */
  onPlaying(): void;
  /** The stream ended or broke (not after stop()). */
  onEnded(error?: unknown): void;
}

/** One connection to the stream; stop() ends it. */
export class OpusStream {
  private readonly abort = new AbortController();
  private decoder: AudioDecoder | null = null;
  private nextTime = 0;
  private playing = false;
  private stopped = false;
  private timestamp = 0;

  constructor(private readonly url: string, private readonly context: AudioContext,
    private readonly output: AudioNode, private readonly events: OpusStreamEvents) {
    void this.run();
  }

  stop(): void {
    this.stopped = true;
    this.abort.abort();
    if (this.decoder && this.decoder.state !== 'closed') this.decoder.close();
  }

  /** How far ahead of the context's time the audio is scheduled (seconds). */
  get lag(): number {
    return Math.max(0, this.nextTime - this.context.currentTime);
  }

  private async run(): Promise<void> {
    try {
      const response = await fetch(this.url, { signal: this.abort.signal, cache: 'no-store' });
      if (!response.ok || !response.body) throw new Error(`HTTP ${response.status}`);
      const reader = response.body.getReader();
      const ogg = new OggPackets();
      for (;;) {
        const { value, done } = await reader.read();
        if (done) break;
        for (const packet of ogg.push(value)) this.packet(packet);
      }
      if (!this.stopped) this.events.onEnded();
    } catch (e) {
      if (!this.stopped) this.events.onEnded(e);
    } finally {
      if (this.decoder && this.decoder.state !== 'closed') this.decoder.close();
    }
  }

  private packet(packet: Uint8Array): void {
    if (startsWith(packet, 'OpusHead')) {
      this.decoder?.close();
      this.decoder = new AudioDecoder({
        output: (data) => this.play(data),
        error: (e) => { if (!this.stopped) { this.stop(); this.events.onEnded(e); } },
      });
      this.decoder.configure({ codec: 'opus', sampleRate: 48000, numberOfChannels: packet[9] || 2, description: packet });
      return;
    }
    if (startsWith(packet, 'OpusTags') || !this.decoder || this.decoder.state !== 'configured') return;
    this.decoder.decode(new EncodedAudioChunk({ type: 'key', timestamp: this.timestamp, data: packet }));
    this.timestamp += 20_000;
  }

  private play(data: AudioData): void {
    try {
      if (this.stopped) return;
      const buffer = this.context.createBuffer(data.numberOfChannels, data.numberOfFrames, data.sampleRate);
      for (let channel = 0; channel < data.numberOfChannels; channel++) {
        const samples = new Float32Array(data.numberOfFrames);
        data.copyTo(samples, { planeIndex: channel, format: 'f32-planar' });
        buffer.copyToChannel(samples, channel);
      }
      const now = this.context.currentTime;
      // too late (data came late) or too far ahead (a burst): back to the normal delay
      if (this.nextTime < now || this.nextTime > now + MAX_AHEAD_S) this.nextTime = now + BUFFER_S;
      const source = this.context.createBufferSource();
      source.buffer = buffer;
      source.connect(this.output);
      source.start(this.nextTime);
      this.nextTime += buffer.duration;
      if (!this.playing) {
        this.playing = true;
        this.events.onPlaying();
      }
    } finally {
      data.close();
    }
  }
}
