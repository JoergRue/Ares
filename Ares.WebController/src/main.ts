import { mount } from 'svelte';
import './app.css';
import App from './App.svelte';
import { connect, showMessage } from './lib/player.svelte';
import { CommandError, onCommandError } from './lib/api';
import { language, t } from './lib/i18n';
import { isApp } from './lib/platform';
import { initApp } from './lib/app.svelte';

onCommandError((error) => {
  const text = error instanceof CommandError ? t('commandFailed', error.status) : t('notReachable');
  showMessage({ type: 'error', text });
});

document.documentElement.lang = language();

// the browser talks to the player that served the page; the app finds one first
if (isApp) initApp();
else connect();

export default mount(App, { target: document.getElementById('app')! });
