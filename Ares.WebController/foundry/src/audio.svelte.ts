// The player's audio for all users. The game master's browser plays the Ares player's audio stream
// (GET /api/audio; decoded with WebCodecs, or else by an audio element) into a MediaStream and sends it to each other user over WebRTC; the module's
// socket carries the signaling. The other users play it in Foundry's music context, so the
// Playlists volume applies. The game master hears the Ares player itself.
import { untrack } from 'svelte';
import { player } from '../../src/lib/player.svelte';
import { apiUrl } from '../../src/lib/api';
import { MODULE_ID, iceServers, receiveEnabled, relayEnabled } from './settings';
import { OpusStream, canDecodeOpus } from './opus-stream';

const SOCKET = `module.${MODULE_ID}`;

/** Opus bitrate of the WebRTC connections: music, not speech. */
const BITRATE = 128_000;
/** A connection that failed is tried again after this time (if the user is still there). */
const RETRY_MS = 5_000;
/** The audio element (without WebCodecs) may fall behind the player while it waits for data; then it starts anew. */
const MAX_LAG_S = 4;

type Signal =
  | { type: 'source'; from: string }
  | { type: 'hello'; from: string; to?: string }
  | { type: 'bye'; from: string }
  | { type: 'offer' | 'answer'; from: string; to: string; sdp: string }
  | { type: 'ice'; from: string; to: string; candidate: RTCIceCandidateInit };

export type StreamState = 'off' | 'waiting' | 'connecting' | 'playing' | 'stalled';

export const audio = $state({
  /** Game master: the state of the player's stream in this browser. */
  stream: 'off' as StreamState,
  /** Game master: the connection state per user id. */
  peers: {} as Record<string, RTCPeerConnectionState>,
  /** Other users: the state of the connection to the game master who passes the audio on. */
  receiving: 'off' as RTCPeerConnectionState | 'off',
});

function send(signal: Signal): void {
  game.socket.emit(SOCKET, signal);
}

/** Sets Opus to stereo and a music bitrate (WebRTC's default is mono for speech). */
function tuneOpus(sdp: string): string {
  const match = /a=rtpmap:(\d+) opus\/48000\/2/i.exec(sdp);
  if (!match) return sdp;
  const pt = match[1];
  return sdp.replace(new RegExp(`a=fmtp:${pt} ([^\\r\\n]*)`), (_line, params: string) => {
    const kept = params.split(';').map((p) => p.trim())
      .filter((p) => p && !/^(stereo|sprop-stereo|maxaveragebitrate)=/i.test(p));
    return `a=fmtp:${pt} ${[...kept, 'stereo=1', 'sprop-stereo=1', `maxaveragebitrate=${BITRATE}`].join(';')}`;
  });
}

/* ------------------------------------------------------------------ */
/*  Game master: the relay                                             */
/* ------------------------------------------------------------------ */

let relaying = false;
/** Counts the relay's starts and stops: a start that waited for the first gesture goes on only if it is still the latest. */
let relayGeneration = 0;
let context: AudioContext | null = null;
let destination: MediaStreamAudioDestinationNode | null = null;
let useDecoder = false;
let decoded: OpusStream | null = null;
let element: HTMLAudioElement | null = null;
let elementSource: MediaElementAudioSourceNode | null = null;
let restartTimer: ReturnType<typeof setTimeout> | undefined;
let lagTimer: ReturnType<typeof setInterval> | undefined;
const peers = new Map<string, RTCPeerConnection>();
const retryTimers = new Map<string, ReturnType<typeof setTimeout>>();

function wantRelay(): boolean {
  return relayEnabled() && player.connected && player.state?.audioStream === true;
}

async function startRelay(): Promise<void> {
  if (relaying) return;
  relaying = true;
  const generation = ++relayGeneration;
  audio.stream = 'waiting';
  // browsers start audio only after a user gesture; Foundry waits for the first one
  await game.audio.unlock;
  const decoder = await canDecodeOpus();
  if (!relaying || generation !== relayGeneration) return;
  useDecoder = decoder;
  context = new AudioContext({ sampleRate: 48000 });
  destination = context.createMediaStreamDestination();
  openStream();
  lagTimer = setInterval(checkLag, 5_000);
  send({ type: 'source', from: game.userId });
}

/** Connects to the player's stream again after a while (it ended, broke or fell behind). */
function restartLater(): void {
  if (!relaying) return;
  audio.stream = 'stalled';
  clearTimeout(restartTimer);
  restartTimer = setTimeout(openStream, 2_000);
}

