// The parts of Foundry VTT's client API (v13/v14) that the module uses. Foundry ships no types;
// these declarations only cover what the module calls.

interface FoundryUser {
  id: string;
  name: string;
  isGM: boolean;
  active: boolean;
}

interface FoundryAudioContext extends AudioContext {
  /** Foundry's volume for this context (Playlists, Ambient or Interface slider). */
  gainNode: GainNode;
}

interface FoundrySettingConfig {
  name: string;
  hint?: string;
  scope: 'world' | 'client' | 'user';
  config: boolean;
  type: typeof String | typeof Boolean | typeof Number;
  default: unknown;
  requiresReload?: boolean;
  onChange?: (value: unknown) => void;
}

declare const game: {
  user: FoundryUser;
  userId: string;
  users: { get(id: string): FoundryUser | undefined; contents: FoundryUser[] };
  i18n: { lang: string; localize(key: string): string; format(key: string, data: Record<string, string | number>): string };
  settings: {
    register(namespace: string, key: string, config: FoundrySettingConfig): void;
    get(namespace: string, key: string): unknown;
    set(namespace: string, key: string, value: unknown): Promise<unknown>;
  };
  socket: {
    emit(event: string, data: unknown): void;
    on(event: string, handler: (data: never) => void): void;
  };
  audio: {
    /** Resolves once the user's first gesture allowed audio (the contexts exist then). */
    unlock: Promise<void>;
    locked: boolean;
    music: FoundryAudioContext;
  };
  modules: { get(id: string): ({ api?: unknown } & Record<string, unknown>) | undefined };
};

declare const Hooks: {
  once(hook: string, fn: (...args: never[]) => unknown): number;
  on(hook: string, fn: (...args: never[]) => unknown): number;
};

declare const ui: {
  notifications: { error(text: string): void; warn(text: string): void; info(text: string): void };
  sidebar: { tabGroups: Record<string, string> };
  [tab: string]: unknown;
};

declare const CONFIG: { ui: Record<string, unknown> };

// eslint-disable-next-line @typescript-eslint/no-explicit-any
declare const foundry: any;
