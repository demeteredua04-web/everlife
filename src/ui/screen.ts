import { btn, h, icon } from './dom';

/** Fektetett telefon: oldalt van a menü és a panelek is. (A style.css ugyanezt a feltételt használja.) */
const LOW = matchMedia('(orientation: landscape) and (max-height: 520px)');
/** Állítva tartott telefon: elfordítást kérünk. */
const UPRIGHT = matchMedia('(orientation: portrait) and (max-width: 600px) and (pointer: coarse)');
export const low = () => LOW.matches;

type Lockable = ScreenOrientation & { lock?: (o: string) => Promise<void> };
/** Ahol a böngésző engedi, magától fektetett teljes képernyőre vált. */
async function lay() {
  try { await document.documentElement.requestFullscreen(); await (screen.orientation as Lockable).lock?.('landscape'); } catch { /* ahol nem lehet, kézzel kell elfordítani */ }
}
export function turnScreen(root: HTMLElement, onChange: (upright: boolean) => void) {
  const can = !!document.documentElement.requestFullscreen && !!(screen.orientation as Lockable | undefined)?.lock;
  const box = h('div', { class: 'turn', role: 'dialog', 'aria-label': 'Fordítsd el a telefont' },
    h('div', { class: 'turn-ph', 'aria-hidden': 'true' }), h('h2', {}, 'Fordítsd el a telefont!'),
    h('p', {}, 'Az Everlife fektetve játszható. Amíg elfordítod, a játék megáll.'),
    can ? btn([icon('rotate'), 'Átváltás fektetett képre'], () => void lay(), 'primary') : false,
    h('small', {}, 'Ha nem fordul el a kép, kapcsold ki a telefonodon az elforgatás zárolását.'));
  const set = () => { if (UPRIGHT.matches) { (document.activeElement as HTMLElement | null)?.blur(); root.append(box); } else box.remove(); onChange(UPRIGHT.matches); };
  UPRIGHT.addEventListener('change', set); set();
}
