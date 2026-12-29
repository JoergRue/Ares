// Differences between the browser (page served by the player) and the Android app (Capacitor).
import { Capacitor, registerPlugin, type PluginListenerHandle } from '@capacitor/core';

/** True in the Android app: the page is bundled, the player is found or entered by the user. */
export const isApp = Capacitor.isNativePlatform();

/** A player announced through mDNS (_ares-web._tcp) or the UDP broadcast. */
export interface FoundPlayer { name: string; host: string; port: number }

/** The app's own Kotlin plugin (AresNativePlugin.kt). */
interface AresNativePlugin {
  /** Android 17 asks the user before an app may reach the local network. */
  requestLocalNetwork(): Promise<{ granted: boolean }>;
  /** Starts looking for players; each one found is reported as a playerFound event. */
  startDiscovery(options: { udpPort: number }): Promise<void>;
  stopDiscovery(): Promise<void>;
  /** While enabled, the hardware volume keys are reported as volumeKey events instead of changing the phone's volume. */
  setVolumeKeys(options: { enabled: boolean }): Promise<void>;
  getAppInfo(): Promise<{ version: string }>;
  /** Opens a web page in the phone's browser. */
  openUrl(options: { url: string }): Promise<void>;
  addListener(event: 'playerFound', listener: (player: FoundPlayer) => void): Promise<PluginListenerHandle>;
  addListener(event: 'volumeKey', listener: (key: { direction: 'up' | 'down' }) => void): Promise<PluginListenerHandle>;
}

export const AresNative = registerPlugin<AresNativePlugin>('AresNative');

/** The app's privacy policy (docs/datenschutz.md on GitHub Pages). */
export const PRIVACY_URL = 'https://joergrue.github.io/Ares/datenschutz.html';

/** Opens a web page outside the controller: the phone's browser in the app, a new tab in the browser. */
export function openExternal(url: string) {
  if (isApp) void AresNative.openUrl({ url });
  else window.open(url, '_blank', 'noopener');
}
