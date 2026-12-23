// App only: finding players, connecting to one, hardware volume keys.
import { AresNative, isApp, type FoundPlayer } from './platform';
import { connect, disconnect, player, showMessage } from './player.svelte';
import { parseAddress, settings } from './settings.svelte';
import { api } from './api';
import { t } from './i18n';

export const discovery = $state({
  players: [] as FoundPlayer[],
  searching: false,
  /** The name shown for the connected player before its state arrives. */
  current: null as string | null,
});

/** Connect automatically to the first player found (once per search, as the old app did). */
let autoConnect = true;

function urlOf(host: string, port: number): string {
  const h = host.includes(':') && !host.startsWith('[') ? `[${host}]` : host;
  return `http://${h}:${port}/`;
}

export function connectTo(found: FoundPlayer): void {
  autoConnect = false;
  discovery.current = found.name;
  connect(urlOf(found.host, found.port));
  showMessage({ type: 'info', text: t('connectingTo', found.name) });
}

/** Connects as the settings say: to the fixed address, or to the first player found. */
export async function startConnection(): Promise<void> {
  if (!isApp) return;
  if (settings.connection.trim().toLowerCase() !== 'auto') {
    await stopSearch();
    const address = parseAddress(settings.connection);
    if (!address) {
      showMessage({ type: 'error', text: t('invalidAddress') });
      return;
    }
    connectTo({ name: address.host, ...address });
    return;
  }
  autoConnect = !player.active;
  await startSearch();
}

export async function startSearch(): Promise<void> {
  await stopSearch();
  discovery.players = [];
  discovery.searching = true;
  await AresNative.startDiscovery({ udpPort: settings.udpPort });
}

export async function stopSearch(): Promise<void> {
  if (!discovery.searching) return;
  discovery.searching = false;
  await AresNative.stopDiscovery();
}

export function disconnectPlayer(): void {
  disconnect();
  discovery.current = null;
  autoConnect = false;
}

function playerFound(found: FoundPlayer): void {
  const index = discovery.players.findIndex((p) => p.name === found.name);
  if (index >= 0) discovery.players[index] = found;
  else discovery.players.push(found);
  if (autoConnect && !player.active) connectTo(found);
}

function volumeKey(direction: 'up' | 'down'): void {
  const target = settings.volumeKeys;
  if (target === 'none' || !player.state || !player.connected) return;
  const current = player.state.volume[target];
  const value = direction === 'up' ? Math.min(100, current + 10) : Math.max(0, current - 10);
  player.state.volume[target] = value;
  api.setVolume(target, value);
}

export function initApp(): void {
  if (!isApp) return;
  void AresNative.addListener('playerFound', playerFound);
  void AresNative.addListener('volumeKey', (key) => volumeKey(key.direction));
  $effect.root(() => {
    $effect(() => {
      // the keys only belong to Ares while a player is connected
      void AresNative.setVolumeKeys({ enabled: settings.volumeKeys !== 'none' && player.connected });
    });
  });
  // searching keeps Wi-Fi multicast on: only while the app is in front
  document.addEventListener('visibilitychange', () => {
    if (settings.connection !== 'auto') return;
    if (document.visibilityState === 'hidden') void stopSearch();
    else if (!discovery.searching) void startSearch();
  });
  void AresNative.requestLocalNetwork().then(({ granted }) => {
    if (!granted) showMessage({ type: 'error', text: t('localNetworkDenied') });
    void startConnection();
  });
}
