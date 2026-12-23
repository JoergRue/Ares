<script lang="ts">
  import { t } from './i18n';
  import { isApp, openExternal, PRIVACY_URL } from './platform';

  let dialog: HTMLDialogElement;

  export function open() {
    dialog.showModal();
  }

  function close() {
    dialog.close();
  }

  // a tap on the backdrop (outside the dialog's box) closes it
  function onclick(event: MouseEvent) {
    if (event.target === dialog) close();
  }
</script>

<dialog bind:this={dialog} class="about-dialog" {onclick} aria-labelledby="about-title">
  <div class="content">
    <img src="./favicon.svg" alt="" width="56" height="56" />
    <h2 id="about-title">Ares Controller</h2>
    <p class="version">{t('aboutVersion', __ARES_VERSION__)}</p>
    <p>{t('aboutText')}</p>
    <p class="hint small">{t('aboutLicence')}</p>
    {#if isApp}
      <button class="link" onclick={() => openExternal(PRIVACY_URL)}>{t('privacyPolicy')}</button>
    {/if}
    <button class="primary" onclick={close}>{t('close')}</button>
  </div>
</dialog>
