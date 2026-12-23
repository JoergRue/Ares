// Horizontal swipe detection for touch screens (Svelte attachment: {@attach swipe(handler)}).
// A swipe is a quick, mostly horizontal finger movement; vertical movement stays scrolling.

const MIN_DISTANCE = 60;
const MAX_TIME_MS = 700;

/** Elements whose own horizontal drags must not count as swipes. */
const IGNORE = 'input, select, textarea, [data-no-swipe]';

export function swipe(handler: (direction: 'left' | 'right') => void) {
  return (node: HTMLElement) => {
    let startX = 0;
    let startY = 0;
    let startTime = 0;
    let tracking = false;

    function start(e: TouchEvent) {
      tracking = e.touches.length === 1 && !(e.target instanceof Element && e.target.closest(IGNORE));
      if (!tracking) return;
      startX = e.touches[0].clientX;
      startY = e.touches[0].clientY;
      startTime = e.timeStamp;
    }

    function end(e: TouchEvent) {
      if (!tracking) return;
      tracking = false;
      const touch = e.changedTouches[0];
      const dx = touch.clientX - startX;
      const dy = touch.clientY - startY;
      if (e.timeStamp - startTime > MAX_TIME_MS) return;
      if (Math.abs(dx) < MIN_DISTANCE || Math.abs(dx) < 2 * Math.abs(dy)) return;
      handler(dx < 0 ? 'left' : 'right');
    }

    function cancel() {
      tracking = false;
    }

    node.addEventListener('touchstart', start, { passive: true });
    node.addEventListener('touchend', end, { passive: true });
    node.addEventListener('touchcancel', cancel, { passive: true });
    return () => {
      node.removeEventListener('touchstart', start);
      node.removeEventListener('touchend', end);
      node.removeEventListener('touchcancel', cancel);
    };
  }
}
