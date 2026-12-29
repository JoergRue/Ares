// The "Ares" tab of Foundry's sidebar (only for game masters). It can also be popped out
// (right click on the tab button), like Foundry's own tabs.
import { mount, unmount } from 'svelte';
import Sidebar from './Sidebar.svelte';
import { pinned } from './settings';

export const TAB_NAME = 'ares';

/** Called in the init hook, before Foundry creates its user interface. */
export function registerSidebarTab(): void {
  const { AbstractSidebarTab, Sidebar: FoundrySidebar } = foundry.applications.sidebar;

  class AresSidebarTab extends AbstractSidebarTab {
    static tabName = TAB_NAME;

    static DEFAULT_OPTIONS = {
      classes: ['ares-sidebar-tab'],
      window: { title: 'ARES.Title', icon: false },
    };

    #component: ReturnType<typeof mount> | null = null;

    _canRender(options: unknown) {
      if (!game.user.isGM) return false;
      return super._canRender(options);
    }

    async _renderHTML() {
      return null;
    }

    /** The Svelte app renders itself; Foundry only provides the element. */
    _replaceHTML(_result: unknown, content: HTMLElement) {
      this.#component ??= mount(Sidebar, { target: content });
    }

    _onRender(context: unknown, options: unknown) {
      super._onRender(context, options);
      applyPinned();
    }

    _onClose(options: unknown) {
      if (this.#component) void unmount(this.#component);
      this.#component = null;
      super._onClose(options);
    }
  }

  CONFIG.ui[TAB_NAME] = AresSidebarTab;
  // the tab goes before Foundry's settings tab
  const tabs = Object.entries(FoundrySidebar.TABS as Record<string, unknown>);
  const index = tabs.findIndex(([name]) => name === 'settings');
  tabs.splice(index >= 0 ? index : tabs.length, 0,
    [TAB_NAME, { tooltip: 'ARES.TabTooltip', icon: 'ares-helmet-icon', gmOnly: true }]);
  FoundrySidebar.TABS = Object.fromEntries(tabs);
}

/**
 * Shows the tab in the sidebar also while another tab is active, below it (setting "pinned").
 * Foundry hides inactive tabs; the class ares-pinned keeps this one visible.
 */
export function applyPinned(): void {
  const tab = ui[TAB_NAME] as { element?: HTMLElement } | undefined;
  tab?.element?.classList.toggle('ares-pinned', pinned());
}
