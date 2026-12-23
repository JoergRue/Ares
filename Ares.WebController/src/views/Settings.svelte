<script lang="ts">
  import { player } from '../lib/player.svelte';
  import { settings, saveSettings, parseAddress, type MessageLevel, type VolumeKeys } from '../lib/settings.svelte';
  import { discovery, connectTo, disconnectPlayer, startConnection, startSearch } from '../lib/app.svelte';
  import { isApp } from '../lib/platform';
  import { t, type TextKey } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';

  // connection fields take effect with "Apply", the others at once
  let connection = $state(settings.connection);
  let udpPort = $state(settings.udpPort);
  const connectionValid = $derived(connection.trim().toLowerCase() === 'auto' || parseAddress(connection) !== null);
  const portValid = $derived(Number.isInteger(udpPort) && udpPort > 0 && udpPort < 65536);
  const connectionChanged = $derived(connection.trim() !== settings.connection || udpPort !== settings.udpPort);

  function applyConnection() {
    settings.connection = connection.trim().toLowerCase() === 'auto' ? 'auto' : connection.trim();
    settings.udpPort = udpPort;
    saveSettings();
    disconnectPlayer();
    void startConnection();
  }

  const levels: { value: MessageLevel; label: TextKey }[] = [
    { value: 'error', label: 'levelError' },
    { value: 'warning', label: 'levelWarning' },
    { value: 'info', label: 'levelInfo' },
    { value: 'debug', label: 'levelDebug' },
  ];
  const volumeKeys: { value: VolumeKeys; label: TextKey }[] = [
    { value: 'overall', label: 'overall' },
    { value: 'music', label: 'music' },
    { value: 'sounds', label: 'sounds' },
    { value: 'none', label: 'volumeKeysNone' },
  ];

  const auto = $derived(settings.connection === 'auto');
</script>

{#if isApp}
  <section class="card">
    <div class="heading">
      <h2>{t('players')}</h2>
      {#if auto}
        <button class="icon" onclick={startSearch} aria-label={t('searchAgain')} title={t('searchAgain')}><Icon name="refresh" size={20} /></button>
      {/if}
    </div>
    {#if player.active}
      <div class="connected-player">
        <span>{player.connected ? t('connectedTo', player.state?.player.name ?? discovery.current ?? '') : t('connectingTo', discovery.current ?? '')}</span>
        <button onclick={disconnectPlayer}>{t('disconnect')}</button>
      </div>
    {:else}
      <p class="hint">{t('notConnected')}</p>
    {/if}
    {#if auto}
      {#if discovery.players.length === 0}
        <p class="hint">{discovery.searching ? t('searching') : t('noPlayers')}</p>
      {:else}
        <ul class="list">
          {#each discovery.players as found (found.name)}
            <li>
              <button class={{ on: player.active && discovery.current === found.name }} onclick={() => connectTo(found)}>
                <Icon name="speaker" size={20} />
                <span>{found.name}</span>
                <small class="address">{found.host}:{found.port}</small>
              </button>
            </li>
          {/each}
        </ul>
        {#if discovery.searching}<p class="hint">{t('searching')}</p>{/if}
      {/if}
    {/if}
  </section>

  <section class="card">
    <h2>{t('connection')}</h2>
    <label class="field">
      <span>{t('connection')}</span>
      <input type="text" autocapitalize="off" autocomplete="off" spellcheck="false" bind:value={connection}
        aria-invalid={!connectionValid} />
    </label>
    <p class="hint small">{t('connectionHint')}</p>
    <label class="field">
      <span>{t('udpPort')}</span>
      <input type="number" min="1" max="65535" inputmode="numeric" bind:value={udpPort} aria-invalid={!portValid}
        disabled={connection.trim().toLowerCase() !== 'auto'} />
    </label>
    <button class="primary" disabled={!connectionValid || !portValid || (!connectionChanged && player.active)}
      onclick={applyConnection}>{player.active ? t('apply') : t('connect')}</button>
  </section>
{/if}

<section class="card">
  <h2>{t('general')}</h2>
  {#if isApp}
    <label class="field">
      <span>{t('volumeKeys')}</span>
      <select bind:value={settings.volumeKeys} onchange={saveSettings}>
        {#each volumeKeys as k (k.value)}
          <option value={k.value}>{t(k.label)}</option>
        {/each}
      </select>
    </label>
  {/if}
  <label class="field">
    <span>{t('messageLevel')}</span>
    <select bind:value={settings.messageLevel} onchange={saveSettings}>
      {#each levels as level (level.value)}
        <option value={level.value}>{t(level.label)}</option>
      {/each}
    </select>
  </label>
</section>

<section class="card">
  <h2>{t('about')}</h2>
  <p class="about">{t('aboutText', __ARES_VERSION__)}</p>
</section>
