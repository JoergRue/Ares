import type { CapacitorConfig } from '@capacitor/cli';

// The Android app (step 6) bundles the built web controller and talks to the player over HTTP.
// The id is the old Java app's package name, so the app replaces it as an update.
const config: CapacitorConfig = {
  appId: 'ares.controller.android',
  appName: 'Ares Controller',
  webDir: 'dist',
  server: {
    // the player serves plain HTTP in the LAN: a page from https://localhost could not call it
    androidScheme: 'http',
    cleartext: true,
  },
};

export default config;
