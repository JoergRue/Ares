// Types of the player's web API (see WebApi.md in the repository root).

export interface PlayerInfo { name: string; version: string }
export interface ProjectInfo { title: string; fileName: string }
export interface ElementInfo { id: number; title: string; key: number | null; keyName: string | null }
export interface ModeInfo { title: string; key: number | null; keyName: string | null; elements: ElementInfo[] }
export interface MusicState { id: number | null; title: string; longTitle: string }
export interface TitleInfo { id: number; title: string }
export interface MusicListState { id: number; titles: TitleInfo[] }
export interface VolumeState { overall: number; music: number; sounds: number }
export interface TagInfo { id: number; name: string }
export interface TagCategoryInfo { id: number; name: string; tags: TagInfo[] }
export type TagCombination = 'any' | 'oneOfEachCategory' | 'all';
export interface TagState { active: number[]; combination: TagCombination; fadeTime: number; fadeOnlyOnChange: boolean }
export type FadingMode = 'none' | 'fade' | 'crossFade';
export interface FadingState { mode: FadingMode; time: number }
export interface ImportProgressState { percent: number; info: string }

export interface PlayerState {
  player: PlayerInfo;
  project: ProjectInfo | null;
  modes: ModeInfo[];
  activeMode: string | null;
  activeElements: number[];
  music: MusicState | null;
  musicList: MusicListState | null;
  volume: VolumeState;
  repeat: boolean;
  tagCategories: TagCategoryInfo[];
  tags: TagState;
  musicOnAllSpeakers: boolean;
  previousNextFading: FadingState;
  importProgress: ImportProgressState | null;
  /** Whether GET /api/audio streams the player's output (for the Foundry VTT module). */
  audioStream: boolean;
}

export type VolumeTarget = keyof VolumeState;

export interface PlayerMessage { type: string; text: string }
