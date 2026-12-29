<script lang="ts">
  import type { PlayerState, TagCombination } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';

  let { data }: { data: PlayerState } = $props();

  const combinations: { value: TagCombination; label: Parameters<typeof t>[0] }[] = [
    { value: 'any', label: 'combinationAny' },
    { value: 'oneOfEachCategory', label: 'combinationOneOfEach' },
    { value: 'all', label: 'combinationAll' },
  ];

  const isActive = (id: number) => data.tags.active.includes(id);

  function setFadeTime(e: Event & { currentTarget: HTMLInputElement }) {
    const time = Math.max(0, Math.round(Number(e.currentTarget.value) || 0));
    api.setTagFading(time, data.tags.fadeOnlyOnChange);
  }
</script>

{#if data.tagCategories.length === 0}
  <p class="hint">{t('noTags')}</p>
{:else}
  {#each data.tagCategories as category (category.id)}
    <section class="card">
      <h2>{category.name}</h2>
      <div class="chips">
        {#each category.tags as tag (tag.id)}
          <button class={["chip", { on: isActive(tag.id) }]} aria-pressed={isActive(tag.id)}
            onclick={() => api.setTag(tag.id, !isActive(tag.id))}>{tag.name}</button>
        {/each}
      </div>
    </section>
  {/each}

  <section class="card">
    <button class="wide" onclick={api.clearTags} disabled={data.tags.active.length === 0}>
      <Icon name="clear" size={20} /> {t('clearTags')}
    </button>
    <label class="field">
      <span>{t('combination')}</span>
      <select value={data.tags.combination}
        onchange={(e) => api.setTagCombination(e.currentTarget.value as TagCombination)}>
        {#each combinations as c (c.value)}
          <option value={c.value}>{t(c.label)}</option>
        {/each}
      </select>
    </label>
    <label class="field">
      <span>{t('tagFadeTime')}</span>
      <input type="number" min="0" step="100" inputmode="numeric" value={data.tags.fadeTime} onchange={setFadeTime} />
    </label>
    <label class="check">
      <input type="checkbox" checked={data.tags.fadeOnlyOnChange}
        onchange={(e) => api.setTagFading(data.tags.fadeTime, e.currentTarget.checked)} />
      <span>{t('fadeOnlyOnChange')}</span>
    </label>
  </section>
{/if}
