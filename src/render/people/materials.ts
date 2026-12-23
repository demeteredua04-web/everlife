import * as THREE from 'three';
import { lerp } from '../../core/util';
import { colorTex, greyTex, texInfo } from './data';

const cache = new Map<string, THREE.Material>();
/** Közös, átszínezhető anyag: a színt a csúcsok hordozzák (aTint), a mintát a szürke kép. */
export function tintMat(tex: string | null, kind: 'ruha' | 'cipo' | 'haj' | 'hajveg' | 'szor' | 'selyem', cut = false, order = 0, plain = false): THREE.MeshStandardMaterial {
  const key = [tex, kind, cut, order, plain].join('|'); let m = cache.get(key) as THREE.MeshStandardMaterial | undefined; if (m) return m; const hair = kind === 'haj' || kind === 'hajveg' || kind === 'szor', hi = kind === 'haj' || kind === 'hajveg', a = !!tex && !!texInfo(tex).a;
  m = hair ? new THREE.MeshPhysicalMaterial({ roughness: hi ? 0.88 : 0.52, specularIntensity: hi ? 0.12 : 0.55, sheen: hi ? 0.1 : 0.25, sheenRoughness: 0.4, sheenColor: '#ffffff' }) : new THREE.MeshStandardMaterial({ roughness: kind === 'cipo' ? 0.45 : kind === 'selyem' ? 0.5 : 0.88 }); m.side = THREE.DoubleSide; m.envMapIntensity = hair ? 0.7 : 1; if (tex) { m.map = greyTex(tex); if (!plain) m.bumpMap = m.map; m.bumpScale = hi ? 0.08 : hair ? 0.7 : 0.9; }
  if (order) { m.polygonOffset = true; m.polygonOffsetFactor = 0; m.polygonOffsetUnits = -order * 60; }
  if (kind === 'hajveg' || kind === 'szor') { m.transparent = true; m.depthWrite = false; m.alphaTest = 0.04; } else if (a || cut) { m.alphaTest = hi ? 0.24 : hair ? 0.42 : 0.5; m.alphaToCoverage = true; }
  m.onBeforeCompile = s => {
    s.vertexShader = s.vertexShader.replace('#include <common>', `#include <common>\nattribute vec3 aTint; varying vec3 vTint;${hi ? 'attribute vec4 aHi; varying vec4 vHi;' : ''}${cut ? 'attribute vec4 aCut; varying vec4 vCut;' : ''}`).replace('#include <begin_vertex>', `#include <begin_vertex>\nvTint = aTint;${hi ? 'vHi = aHi;' : ''}${cut ? 'vCut = aCut;' : ''}`);
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>\nvarying vec3 vTint;${hi ? 'varying vec4 vHi;' : ''}${cut ? 'varying vec4 vCut;' : ''}`).replace('#include <map_fragment>', `diffuseColor.rgb *= vTint;\n${tex ? `vec4 tx = texture2D(map, vMapUv); ${plain ? 'tx.r = mix(0.784, texture2D(map, vMapUv, 6.0).r, 0.35);' : ''} ${hi ? 'diffuseColor.rgb = mix(diffuseColor.rgb, vHi.rgb, vHi.a * smoothstep(0.55, 0.78, tx.r));' : ''} float gv = pow(tx.r / ${hair ? '0.588' : '0.784'}, ${hi ? '0.55' : hair ? '1.1' : '2.2'}); ${hair && !hi ? 'gv = max(gv, 0.55);' : ''} diffuseColor.rgb = diffuseColor.rgb * min(gv, 3.0)${hair ? ' + vec3(0.012) * gv' : ''}; ${a ? 'diffuseColor.a = tx.g;' : ''}` : ''}${cut ? 'if (vCut.x < 0.0) discard; if (vCut.x < 0.0011) diffuseColor.rgb = vCut.yzw;' : ''}`);
    if (hair) s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')).replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\nvec3 vD = normalize(vViewPosition); float nvD = dot(normal, vD); if (nvD < 0.22) normal = normalize(normal + vD * (0.22 - nvD));');
  };
  m.customProgramCacheKey = () => [hi, hair, !!tex, a, cut, plain].join(); cache.set(key, m); return m;
}
export function skinMat(tex: THREE.Texture, color: THREE.Color) {
  const m = new THREE.MeshPhysicalMaterial({ map: tex, color, roughness: 0.56, specularIntensity: 0.55, bumpMap: tex, bumpScale: 0.55, envMapIntensity: 0.9 });
  // a bőr széle melegen átdereng
  m.onBeforeCompile = s => { s.fragmentShader = s.fragmentShader.replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\nfloat rimS = pow(1.0 - abs(dot(normalize(vViewPosition), normalize(vNormal))), 2.2); totalEmissiveRadiance += diffuseColor.rgb * vec3(0.16, 0.06, 0.035) * (0.25 + rimS);'); }; m.customProgramCacheKey = () => 'bor'; return m;
}
export function eyeMat(color: string): THREE.Material {
  const k = 'szem' + color; let m = cache.get(k); if (m) return m; const c = new THREE.Color(color), sr = c.clone().convertLinearToSRGB(); const t = colorTex('szem', (g, w, h) => {
    const I = g.getImageData(0, 0, w, h), d = I.data; for (const [cx, cy] of [[0.703, 0.3], [0.287, 0.71]]) { const R = 0.121; for (let y = Math.floor((cy - R) * h); y < (cy + R) * h; y++) for (let x = Math.floor((cx - R) * w); x < (cx + R) * w; x++) { const r = Math.hypot(x / w - cx, y / h - cy) / R; if (r > 1) continue; const i = (y * w + x) * 4, l = (d[i] * 0.5 + d[i + 1] * 0.3 + d[i + 2] * 0.2) / 38, pup = Math.min(1, Math.max(0, (r - 0.36) / 0.07)), lim = 1 - Math.pow(Math.max(0, (r - 0.72) / 0.28), 2) * 0.72, glow = 0.72 + 0.55 * Math.max(0, (y / h - cy) / R), e = Math.min(1, (1 - r) / 0.06), v = Math.min(1.5, 0.45 + l * 0.5) * lim * pup * glow; const o = [sr.r, sr.g, sr.b].map(q => Math.min(255, (lerp(q, (sr.r + sr.g + sr.b) / 3, 0.28) * 0.8 + 0.02) * 255 * v + 5)); for (let q = 0; q < 3; q++) d[i + q] = d[i + q] * (1 - e) + o[q] * e; } }
    for (let i = 0; i < d.length; i += 4) { if (d[i] > 120) { d[i] = Math.min(255, d[i] * 0.99); d[i + 1] = Math.min(255, d[i + 1] * 1.0); d[i + 2] = Math.min(255, d[i + 2] * 0.98); } } g.putImageData(I, 0, 0); }, color);
  m = new THREE.MeshPhysicalMaterial({ map: t, roughness: 0.16, clearcoat: 1, clearcoatRoughness: 0.03, alphaTest: 0.5, envMapIntensity: 1.3 }); cache.set(k, m); return m;
}
export function plainMat(name: string, tex: string, o: THREE.MeshStandardMaterialParameters): THREE.Material { let m = cache.get(name); if (!m) { m = new THREE.MeshStandardMaterial({ map: colorTex(tex), ...o }); cache.set(name, m); } return m; }
