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
  addListener(event: 'playerFound', listener: (player: FoundPlayer) => void): Promise<PluginListenerHandle>;
  addListener(event: 'volumeKey', listener: (key: { direction: 'up' | 'down' }) => void): Promise<PluginListenerHandle>;
}

export const AresNative = registerPlugin<AresNativePlugin>('AresNative');
