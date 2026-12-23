// Text sizes for the interface: writes Resources/UI/EverlifeText.uss with every --eNN that Everlife.uss uses, for each text size the player can choose (85…135%).
import { readFileSync, writeFileSync } from 'node:fs'; import { dirname, join } from 'node:path'; import { fileURLToPath } from 'node:url';
const dir = join(dirname(fileURLToPath(import.meta.url)), '../Assets/Everlife/Resources/UI'), used = [...new Set([...readFileSync(join(dir, 'Everlife.uss'), 'utf8').matchAll(/--e(\d+)/g)].map(m => +m[1]))].sort((a, b) => a - b);
let out = '/* made by Tools/ui-text.mjs: 15 points × text size × NN / 100 */\n'; for (let s = 85; s <= 135; s += 5) out += `.ts${s} { ${used.map(e => `--e${e}: ${+(15 * s / 100 * e / 100).toFixed(2)}px;`).join(' ')} }\n`;
writeFileSync(join(dir, 'EverlifeText.uss'), out); console.log(used.length + ' sizes');
