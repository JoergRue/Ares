<script lang="ts">
  import { player, dismissMessage } from './lib/player.svelte';
  import { t, type TextKey } from './lib/i18n';
  import Icon, { type IconName } from './lib/Icon.svelte';
  import Control from './views/Control.svelte';
  import Modes from './views/Modes.svelte';
  import Music from './views/Music.svelte';
  import Tags from './views/Tags.svelte';
  import Project from './views/Project.svelte';

  type View = 'control' | 'modes' | 'music' | 'tags' | 'project';
  const tabs: { view: View; label: TextKey; icon: IconName }[] = [
    { view: 'control', label: 'tabControl', icon: 'home' },
    { view: 'modes', label: 'tabModes', icon: 'modes' },
    { view: 'music', label: 'tabMusic', icon: 'music' },
    { view: 'tags', label: 'tabTags', icon: 'tag' },
    { view: 'project', label: 'tabProject', icon: 'folder' },
  ];

  function viewFromHash(): View {
    const name = location.hash.replace(/^#\/?/, '');
    return tabs.some((tab) => tab.view === name) ? (name as View) : 'control';
  }

  let view = $state<View>(viewFromHash());

  $effect(() => {
    const update = () => (view = viewFromHash());
    window.addEventListener('hashchange', update);
    return () => window.removeEventListener('hashchange', update);
  });

  const data = $derived(player.state);

  $effect(() => {
    document.title = data?.project ? `${data.project.title} – Ares` : 'Ares';
  });
</script>

<header>
  <div class="title">
    <h1>{data?.project?.title ?? (data ? t('noProject') : 'Ares')}</h1>
    {#if data}<span class="player-name">{data.player.name}</span>{/if}
  </div>
  <span class={["status", { online: player.connected }]} role="img"
    aria-label={player.connected ? t('connected') : t('disconnected')} title={player.connected ? t('connected') : t('disconnected')}></span>
</header>

{#if data?.importProgress}
  <div class="import">
    <span>{t('importing')}: {data.importProgress.info} ({data.importProgress.percent} %)</span>
    <progress max="100" value={data.importProgress.percent}></progress>
  </div>
{/if}

<main>
  {#if !data}
    <p class="hint centered">{t('connecting')}</p>
  {:else if view === 'control'}
    <Control {data} />
  {:else if view === 'modes'}
    <Modes {data} />
  {:else if view === 'music'}
    <Music {data} />
  {:else if view === 'tags'}
    <Tags {data} />
  {:else}
    <Project {data} />
  {/if}
</main>

{#if data && !player.connected}
  <div class="offline">{t('disconnected')}</div>
{/if}

<div class="toasts" aria-live="polite">
  {#each player.toasts as toast (toast.id)}
    <div class="toast {toast.type}">
      <span>{toast.text}</span>
      <button class="icon" onclick={() => dismissMessage(toast.id)} aria-label={t('close')}><Icon name="clear" size={18} /></button>
    </div>
  {/each}
</div>

<nav>
  {#each tabs as tab (tab.view)}
    <a href="#/{tab.view}" class={{ active: view === tab.view }} aria-current={view === tab.view ? 'page' : undefined}>
      <Icon name={tab.icon} />
      <span>{t(tab.label)}</span>
    </a>
  {/each}
</nav>
