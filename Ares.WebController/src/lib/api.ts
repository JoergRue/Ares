// Commands to the player. All requests use relative URLs, so the app works
// wherever the player serves it.
import type { FadingMode, TagCombination, VolumeTarget } from './types';

export class CommandError extends Error {
  constructor(public readonly status: number) {
    super(`HTTP ${status}`);
  }
}

let errorHandler: (error: unknown) => void = () => {};

/** Called with every error of a command (network error or HTTP status). */
export function onCommandError(handler: (error: unknown) => void): void {
  errorHandler = handler;
}

async function send(method: string, path: string, body?: unknown): Promise<void> {
  try {
    const response = await fetch(`api/${path}`, {
      method,
      headers: body !== undefined ? { 'Content-Type': 'application/json' } : undefined,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
    if (!response.ok) throw new CommandError(response.status);
  } catch (e) {
    errorHandler(e);
  }
}

export const api = {
  pressKey: (key: number) => send('POST', `keys/${key}`),
  stop: () => send('POST', 'stop'),
  previous: () => send('POST', 'previous'),
  next: () => send('POST', 'next'),
  setRepeat: (value: boolean) => send('PUT', 'repeat', { value }),
  setVolume: (target: VolumeTarget, value: number) => send('PUT', `volume/${target}`, { value }),
  setMode: (title: string) => send('PUT', 'activeMode', { value: title }),
  switchElement: (id: number) => send('POST', `elements/${id}/switch`),
  playMusic: (id: number) => send('POST', `music/${id}/play`),
  setTag: (id: number, value: boolean) => send('PUT', `tags/${id}`, { value }),
  clearTags: () => send('DELETE', 'tags'),
  setTagCombination: (value: TagCombination) => send('PUT', 'tags/combination', { value }),
  setTagFading: (time: number, onlyOnChange: boolean) => send('PUT', 'tags/fading', { time, onlyOnChange }),
  setMusicOnAllSpeakers: (value: boolean) => send('PUT', 'musicOnAllSpeakers', { value }),
  setPreviousNextFading: (mode: FadingMode, time: number) => send('PUT', 'previousNextFading', { mode, time }),
  openProject: (fileName: string) => send('PUT', 'project', { value: fileName }),

  async getProjects(): Promise<string[]> {
    try {
      const response = await fetch('api/projects');
      if (!response.ok) throw new CommandError(response.status);
      const list = (await response.json()) as { files: string[] };
      return list.files;
    } catch (e) {
      errorHandler(e);
      return [];
    }
  },
};