function openStream(): void {
  if (!context || !destination) return;
  closeStream();
  audio.stream = 'connecting';
  void context.resume();
  // a new URL each time, so nothing comes from a cache
  const url = `${apiUrl('audio')}?t=${Date.now()}`;
  if (useDecoder) {
    const stream: OpusStream = new OpusStream(url, context, destination, {
      onPlaying: () => { if (decoded === stream) audio.stream = 'playing'; },
      onEnded: (error) => {
        if (decoded !== stream) return;
        if (error) console.warn(`${MODULE_ID} | audio stream:`, error);
        restartLater();
      },
    });
    decoded = stream;
    return;
  }
  const el = new Audio();
  el.crossOrigin = 'anonymous';
  el.preload = 'auto';
  el.src = url;
  el.addEventListener('playing', () => { if (element === el) audio.stream = 'playing'; });
  el.addEventListener('waiting', () => { if (element === el) audio.stream = 'connecting'; });
  const restart = () => { if (element === el) restartLater(); };
  el.addEventListener('error', restart);
  el.addEventListener('ended', restart);
  element = el;
  elementSource = context.createMediaElementSource(el);
  elementSource.connect(destination);
  el.play().catch(restart);
}

/** How far (seconds) the stream plays behind the data that came from the player. */
export function streamLag(): number {
  if (decoded) return decoded.lag;
  if (!element || element.buffered.length === 0) return 0;
  return element.buffered.end(element.buffered.length - 1) - element.currentTime;
}

/** An audio element that has fallen far behind the player starts anew. */
function checkLag(): void {
  if (element && streamLag() > MAX_LAG_S) openStream();
}

function closeStream(): void {
  clearTimeout(restartTimer);
  decoded?.stop();
  decoded = null;
  if (element) {
    element.pause();
    element.removeAttribute('src');
    element.load();
    element = null;
  }
  elementSource?.disconnect();
  elementSource = null;
}

function stopRelay(): void {
  if (!relaying) return;
  relaying = false;
  relayGeneration++;
  clearInterval(lagTimer);
  closeStream();
  for (const userId of [...peers.keys()]) closePeer(userId);
  void context?.close();
  context = null;
  destination = null;
  audio.stream = 'off';
  send({ type: 'bye', from: game.userId });
}

function closePeer(userId: string): void {
  clearTimeout(retryTimers.get(userId));
  retryTimers.delete(userId);
  peers.get(userId)?.close();
  peers.delete(userId);
  delete audio.peers[userId];
}

async function connectPeer(userId: string): Promise<void> {
  if (!relaying || !destination || userId === game.userId) return;
  closePeer(userId);
  const pc = new RTCPeerConnection({ iceServers: iceServers() });
  peers.set(userId, pc);
  audio.peers[userId] = pc.connectionState;
  for (const track of destination.stream.getAudioTracks()) pc.addTrack(track, destination.stream);
  pc.onicecandidate = (e) => {
    if (e.candidate) send({ type: 'ice', from: game.userId, to: userId, candidate: e.candidate.toJSON() });
  };
  pc.onconnectionstatechange = () => {
    if (peers.get(userId) !== pc) return;
    audio.peers[userId] = pc.connectionState;
    if (pc.connectionState === 'connected') void setBitrate(pc);
    if (pc.connectionState === 'failed') {
      retryTimers.set(userId, setTimeout(() => {
        if (peers.get(userId) === pc && game.users.get(userId)?.active) void connectPeer(userId);
      }, RETRY_MS));
    }
  };
  const offer = await pc.createOffer();
  await pc.setLocalDescription({ type: 'offer', sdp: tuneOpus(offer.sdp ?? '') });
  send({ type: 'offer', from: game.userId, to: userId, sdp: pc.localDescription?.sdp ?? '' });
}

async function setBitrate(pc: RTCPeerConnection): Promise<void> {
  for (const sender of pc.getSenders()) {
    const parameters = sender.getParameters();
    if (!parameters.encodings?.length) continue;
    parameters.encodings[0].maxBitrate = BITRATE;
    await sender.setParameters(parameters).catch(() => {});
  }
}

/* ------------------------------------------------------------------ */
/*  Other users: receiving                                             */
/* ------------------------------------------------------------------ */

let incoming: RTCPeerConnection | null = null;
let sourceUser: string | null = null;
let incomingNode: MediaStreamAudioSourceNode | null = null;
let keepAlive: HTMLAudioElement | null = null;
let analyser: AnalyserNode | null = null;

function closeIncoming(): void {
  incoming?.close();
  incoming = null;
  incomingNode?.disconnect();
  incomingNode = null;
  analyser = null;
  if (keepAlive) {
    keepAlive.srcObject = null;
    keepAlive = null;
  }
  audio.receiving = 'off';
}

