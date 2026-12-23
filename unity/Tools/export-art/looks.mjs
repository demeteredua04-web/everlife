// Turns a finished three.js material into { look, colour }: what the surface is like, and the one colour that can differ.
import { byKey } from './textures.mjs';
const hex = c => '#' + c.getHexString(), num = v => +v.toFixed(4);
export function lookOf(m) {
  const kind = m.userData.kind, t = m.map?.name ? byKey(m.map.name) : null, l = { rough: num(m.roughness), metal: num(m.metalness) }; let color = null, name;
  if (t) { l.texture = t.name; if (t.tint) { l.paint = 'tint'; color = t.tint; } }
  if (!kind && m.emissive.getHex() && m.emissiveIntensity && !m.emissiveMap) throw new Error('a glow this file does not know');
  if (m.bumpMap) { l.bump = byKey(m.bumpMap.name).name; l.bumpScale = m.bumpScale; }
  if (m.transparent) { l.opacity = m.opacity; l.writeDepth = m.depthWrite; }
  if (m.side === 2) l.twoSided = true;
  if (kind) {
    name = kind; color = m.userData.color;
    if (kind === 'kepernyo') { l.paint = 'emission'; l.color = hex(m.color); l.glow = m.emissiveIntensity; }
    else { l.paint = 'color'; if (kind === 'feny') { l.emission = hex(m.emissive); l.glow = 0.05; l.glowNight = 1.5; } } // Stage.setTime moves it between the two
  } else if (t) { name = t.name.split('/')[1]; if (m.emissiveMap) { if (m.emissiveMap !== m.map) throw new Error('another glow picture'); l.emission = 'texture'; l.glow = m.emissiveIntensity; } }
  else { name = 'ablaktabla'; l.paint = 'color'; color = hex(m.color); }
  return { name, look: l, color };
}
