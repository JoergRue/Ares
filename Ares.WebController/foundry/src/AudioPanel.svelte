<script lang="ts">
  // The player's audio for the other users: the player's audio stream setting and the connections.
  import type { PlayerState } from '../../src/lib/types';
  import { api } from '../../src/lib/api';
  import { audio, type StreamState } from './audio.svelte';
  import { loc, relayEnabled } from './settings';

  let { data }: { data: PlayerState | null } = $props();

  const streamTexts: Record<StreamState, string> = {
    off: 'Audio.Off', waiting: 'Audio.Waiting', connecting: 'Audio.Connecting', playing: 'Audio.Playing', stalled: 'Audio.Stalled',
  };

  const listeners = $derived(Object.entries(audio.peers).map(([id, state]) => ({
    id, name: game.users.get(id)?.name ?? id, state,
  })));

  function openSettings() {
    new foundry.applications.settings.SettingsConfig().render({ force: true });
  }
</script>

<section class="card">
  <h2>{loc('Audio.Heading')}</h2>
  <label class="check">
    <input type="checkbox" checked={data?.audioStream ?? false} disabled={!data}
      onchange={(e) => api.setAudioStream(e.currentTarget.checked)} />
    <span>{loc('Audio.Offer')}</span>
  </label>
  <p class="hint small">{loc('Audio.OfferHint')}</p>
  {#if !relayEnabled()}
    <p class="hint small">{loc('Audio.RelayOff')}</p>
  {/if}
  <dl>
    <dt>{loc('Audio.StreamState')}</dt>
    <dd>{loc(streamTexts[audio.stream])}</dd>
  </dl>
</section>

{#if audio.stream !== 'off'}
  <section class="card">
    <h2>{loc('Audio.Listeners')}</h2>
    {#if listeners.length === 0}
      <p class="hint small">{loc('Audio.NoListeners')}</p>
    {:else}
      <dl>
        {#each listeners as listener (listener.id)}
          <dt>{listener.name}</dt>
          <dd>{loc(`Audio.PeerState.${listener.state}`)}</dd>
        {/each}
      </dl>
    {/if}
  </section>
{/if}

<button type="button" class="wide" onclick={openSettings}>{loc('OpenSettings')}</button>
