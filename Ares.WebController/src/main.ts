import { mount } from 'svelte';
import './app.css';
import App from './App.svelte';
import { connect, showMessage } from './lib/player.svelte';
import { CommandError, onCommandError } from './lib/api';
import { t } from './lib/i18n';

onCommandError((error) => {
  const text = error instanceof CommandError ? t('commandFailed', error.status) : t('notReachable');
  showMessage({ type: 'error', text });
});

connect();

export default mount(App, { target: document.getElementById('app')! });
