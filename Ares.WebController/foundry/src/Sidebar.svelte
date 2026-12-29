<script lang="ts">
  // The Ares tab: the web controller's views, one at a time, plus the audio for the players.
  import { player, dismissMessage } from '../../src/lib/player.svelte';
  import { t } from '../../src/lib/i18n';
  import Icon, { type IconName } from '../../src/lib/Icon.svelte';
  import Control from '../../src/views/Control.svelte';
  import Modes from '../../src/views/Modes.svelte';
  import Music from '../../src/views/Music.svelte';
  import Tags from '../../src/views/Tags.svelte';
  import Project from '../../src/views/Project.svelte';
  import AudioPanel from './AudioPanel.svelte';
  import { audio } from './audio.svelte';
  import { loc, playerUrl } from './settings';
  import { options } from './options.svelte';

  type View = 'control' | 'modes' | 'music' | 'tags' | 'project' | 'audio';
  const tabs: { view: View; label: string; icon: IconName }[] = [
    { view: 'control', label: t('tabControl'), icon: 'home' },
    { view: 'modes', label: t('tabModes'), icon: 'modes' },
    { view: 'music', label: t('tabMusic'), icon: 'music' },
    { view: 'tags', label: t('tabTags'), icon: 'tag' },
    { view: 'project', label: t('tabProject'), icon: 'folder' },
    { view: 'audio', label: loc('Tab.Audio'), icon: 'speaker' },
  ];

  let view = $state<View>('control');
  let shownMode = $state<number | null>(null);
  const data = $derived(player.state);

  // after a while without the player, say what may be wrong
  let waitedLong = $state(false);
  $effect(() => {
    if (player.connected) {
      waitedLong = false;
      return;
    }
    const timer = setTimeout(() => (waitedLong = true), 4000);
    return () => clearTimeout(timer);
  });

  const relayed = $derived(audio.stream === 'playing');
  const statusText = $derived(player.connected ? t('connected') : t('disconnected'));
</script>

<div class="ares-app">
  <header>
    <span class={['status', { online: player.connected }]} role="img"
      aria-label={statusText} data-tooltip={statusText}></span>
    <div class="title">
      <h2>{data?.project?.title ?? (data ? t('noProject') : 'Ares')}</h2>
      {#if data}<span class="player-name">{data.player.name}</span>{/if}
    </div>
    {#if relayed}
      <span class="relay-on" role="img" aria-label={loc('Audio.Relay')} data-tooltip={loc('Audio.Relay')}><Icon name="speaker" size={18} /></span>
    {/if}
  </header>

  <div class="ares-tabs" role="tablist">
    {#each tabs as tab (tab.view)}
      <button type="button" role="tab" class={{ active: view === tab.view }} aria-selected={view === tab.view}
        aria-label={tab.label} data-tooltip={tab.label} onclick={() => (view = tab.view)}>
        <Icon name={tab.icon} size={20} />
      </button>
    {/each}
  </div>

  {#if data?.importProgress}
    <div class="import">
      <span>{t('importing')}: {data.importProgress.info} ({data.importProgress.percent} %)</span>
      <progress max="100" value={data.importProgress.percent}></progress>
    </div>
  {/if}

  <div class="page">
    {#if view === 'audio'}
      <AudioPanel {data} />
    {:else if !data}
      <p class="hint">{t('connecting')}</p>
      {#if waitedLong}
        <p class="hint">{loc('NotReachable', { url: playerUrl(), origin: location.origin })}</p>
      {/if}
    {:else if view === 'control'}
      <Control {data} />
    {:else if view === 'modes'}
      <Modes {data} mode={shownMode} onshow={(index) => (shownMode = index)} showKeys={options.showKeys} />
    {:else if view === 'music'}
      <Music {data} />
    {:else if view === 'tags'}
      <Tags {data} />
    {:else}
      <Project {data} />
    {/if}
  </div>

  {#if data && !player.connected}
    <div class="offline">{t('disconnected')}</div>
  {/if}

  <div class="toasts" aria-live="polite">
    {#each player.toasts as toast (toast.id)}
      <div class="toast {toast.type}">
        <span>{toast.text}</span>
        <button type="button" class="icon" onclick={() => dismissMessage(toast.id)} aria-label={t('close')}><Icon name="clear" size={16} /></button>
      </div>
    {/each}
  </div>
</div>
