import type { Sim } from '../core/types';
import { CLOTH } from '../data/looks';
import { churchFault } from '../data/wardrobe';
/** Miért nem léphet be valaki a templomba a templomi öltözékében (üres: beléphet). */
export const churchWear = (s: Sim) => churchFault(s.appearance.outfits.templom?.items ?? [], id => CLOTH[id]?.slot);
