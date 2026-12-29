// The module's settings (Foundry's Configure Settings dialog).
import { options } from './options.svelte';

export const MODULE_ID = 'ares';

export const DEFAULT_PLAYER_URL = 'http://localhost:11113/';

/** STUN servers as Foundry's own audio/video uses them (SimplePeer's defaults). */
const DEFAULT_STUN = 'stun:stun.l.google.com:19302 stun:global.stun.twilio.com:3478';

/** Called in the setup hook: the user is known then (some settings are only for game masters). */
export function registerSettings(onPlayerUrlChange: () => void, onAudioSettingChange: () => void, onPinnedChange: () => void): void {
  game.settings.register(MODULE_ID, 'playerUrl', {
    name: 'ARES.Settings.PlayerUrl.Name',
    hint: 'ARES.Settings.PlayerUrl.Hint',
    scope: 'client',
    config: game.user.isGM,
    type: String,
    default: DEFAULT_PLAYER_URL,
    onChange: onPlayerUrlChange,
  });
  game.settings.register(MODULE_ID, 'pinned', {
    name: 'ARES.Settings.Pinned.Name',
    hint: 'ARES.Settings.Pinned.Hint',
    scope: 'client',
    config: game.user.isGM,
    type: Boolean,
    default: false,
    onChange: onPinnedChange,
  });
  game.settings.register(MODULE_ID, 'showKeys', {
    name: 'ARES.Settings.ShowKeys.Name',
    hint: 'ARES.Settings.ShowKeys.Hint',
    scope: 'client',
    config: game.user.isGM,
    type: Boolean,
    default: false,
    onChange: (value: unknown) => (options.showKeys = value === true),
  });
  options.showKeys = game.settings.get(MODULE_ID, 'showKeys') === true;
  game.settings.register(MODULE_ID, 'relay', {
    name: 'ARES.Settings.Relay.Name',
    hint: 'ARES.Settings.Relay.Hint',
    scope: 'client',
    config: game.user.isGM,
    type: Boolean,
    default: true,
    onChange: onAudioSettingChange,
  });
  game.settings.register(MODULE_ID, 'receive', {
    name: 'ARES.Settings.Receive.Name',
    hint: 'ARES.Settings.Receive.Hint',
    scope: 'client',
    config: true,
    type: Boolean,
    default: true,
    onChange: onAudioSettingChange,
  });
  game.settings.register(MODULE_ID, 'iceServers', {
    name: 'ARES.Settings.IceServers.Name',
    hint: 'ARES.Settings.IceServers.Hint',
    scope: 'world',
    config: true,
    type: String,
    default: DEFAULT_STUN,
    requiresReload: true,
  });
}

/** The player's base URL, ending with '/'. */
export function playerUrl(): string {
  let url = String(game.settings.get(MODULE_ID, 'playerUrl') || DEFAULT_PLAYER_URL).trim();
  if (!/^https?:\/\//i.test(url)) url = `http://${url}`;
  return url.endsWith('/') ? url : `${url}/`;
}

/** Whether the Ares tab stays visible below the other sidebar tabs. */
export function pinned(): boolean {
  return game.settings.get(MODULE_ID, 'pinned') === true;
}

export function relayEnabled(): boolean {
  return game.user.isGM && game.settings.get(MODULE_ID, 'relay') === true;
}

export function receiveEnabled(): boolean {
  return game.settings.get(MODULE_ID, 'receive') === true;
}

/** STUN servers of the module's setting, plus the TURN relay of Foundry's audio/video settings. */
export function iceServers(): RTCIceServer[] {
  const servers: RTCIceServer[] = [];
  // an address without its scheme would make RTCPeerConnection throw: take it as a STUN server
  const stun = String(game.settings.get(MODULE_ID, 'iceServers') ?? '').split(/[\s,]+/).filter((s) => s.length > 0)
    .map((s) => (/^(stuns?|turns?):/i.test(s) ? s : `stun:${s}`));
  if (stun.length > 0) servers.push({ urls: stun });
  let turn: { type?: string; url?: string; username?: string; password?: string } | undefined;
  try {
    turn = (game.settings.get('core', 'rtcWorldSettings') as { turn?: typeof turn } | undefined)?.turn;
  } catch {
    // another Foundry version without this setting
  }
  if (turn?.type === 'custom' && turn.url && turn.username && turn.password) {
    servers.push({ urls: turn.url, username: turn.username, credential: turn.password });
  }
  return servers;
}

/** A text of the module's language files. */
export function loc(key: string, data?: Record<string, string | number>): string {
  return data ? game.i18n.format(`ARES.${key}`, data) : game.i18n.localize(`ARES.${key}`);
}
