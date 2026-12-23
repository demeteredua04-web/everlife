/** Választható ételek. A `shape` mondja meg, miben kerül az asztalra, a `c` a színeit adja. */
export type Shape = 'leves' | 'tal' | 'tepsi' | 'halom' | 'salata' | 'pite' | 'pizza' | 'teszta';
export interface Recipe { id: string; name: string; group: 'Levesek' | 'Főételek' | 'Gyors ételek' | 'Édességek' | 'Grillételek'; /** főzéstudás, amitől megy */ lvl: number; /** percek egy adagnál */ dur: number; /** hozzávalók ára adagonként */ cost: number; food: number; /** alapjáraton mennyire finom */ good: number; shape: Shape; c: [string, string, string]; /** hidegen is jó */ cold?: boolean; /** kedvenc étel, amihez tartozik */ fav?: string; tip?: string }
const r = (id: string, name: string, group: Recipe['group'], lvl: number, dur: number, cost: number, food: number, good: number, shape: Shape, c: [string, string, string], o: Partial<Recipe> = {}): Recipe => ({ id, name, group, lvl, dur, cost, food, good, shape, c, ...o });
export const RECIPES: Recipe[] = [
  r('husleves', 'Húsleves', 'Levesek', 0, 40, 5, 66, 3, 'leves', ['#e3b04a', '#e08a3c', '#f1e2b8']),
  r('paradicsomleves', 'Paradicsomleves', 'Levesek', 0, 22, 3, 56, 2, 'leves', ['#d2502f', '#f1e2b8', '#6f9a4a']),
  r('zoldsegleves', 'Zöldségleves', 'Levesek', 0, 26, 3, 56, 2, 'leves', ['#c9b25a', '#e08a3c', '#6f9a4a']),
  r('gulyas', 'Gulyásleves', 'Levesek', 2, 50, 6, 82, 4, 'leves', ['#a8401f', '#7a3f28', '#e0b45a'], { fav: 'Gulyásleves' }),
  r('halaszle', 'Halászlé', 'Levesek', 4, 50, 8, 80, 5, 'leves', ['#b8321a', '#f0e2cf', '#7f9a4a'], { fav: 'Halászlé' }),
  r('tojasrantotta', 'Tojásrántotta', 'Gyors ételek', 0, 12, 3, 52, 2, 'tal', ['#f0c84a', '#e6b83a', '#7f9a4a']),
  r('paprikaskrumpli', 'Paprikás krumpli', 'Gyors ételek', 0, 28, 3, 70, 3, 'tal', ['#d98a3a', '#e6b45a', '#a8401f']),
  r('spagetti', 'Bolognai spagetti', 'Gyors ételek', 1, 28, 5, 76, 4, 'teszta', ['#efd48a', '#a8401f', '#f6ecd0'], { fav: 'Tészta' }),
  r('lecso', 'Lecsó', 'Gyors ételek', 1, 24, 4, 64, 3, 'tal', ['#d2502f', '#e6c34a', '#7f9a4a']),
  r('gorogsalata', 'Görög saláta', 'Gyors ételek', 0, 12, 4, 48, 3, 'salata', ['#6f9a4a', '#c8433a', '#f7f3ea'], { cold: true, fav: 'Saláta' }),
  r('gyumolcssalata', 'Gyümölcssaláta', 'Gyors ételek', 0, 10, 4, 40, 3, 'salata', ['#e0a13c', '#c8433a', '#7fa04a'], { cold: true, fav: 'Gyümölcs' }),
  r('rantotthus', 'Rántott hús krumplival', 'Főételek', 1, 35, 7, 86, 4, 'tal', ['#c98a3a', '#e6c56a', '#6f9a4a'], { fav: 'Rántott hús' }),
  r('sultcsirke', 'Sült csirke rizzsel', 'Főételek', 1, 48, 7, 86, 4, 'tal', ['#b5702f', '#f3eddc', '#6f9a4a']),
  r('turoscsusza', 'Túrós csusza', 'Főételek', 1, 25, 4, 74, 3, 'teszta', ['#f0dfae', '#f7f3ea', '#a5562f']),
  r('porkolt', 'Pörkölt nokedlivel', 'Főételek', 2, 55, 7, 90, 5, 'tal', ['#7f2f1a', '#ecd9a0', '#a8401f'], { fav: 'Pörkölt' }),
  r('paprikascsirke', 'Paprikás csirke', 'Főételek', 2, 45, 7, 88, 5, 'tal', ['#d97a4a', '#ecd9a0', '#c98a3a']),
  r('rakottkrumpli', 'Rakott krumpli', 'Főételek', 3, 55, 6, 90, 5, 'tepsi', ['#e6bf6a', '#c98a3a', '#f7f0dc']),
  r('pizza', 'Házi pizza', 'Főételek', 2, 38, 6, 80, 5, 'pizza', ['#e8b65a', '#c8433a', '#6f9a4a']),
  r('toltottkaposzta', 'Töltött káposzta', 'Főételek', 4, 70, 8, 94, 6, 'tal', ['#a9a05a', '#b8542a', '#f7f3ea'], { fav: 'Töltött káposzta' }),
  r('sultkacsa', 'Ünnepi sült kacsa', 'Főételek', 6, 80, 14, 98, 8, 'tal', ['#8f4a1f', '#8a3f5d', '#ecd9a0'], { tip: 'Ünnepre való' }),
  r('palacsinta', 'Palacsinta', 'Édességek', 1, 25, 3, 58, 4, 'halom', ['#dca85a', '#a5382e', '#f7f3ea'], { cold: true, fav: 'Palacsinta' }),
  r('almaspite', 'Almás pite', 'Édességek', 2, 45, 4, 54, 5, 'tepsi', ['#cf9a4f', '#e6bf6a', '#a5702f'], { cold: true }),
  r('langos', 'Lángos', 'Édességek', 2, 30, 4, 70, 4, 'halom', ['#d9a04a', '#f7f3ea', '#e6c34a'], { fav: 'Lángos' }),
  r('csokitorta', 'Csokoládétorta', 'Édességek', 4, 65, 6, 60, 7, 'pite', ['#4f2c1c', '#6b3f2a', '#c8433a'], { cold: true, tip: 'Születésnapra' }),
  r('kolbasz', 'Grillkolbász', 'Grillételek', 0, 22, 6, 74, 3, 'tal', ['#8f3f22', '#efd9ad', '#e6c34a']),
  r('grillcsirke', 'Grillcsirke', 'Grillételek', 1, 35, 7, 84, 4, 'tal', ['#a8622a', '#6f9a4a', '#c8433a']),
  r('hamburger', 'Hamburger', 'Grillételek', 1, 25, 7, 82, 4, 'halom', ['#c98a4a', '#6b3a22', '#6f9a4a']),
  r('zoldsegnyars', 'Zöldségnyárs', 'Grillételek', 0, 20, 5, 58, 3, 'tal', ['#d2502f', '#e6c34a', '#6f9a4a']),
  r('sulthal', 'Grillezett hal', 'Grillételek', 3, 30, 9, 82, 6, 'tal', ['#c9a06a', '#e6d24a', '#6f9a4a']),
];
export const RECIPE: Record<string, Recipe> = Object.fromEntries(RECIPES.map(x => [x.id, x]));
export const recipesFor = (action: string) => RECIPES.filter(x => (x.group === 'Grillételek') === (action === 'grillezes'));
export type Size = 'egy' | 'csalad' | 'buli';
export const SIZES: Record<Size, { name: string; note: string }> = { egy: { name: 'Egy adag', note: 'Csak magának' }, csalad: { name: 'Családi', note: 'Mindenkinek jut' }, buli: { name: 'Buli', note: 'Sok vendégnek' } };
export const portionsOf = (z: Size, family: number) => (z === 'egy' ? 1 : z === 'csalad' ? Math.max(4, family) : Math.max(12, family + 6));
/** Nagyobb adag tovább készül, de nem annyiszor tovább. */
export const cookTime = (x: Recipe, n: number) => Math.round(x.dur * (n === 1 ? 0.75 : 1 + Math.max(0, n - 4) * 0.05));
export const cookCost = (x: Recipe, n: number) => Math.round(x.cost * n * (n > 3 ? 0.85 : 1));
/** Meddig jó az étel percben: kint az asztalon és a hűtőben. */
export const KEEP_OUT = 8 * 60, KEEP_COLD = 4 * 1440;
