<script lang="ts">
  import type { FadingMode, PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';

  let { data }: { data: PlayerState } = $props();

  let files = $state<string[] | null>(null);

  async function refresh() {
    files = await api.getProjects();
  }

  $effect(() => {
    // the list depends on the folder of the current project
    void data.project?.fileName;
    refresh();
  });

  function open(fileName: string) {
    if (fileName === data.project?.fileName || confirm(t('confirmOpen', fileName))) {
      api.openProject(fileName);
    }
  }

  const fadingModes: { value: FadingMode; label: Parameters<typeof t>[0] }[] = [
    { value: 'none', label: 'fadingNone' },
    { value: 'fade', label: 'fadingFade' },
    { value: 'crossFade', label: 'fadingCrossFade' },
  ];

  function setFadingTime(e: Event & { currentTarget: HTMLInputElement }) {
    const time = Math.max(0, Math.round(Number(e.currentTarget.value) || 0));
    api.setPreviousNextFading(data.previousNextFading.mode, time);
  }
</script>

<section class="card">
  <div class="heading">
    <h2>{t('projects')}</h2>
    <button class="icon" onclick={refresh} aria-label={t('refresh')} title={t('refresh')}><Icon name="refresh" size={20} /></button>
  </div>
  {#if files && files.length === 0}
    <p class="hint">{t('noProjects')}</p>
  {:else if files}
    <ul class="list">
      {#each files as file (file)}
        <li>
          <button class={{ on: file === data.project?.fileName }} aria-current={file === data.project?.fileName ? 'true' : undefined}
            onclick={() => open(file)}>
            <Icon name="folder" size={20} />
            <span>{file}</span>
          </button>
        </li>
      {/each}
    </ul>
  {/if}
</section>

<section class="card">
  <h2>{t('playback')}</h2>
  <label class="check">
    <input type="checkbox" checked={data.musicOnAllSpeakers}
      onchange={(e) => api.setMusicOnAllSpeakers(e.currentTarget.checked)} />
    <span>{t('musicOnAllSpeakers')}</span>
  </label>
  <label class="field">
    <span>{t('previousNextFading')}</span>
    <select value={data.previousNextFading.mode}
      onchange={(e) => api.setPreviousNextFading(e.currentTarget.value as FadingMode, data.previousNextFading.time)}>
      {#each fadingModes as m (m.value)}
        <option value={m.value}>{t(m.label)}</option>
      {/each}
    </select>
  </label>
  <label class="field">
    <span>{t('fadingTime')}</span>
    <input type="number" min="0" step="100" inputmode="numeric" value={data.previousNextFading.time}
      disabled={data.previousNextFading.mode === 'none'} onchange={setFadingTime} />
  </label>
</section>

<p class="footer">Ares {data.player.version} · {data.player.name}</p>
