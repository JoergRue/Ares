// The controller's own settings, kept in the browser's (or app's) local storage.
import type { VolumeTarget } from './types';

export type MessageLevel = 'error' | 'warning' | 'info' | 'debug';
export type VolumeKeys = 'none' | VolumeTarget;

export interface Settings {
  /** 'auto' (find players in the network) or a fixed address 'host[:port]'. App only. */
  connection: string;
  /** Port of the players' UDP broadcast. App only. */
  udpPort: number;
  /** Least important message type that is shown. */
  messageLevel: MessageLevel;
  /** Which volume the hardware volume keys change. App only. */
  volumeKeys: VolumeKeys;
}

const KEY = 'ares.settings';
const DEFAULTS: Settings = { connection: 'auto', udpPort: 8009, messageLevel: 'error', volumeKeys: 'overall' };

function load(): Settings {
  try {
    const stored = JSON.parse(localStorage.getItem(KEY) ?? '{}') as Partial<Settings>;
    return { ...DEFAULTS, ...stored };
  } catch {
    return { ...DEFAULTS };
  }
}

export const settings = $state<Settings>(load());

export function saveSettings(): void {
  localStorage.setItem(KEY, JSON.stringify(settings));
}

const LEVELS: MessageLevel[] = ['debug', 'info', 'warning', 'error'];

/** Whether a message of this type passes the message level setting. */
export function isShown(type: string): boolean {
  const index = LEVELS.indexOf(type as MessageLevel);
  return index < 0 || index >= LEVELS.indexOf(settings.messageLevel);
}

/** Parses a fixed player address ('host', 'host:port' or the old app's 'host,port'). */
export function parseAddress(text: string): { host: string; port: number } | null {
  const match = /^\s*(\[[^\]]+\]|[^\s:,[\]]+)(?:[:,](\d{1,5}))?\s*$/.exec(text);
  if (!match) return null;
  const port = match[2] ? Number(match[2]) : 11113;
  return port > 0 && port < 65536 ? { host: match[1], port } : null;
}
