import './ui/style.css';
import { Game } from './game';
import { App } from './ui/app';
import { loadPeople } from './render/people/data';

const canvas = document.getElementById('view') as HTMLCanvasElement, ui = document.getElementById('ui')!;
const message = (title: string, text: string) => { ui.innerHTML = `<div class="modal"><div class="card"><h2>${title}</h2><p>${text}</p></div></div>`; };
async function start() {
  message('Everlife', 'Egy pillanat, készülődnek a lakók…'); await new Promise(r => setTimeout(r, 30));
  try { await loadPeople(); } catch (e) { console.error(e); message('A játék nem tudott betöltődni', 'Zárd be, majd nyisd meg újra a fájlt. Ha így sem megy, próbáld a legfrissebb Chrome, Edge vagy Safari böngészővel.'); return; }
  ui.replaceChildren();
  try { const game = new Game(canvas), app = new App(game); if (import.meta.env.DEV) { Object.assign(window, { game, app }); void import("./dev").then(m => m.devTools(window)); } } catch (e) {
    console.error(e); message('Ez a böngésző nem tudja megjeleníteni a 3D-s játékot', 'Próbáld a legfrissebb Chrome, Edge vagy Safari böngészővel, és ellenőrizd, hogy a hardveres gyorsítás be van-e kapcsolva.');
  }
}
void start();
