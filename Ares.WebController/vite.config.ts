import { defineConfig } from 'vite';
import { svelte } from '@sveltejs/vite-plugin-svelte';

// The player serves the built app from its folder "WebController".
// "npm run dev" forwards the API to a player on this machine (ARES_PLAYER overrides it).
export default defineConfig({
  base: './',
  plugins: [svelte()],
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
