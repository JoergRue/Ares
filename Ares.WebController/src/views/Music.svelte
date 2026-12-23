<script lang="ts">
  import type { PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';

  let { data }: { data: PlayerState } = $props();
</script>

<section class="card now">
  <p class="music-title">{data.music?.longTitle || data.music?.title || t('nothingPlaying')}</p>
  <div class="transport small">
    <button onclick={api.previous} aria-label={t('previous')} title={t('previous')}><Icon name="previous" /></button>
    <button class="danger" onclick={api.stop} aria-label={t('stop')} title={t('stop')}><Icon name="stop" /></button>
    <button onclick={api.next} aria-label={t('next')} title={t('next')}><Icon name="next" /></button>
    <button class={{ on: data.repeat }} aria-pressed={data.repeat} onclick={() => api.setRepeat(!data.repeat)}
      aria-label={t('repeat')} title={t('repeat')}><Icon name="repeat" /></button>
  </div>
</section>

{#if !data.musicList || data.musicList.titles.length === 0}
  <p class="hint">{t('noMusicList')}</p>
{:else}
  <ul class="list">
    {#each data.musicList.titles as title (title.id)}
      <li>
        <button class={{ on: data.music?.id === title.id }} aria-current={data.music?.id === title.id ? 'true' : undefined}
          onclick={() => api.playMusic(title.id)}>
          <Icon name={data.music?.id === title.id ? 'music' : 'play'} size={20} />
          <span>{title.title}</span>
        </button>
      </li>
    {/each}
  </ul>
{/if}
