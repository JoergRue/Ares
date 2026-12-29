// Ares module for Foundry VTT: a sidebar tab that controls the Ares player (its web API) and the
// player's audio for all users (see audio.svelte.ts).
import './ares.css';
import { connect } from '../../src/lib/player.svelte';
import { CommandError, onCommandError } from '../../src/lib/api';
import { setLanguage } from '../../src/lib/i18n';
import { registerSettings, playerUrl, loc, MODULE_ID } from './settings';
import { applyPinned, registerSidebarTab } from './tab';
import { audio, receivedLevel, startAudio, streamLag, updateAudio } from './audio.svelte';

Hooks.once('init', () => {
  registerSidebarTab();
});

Hooks.once('setup', () => {
  // the sidebar renders before the ready hook
  setLanguage(game.i18n.lang);
  registerSettings(() => {
    if (game.user.isGM) connect(playerUrl());
  }, () => updateAudio(), () => applyPinned());
});

Hooks.once('ready', () => {
  onCommandError((error) => {
    ui.notifications.error(error instanceof CommandError
      ? loc('CommandFailed', { status: error.status })
      : loc('PlayerUnreachable'));
  });
  // game masters control the player; everyone may get its audio
  if (game.user.isGM) connect(playerUrl());
  startAudio();
  const module = game.modules.get(MODULE_ID);
  if (module) module.api = { audio, receivedLevel, streamLag };
});