async function play(stream: MediaStream): Promise<void> {
  await game.audio.unlock;
  if (!incoming) return;
  // Chrome plays a remote WebRTC stream through Web Audio only while a media element uses it too
  keepAlive = new Audio();
  keepAlive.muted = true;
  keepAlive.srcObject = stream;
  void keepAlive.play().catch(() => {});
  const ctx = game.audio.music;
  incomingNode = ctx.createMediaStreamSource(stream);
  analyser = ctx.createAnalyser();
  incomingNode.connect(analyser);
  incomingNode.connect(ctx.gainNode);
}

async function acceptOffer(from: string, sdp: string): Promise<void> {
  closeIncoming();
  if (!receiveEnabled() || relaying) return;
  sourceUser = from;
  const pc = new RTCPeerConnection({ iceServers: iceServers() });
  incoming = pc;
  audio.receiving = pc.connectionState;
  pc.onicecandidate = (e) => {
    if (e.candidate) send({ type: 'ice', from: game.userId, to: from, candidate: e.candidate.toJSON() });
  };
  pc.onconnectionstatechange = () => {
    if (incoming === pc) audio.receiving = pc.connectionState;
  };
  pc.ontrack = (e) => {
    if (incoming === pc) void play(e.streams[0] ?? new MediaStream([e.track]));
  };
  await pc.setRemoteDescription({ type: 'offer', sdp });
  const answer = await pc.createAnswer();
  await pc.setLocalDescription({ type: 'answer', sdp: tuneOpus(answer.sdp ?? '') });
  send({ type: 'answer', from: game.userId, to: from, sdp: pc.localDescription?.sdp ?? '' });
}

/** The current level of the received audio (0..1, before Foundry's volume), for checks. */
export function receivedLevel(): number {
  if (!analyser) return 0;
  const data = new Float32Array(analyser.fftSize);
  analyser.getFloatTimeDomainData(data);
  let sum = 0;
  for (const v of data) sum += v * v;
  return Math.sqrt(sum / data.length);
}

/* ------------------------------------------------------------------ */
/*  Signaling                                                          */
/* ------------------------------------------------------------------ */

// one message after the other: an ICE candidate must not overtake the offer it belongs to
let queue: Promise<void> = Promise.resolve();

function onSignal(signal: Signal): void {
  if ('to' in signal && signal.to && signal.to !== game.userId) return;
  queue = queue.then(() => handleSignal(signal)).catch((e) => console.warn(`${MODULE_ID} |`, e));
}

async function handleSignal(signal: Signal): Promise<void> {
  switch (signal.type) {
    case 'source':
      // a game master passes the audio on: ask for a connection
      if (!relaying && receiveEnabled()) send({ type: 'hello', from: game.userId, to: signal.from });
      break;
    case 'hello':
      if (relaying) await connectPeer(signal.from);
      break;
    case 'bye':
      if (signal.from === sourceUser) closeIncoming();
      break;
    case 'offer':
      await acceptOffer(signal.from, signal.sdp);
      break;
    case 'answer': {
      const pc = peers.get(signal.from);
      if (pc && pc.signalingState === 'have-local-offer') await pc.setRemoteDescription({ type: 'answer', sdp: signal.sdp });
      break;
    }
    case 'ice': {
      const pc = relaying ? peers.get(signal.from) : (signal.from === sourceUser ? incoming : null);
      if (pc) await pc.addIceCandidate(signal.candidate).catch(() => {});
      break;
    }
  }
}

/** Applies changed settings or a changed player state. */
export function updateAudio(): void {
  if (game.user.isGM && wantRelay()) void startRelay();
  else stopRelay();
  if (!receiveEnabled()) closeIncoming();
  else if (!relaying && !incoming) send({ type: 'hello', from: game.userId });
}

/** Called once Foundry is ready. */
export function startAudio(): void {
  game.socket.on(SOCKET, onSignal);
  Hooks.on('userConnected', (user: FoundryUser, connected: boolean) => {
    if (connected) return;
    if (peers.has(user.id)) closePeer(user.id);
    if (user.id === sourceUser) closeIncoming();
  });
  if (game.user.isGM) {
    $effect.root(() => {
      $effect(() => {
        // follows the connection to the player and its audio stream setting
        void player.connected;
        void player.state?.audioStream;
        untrack(updateAudio);
      });
    });
  } else if (receiveEnabled()) {
    // a game master who passes the audio on connects to this user
    send({ type: 'hello', from: game.userId });
  }
}
