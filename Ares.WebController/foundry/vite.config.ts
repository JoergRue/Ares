// Builds the Foundry VTT module into foundry/dist (the module's folder: module.json,
// scripts/ares.js, styles/ares.css, lang/). It reuses the web controller's views and API client.
import { defineConfig, type Plugin } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const props = readFileSync(new URL('../../Directory.Build.props', import.meta.url), 'utf8');
const version = /<Version>([^<]+)<\/Version>/.exec(props)?.[1] ?? '0.0.0';

/** Adds module.json (with the version and the download address of its release), the texts and the licence. */
function moduleFiles(): Plugin {
  return {
    name: 'ares-foundry-module-files',
    generateBundle() {
      const manifest = JSON.parse(readFileSync(new URL('./module.json', import.meta.url), 'utf8'));
      manifest.version = version;
      manifest.download = manifest.download.replace('{version}', version);
      this.emitFile({ type: 'asset', fileName: 'module.json', source: JSON.stringify(manifest, null, 2) + '\n' });
      for (const lang of ['en', 'de']) {
        this.emitFile({ type: 'asset', fileName: `lang/${lang}.json`, source: readFileSync(new URL(`./lang/${lang}.json`, import.meta.url)) });
      }
      this.emitFile({ type: 'asset', fileName: 'LICENSE.txt', source: readFileSync(new URL('../../LICENSE.txt', import.meta.url)) });
    },
  };
}

export default defineConfig({
  // fileURLToPath, not URL.pathname: on Windows the pathname is "/C:/..."
  root: fileURLToPath(new URL('.', import.meta.url)),
  plugins: [svelte({ preprocess: vitePreprocess() }), moduleFiles()],
  define: {
    __ARES_VERSION__: JSON.stringify(version),
    'process.env.NODE_ENV': JSON.stringify('production'),
  },
  resolve: {
    // the views come from ../src: one Svelte runtime for all
    dedupe: ['svelte'],
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
    cssCodeSplit: false,
    lib: {
      entry: 'src/main.ts',
      formats: ['es'],
      fileName: () => 'scripts/ares.js',
      cssFileName: 'styles/ares',
    },
  },
});
