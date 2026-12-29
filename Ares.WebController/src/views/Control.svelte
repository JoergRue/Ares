<script lang="ts">
  import type { PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';
  import VolumeSlider from '../lib/VolumeSlider.svelte';

  let { data }: { data: PlayerState } = $props();

  const activeTitles = $derived(
    data.modes.flatMap((m) => m.elements).filter((e) => data.activeElements.includes(e.id)).map((e) => e.title),
  );
</script>

<section class="card">
  <h2>{t('nowPlaying')}</h2>
  <p class="music-title">{data.music?.longTitle || data.music?.title || t('nothingPlaying')}</p>
  <div class="transport">
    <button onclick={api.previous} aria-label={t('previous')} title={t('previous')}><Icon name="previous" size={32} /></button>
    <button class="danger" onclick={api.stop} aria-label={t('stop')} title={t('stop')}><Icon name="stop" size={32} /></button>
    <button onclick={api.next} aria-label={t('next')} title={t('next')}><Icon name="next" size={32} /></button>
    <button class={{ on: data.repeat }} aria-pressed={data.repeat} onclick={() => api.setRepeat(!data.repeat)}
      aria-label={t('repeat')} title={t('repeat')}><Icon name="repeat" size={32} /></button>
  </div>
</section>

<section class="card">
  <h2>{t('volume')}</h2>
  <VolumeSlider label={t('overall')} value={data.volume.overall} onchange={(v) => api.setVolume('overall', v)} />
  <VolumeSlider label={t('music')} value={data.volume.music} onchange={(v) => api.setVolume('music', v)} />
  <VolumeSlider label={t('sounds')} value={data.volume.sounds} onchange={(v) => api.setVolume('sounds', v)} />
</section>

<section class="card">
  <dl>
    <dt>{t('mode')}</dt>
    <dd>{data.activeMode ?? t('none')}</dd>
    <dt>{t('activeElements')}</dt>
    <dd>{activeTitles.length > 0 ? activeTitles.join(', ') : t('none')}</dd>
  </dl>
</section>
