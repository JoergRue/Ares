import { defineConfig } from 'vite';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import { readFileSync } from 'node:fs';

// One version for players, web controller and app: the one in Directory.Build.props
const props = readFileSync(new URL('../Directory.Build.props', import.meta.url), 'utf8');
const version = /<Version>([^<]+)<\/Version>/.exec(props)?.[1] ?? '0.0.0';

// The player serves the built app from its folder "WebController".
// "npm run dev" forwards the API to a player on this machine (ARES_PLAYER overrides it).
export default defineConfig({
  base: './',
  plugins: [svelte()],
  define: {
    __ARES_VERSION__: JSON.stringify(version),
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
  },
  server: {
    proxy: {
      '/api': process.env.ARES_PLAYER ?? 'http://localhost:11113',
    },
  },
});
