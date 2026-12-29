<script lang="ts">
  import { player, dismissMessage } from './lib/player.svelte';
  import { t, type TextKey } from './lib/i18n';
  import Icon, { type IconName } from './lib/Icon.svelte';
  import Control from './views/Control.svelte';
  import Modes from './views/Modes.svelte';
  import Music from './views/Music.svelte';
  import Tags from './views/Tags.svelte';
  import Project from './views/Project.svelte';
  import Settings from './views/Settings.svelte';
  import AboutDialog from './lib/AboutDialog.svelte';
  import { isApp, openExternal, PRIVACY_URL } from './lib/platform';
  import { fly } from 'svelte/transition';
  import { swipe } from './lib/swipe';

  type View = 'control' | 'modes' | 'music' | 'tags' | 'project' | 'settings';
  const tabs: { view: View; label: TextKey; icon: IconName }[] = [
    { view: 'control', label: 'tabControl', icon: 'home' },
    { view: 'modes', label: 'tabModes', icon: 'modes' },
    { view: 'music', label: 'tabMusic', icon: 'music' },
    { view: 'tags', label: 'tabTags', icon: 'tag' },
    { view: 'project', label: 'tabProject', icon: 'folder' },
  ];

  interface Route { view: View; mode: number | null }

  function routeFromHash(): Route {
    const [name, index] = location.hash.replace(/^#\/?/, '').split('/');
    if (name === 'settings') return { view: 'settings', mode: null };
    if (!tabs.some((tab) => tab.view === name)) return { view: 'control', mode: null };
    const mode = name === 'modes' && /^\d+$/.test(index ?? '') ? Number(index) : null;
    return { view: name as View, mode };
  }

  let route = $state<Route>(routeFromHash());
  // direction of the last page change, for the slide animation
  let slide = $state(0);

  $effect(() => {
    const update = () => (route = routeFromHash());
    window.addEventListener('hashchange', update);
    return () => window.removeEventListener('hashchange', update);
  });

  // in the app, choosing a player comes first
  const view = $derived<View>(isApp && !player.active ? 'settings' : route.view);

  const data = $derived(player.state);

  /** The pages that swiping goes through: player, one page per mode, music, tags, project. */
  const pages = $derived([
    '#/control',
    ...(data?.modes ?? []).map((_, i) => `#/modes/${i}`),
    '#/music',
    '#/tags',
    '#/project',
  ]);

  function currentPage(): number {
    if (route.view !== 'modes') return pages.indexOf(`#/${route.view}`);
    if (!data || data.modes.length === 0) return pages.indexOf('#/control');
    const index = route.mode ?? Math.max(0, data.modes.findIndex((m) => m.title === data.activeMode));
    return pages.indexOf(`#/modes/${Math.min(index, data.modes.length - 1)}`);
  }

  function onSwipe(direction: 'left' | 'right') {
    if (!data || view === 'settings') return;
    const step = direction === 'left' ? 1 : -1;
    slide = step;
    location.hash = pages[(currentPage() + step + pages.length) % pages.length];
  }

  function pageKey(): string {
    return view === 'modes' ? `modes/${currentPage()}` : view;
  }

  let menu: HTMLElement;
  let about: AboutDialog;

  function menuAction(action: () => void) {
    menu.hidePopover();
    action();
  }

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
  <button class={["icon menu-button", { active: view === 'settings' }]} popovertarget="main-menu"
    aria-haspopup="menu" aria-label={t('menu')} title={t('menu')}>
    <Icon name="more" size={22} />
  </button>
</header>

<div id="main-menu" class="menu" popover="auto" role="menu" bind:this={menu}>
  <button role="menuitem" onclick={() => menuAction(() => (location.hash = '#/settings'))}>
    <Icon name="settings" size={20} /><span>{t('settings')}</span>
  </button>
  {#if isApp}
    <button role="menuitem" onclick={() => menuAction(() => openExternal(PRIVACY_URL))}>
      <Icon name="privacy" size={20} /><span>{t('privacyPolicy')}</span>
    </button>
  {/if}
  <button role="menuitem" onclick={() => menuAction(() => about.open())}>
    <Icon name="info" size={20} /><span>{t('about')}</span>
  </button>
</div>

<AboutDialog bind:this={about} />

{#if data?.importProgress}
  <div class="import">
    <span>{t('importing')}: {data.importProgress.info} ({data.importProgress.percent} %)</span>
    <progress max="100" value={data.importProgress.percent}></progress>
  </div>
{/if}

<main {@attach swipe(onSwipe)}>
  {#if view === 'settings'}
    <div class="page"><Settings /></div>
  {:else if !data}
    <p class="hint centered">{t('connecting')}</p>
  {:else}
    {#key pageKey()}
      <div class="page" in:fly={{ x: slide * 60, duration: slide ? 180 : 0 }} onintroend={() => (slide = 0)}>
        {#if view === 'control'}
          <Control {data} />
        {:else if view === 'modes'}
          <Modes {data} mode={route.mode} />
        {:else if view === 'music'}
          <Music {data} />
        {:else if view === 'tags'}
          <Tags {data} />
        {:else}
          <Project {data} />
        {/if}
      </div>
    {/key}
  {/if}
</main>

{#if data && player.active && !player.connected}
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
