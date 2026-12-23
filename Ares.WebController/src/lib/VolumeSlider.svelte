<script lang="ts">
  // Slider that sends its value while it is moved (at most every 150 ms) and follows
  // the player's value otherwise. After a change it keeps its own value for a moment,
  // so that the player's answers to earlier steps don't make it jump back.
  let { label, value, onchange }: { label: string; value: number; onchange: (value: number) => void } = $props();

  const HOLD_MS = 1000;

  let local = $state(0);
  let holdUntil = 0;
  let sendTimer: ReturnType<typeof setTimeout> | undefined;
  let syncTimer: ReturnType<typeof setTimeout> | undefined;

  $effect(() => {
    const playerValue = value;
    if (performance.now() >= holdUntil) local = playerValue;
  });

  function hold() {
    holdUntil = performance.now() + HOLD_MS;
    clearTimeout(syncTimer);
    syncTimer = setTimeout(() => (local = value), HOLD_MS);
  }

  function input(e: Event & { currentTarget: HTMLInputElement }) {
    hold();
    local = Number(e.currentTarget.value);
    sendTimer ??= setTimeout(() => {
      sendTimer = undefined;
      onchange(local);
    }, 150);
  }

  function change() {
    hold();
    clearTimeout(sendTimer);
    sendTimer = undefined;
    onchange(local);
  }
</script>

<label class="volume">
  <span>{label}</span>
  <input type="range" min="0" max="100" step="1" value={local} oninput={input} onchange={change} />
  <span class="value">{local}</span>
</label>
