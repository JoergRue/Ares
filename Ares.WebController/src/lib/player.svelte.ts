// The player's state, kept current through the event stream (Server-Sent Events).
import type { PlayerMessage, PlayerState } from './types';
import { apiUrl, setBaseUrl } from './api';
import { isShown } from './settings.svelte';

/** Parts of the state that the player sends as events of their own. */
const PARTS = [
  'activeMode', 'activeElements', 'music', 'musicList', 'volume', 'repeat',
  'tagCategories', 'tags', 'musicOnAllSpeakers', 'previousNextFading', 'importProgress', 'audioStream',
] as const satisfies readonly (keyof PlayerState)[];

/** The player pings every 20 s; without any event for this long the connection is renewed. */
const WATCHDOG_MS = 50_000;

export interface Toast extends PlayerMessage { id: number }

export const player = $state({
  state: null as PlayerState | null,
  connected: false,
  /** Whether a connection is wanted (always in the browser; in the app once a player is chosen). */
  active: false,
  /** The chosen player's base URL in the app ('' in the browser). */
  baseUrl: '',
  toasts: [] as Toast[],
});

let nextToastId = 1;

export function showMessage(message: PlayerMessage): void {
  if (!isShown(message.type)) return;
  const toast = { ...message, id: nextToastId++ };
  player.toasts.push(toast);
  setTimeout(() => dismissMessage(toast.id), 6000);
}

export function dismissMessage(id: number): void {
  const index = player.toasts.findIndex((t) => t.id === id);
  if (index >= 0) player.toasts.splice(index, 1);
}

let source: EventSource | null = null;
let watchdog: ReturnType<typeof setTimeout> | undefined;

function resetWatchdog(): void {
  clearTimeout(watchdog);
  watchdog = setTimeout(() => {
    // The browser didn't notice that the connection is gone (e.g. the phone slept)
    connect();
  }, WATCHDOG_MS);
}

/** Opens (or renews) the event stream, to the given player or the page's own server. The browser reconnects by itself after errors. */
export function connect(baseUrl: string = player.baseUrl): void {
  source?.close();
  if (baseUrl !== player.baseUrl) {
    player.state = null;
    player.baseUrl = baseUrl;
  }
  setBaseUrl(baseUrl);
  player.active = true;
  const es = new EventSource(apiUrl('events'));
  source = es;

  es.onopen = () => {
    player.connected = true;
    resetWatchdog();
  };
  es.onerror = () => {
    player.connected = false;
  };
  es.addEventListener('state', (e) => {
    player.state = JSON.parse(e.data) as PlayerState;
    player.connected = true;
    resetWatchdog();
  });
  for (const part of PARTS) {
    es.addEventListener(part, (e) => {
      resetWatchdog();
      if (player.state) {
        (player.state as unknown as Record<string, unknown>)[part] = JSON.parse(e.data);
      }
    });
  }
  es.addEventListener('message', (e) => {
    resetWatchdog();
    showMessage(JSON.parse(e.data) as PlayerMessage);
  });
  es.addEventListener('ping', resetWatchdog);
}

/** Closes the event stream (app: back to choosing a player). */
export function disconnect(): void {
  source?.close();
  source = null;
  clearTimeout(watchdog);
  player.active = false;
  player.connected = false;
  player.state = null;
}

// A phone that comes back from sleep should see the current state at once
document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'visible' && player.active && (!player.connected || source?.readyState === EventSource.CLOSED)) {
    connect();
  }
});
