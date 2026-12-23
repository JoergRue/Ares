<script lang="ts">
  import type { PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';

  let { data }: { data: PlayerState } = $props();

  // The mode the user looks at: the active one, or the one they tapped while it switches
  let chosen = $state<string | null>(null);
  const shown = $derived(
    data.modes.find((m) => m.title === (chosen ?? data.activeMode)) ?? data.modes[0] ?? null,
  );

  $effect(() => {
    // the player has switched (or the project changed): follow it
    void data.activeMode;
    chosen = null;
  });

  function selectMode(title: string) {
    chosen = title;
    api.setMode(title);
  }
</script>

{#if data.modes.length === 0}
  <p class="hint">{t('noModes')}</p>
{:else}
  <div class="chips" role="tablist">
    {#each data.modes as mode (mode.title)}
      <button role="tab" class={["chip", { on: mode.title === data.activeMode, shown: mode.title === shown?.title }]}
        aria-selected={mode.title === shown?.title} onclick={() => selectMode(mode.title)}>
        {mode.title}
        {#if mode.keyName}<kbd>{mode.keyName}</kbd>{/if}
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
          {#if element.keyName}<kbd>{element.keyName}</kbd>{/if}
        </button>
      {/each}
    </div>
  {/if}
{/if}
