// The player's state, kept current through the event stream (Server-Sent Events).
import type { PlayerMessage, PlayerState } from './types';

/** Parts of the state that the player sends as events of their own. */
const PARTS = [
  'activeMode', 'activeElements', 'music', 'musicList', 'volume', 'repeat',
  'tagCategories', 'tags', 'musicOnAllSpeakers', 'previousNextFading', 'importProgress',
] as const satisfies readonly (keyof PlayerState)[];

/** The player pings every 20 s; without any event for this long the connection is renewed. */
const WATCHDOG_MS = 50_000;

export interface Toast extends PlayerMessage { id: number }

export const player = $state({
  state: null as PlayerState | null,
  connected: false,
  toasts: [] as Toast[],
});

let nextToastId = 1;

export function showMessage(message: PlayerMessage): void {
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

/** Opens (or renews) the event stream. The browser reconnects by itself after errors. */
export function connect(): void {
  source?.close();
  const es = new EventSource('api/events');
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

// A phone that comes back from sleep should see the current state at once
document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'visible' && (!player.connected || source?.readyState === EventSource.CLOSED)) {
    connect();
  }
});
