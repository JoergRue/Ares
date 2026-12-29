<script lang="ts">
  import type { PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';

  // mode: the index of the mode page (from swiping or a tapped chip); null shows the active mode.
  // onshow: shows the mode page with the given index (the web controller: through the address)
  // showKeys: whether the keys of modes and elements are shown
  let { data, mode = null, onshow = (index: number) => (location.hash = `#/modes/${index}`), showKeys = true }:
    { data: PlayerState; mode?: number | null; onshow?: (index: number) => void; showKeys?: boolean } = $props();

  const shownIndex = $derived(
    data.modes.length === 0 ? -1
      : mode !== null ? Math.min(mode, data.modes.length - 1)
      : Math.max(0, data.modes.findIndex((m) => m.title === data.activeMode)),
  );
  const shown = $derived(shownIndex >= 0 ? data.modes[shownIndex] : null);

  function selectMode(index: number) {
    api.setMode(data.modes[index].title);
    onshow(index);
  }
</script>

{#if data.modes.length === 0}
  <p class="hint">{t('noModes')}</p>
{:else}
  <div class="chips" role="tablist">
    {#each data.modes as m, i (m.title)}
      <button role="tab" class={["chip", { on: m.title === data.activeMode, shown: i === shownIndex }]}
        aria-selected={i === shownIndex} onclick={() => selectMode(i)}>
        {m.title}
        {#if showKeys && m.keyName}<kbd>{m.keyName}</kbd>{/if}
      </button>
    {/each}
  </div>

  {#if shown && shown.elements.length === 0}
    <p class="hint">{t('noElements')}</p>
  {:else if shown}
    <div class="elements">
      {#each shown.elements as element (element.id)}
        <button class={["element", { on: data.activeElements.includes(element.id) }]}
          aria-pressed={data.activeElements.includes(element.id)} onclick={() => api.switchElement(element.id)}>
          <span>{element.title}</span>
          {#if showKeys && element.keyName}<kbd>{element.keyName}</kbd>{/if}
        </button>
      {/each}
    </div>
  {/if}
{/if}
