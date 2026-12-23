/** Szövetek és minták: a felületet és a mintát számolással rajzoljuk a ruhára, képek nélkül. A minta mindig választható. */
import * as THREE from 'three';

export type Fabric = 'pamut' | 'bordas' | 'kotott' | 'csavart' | 'farmer' | 'szaten' | 'bor' | 'gyapju' | 'pufi' | 'szovet' | 'sport' | 'barany' | 'csipke' | 'harisnya' | 'selyem';
const PROP: Record<Fabric, [rough: number, sheen: number, env: number]> = { pamut: [0.9, 0, 0.9], bordas: [0.92, 0.1, 0.8], kotott: [0.96, 0.25, 0.7], csavart: [0.96, 0.25, 0.7], farmer: [0.9, 0, 0.9], szaten: [0.34, 0.3, 1.2], bor: [0.4, 0, 1.2], gyapju: [0.98, 0.4, 0.6], pufi: [0.5, 0, 1.1], szovet: [0.86, 0.1, 0.9], sport: [0.62, 0.1, 1], barany: [1, 0.6, 0.6], csipke: [0.85, 0.1, 0.9], harisnya: [0.5, 0.2, 0.9], selyem: [0.45, 0.2, 1.1] };
const PAT: Record<string, number> = { sima: 0, pottyos: 1, csikos: 2, hajszal: 3, kockas: 4, skot: 5, viragos: 6, aprovirag: 7, cseresznye: 8, csillagos: 9, oldalcsik: 10, halszalka: 11 };
export const patternIds = Object.keys(PAT);
const NOISE = `
float fh(vec3 p){ p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float fn(vec3 x){ vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(fh(i), fh(i + vec3(1,0,0)), f.x), mix(fh(i + vec3(0,1,0)), fh(i + vec3(1,1,0)), f.x), f.y), mix(mix(fh(i + vec3(0,0,1)), fh(i + vec3(1,0,1)), f.x), mix(fh(i + vec3(0,1,1)), fh(i + vec3(1,1,1)), f.x), f.y), f.z); }
float fR(){ return vF.w < 0.5 ? 0.158 : vF.w < 1.5 ? 0.092 : 0.058; }
// a varrott darab kiterített helye: x körben, y hosszában, méterben
vec2 fUV(){ return vec2(atan(vF.x, vF.y) * fR(), vF.z); }
vec3 fP3(){ return vec3(normalize(vF.xy + 1e-5) * fR(), vF.z); }
float fpx(){ return max(fwidth(vF.z), length(fwidth(vF.xy)) * fR()) + 1e-6; }
// egész számú ismétlés körben, így hátul nincs illesztési hiba
vec2 cells(float s){ float n = max(4.0, floor(6.28318 * fR() / s + 0.5)); return vec2(atan(vF.x, vF.y) / 6.28318 * n + n, vF.z / s); }
float soft(float s, float px){ return 1.0 - smoothstep(0.22, 0.6, px / s); }
float rosette(vec2 q, float r, float a0){ float a = atan(q.y, q.x) + a0; return length(q) - r * (0.72 + 0.28 * cos(a * 5.0)); }
`;
const HEIGHT: Record<Fabric, string> = {
  pamut: 'fn(p * 900.0) * 0.00005 * soft(0.0022, px)',
  selyem: 'fn(p * 24.0) * 0.0011', szaten: 'fn(p * vec3(26.0, 9.0, 26.0).xzy) * 0.0016',
  bordas: '(abs(fract(cells(0.0052).x) - 0.5) * 0.0021 * soft(0.0052, px))',
  kotott: '((0.5 + 0.5 * cos(6.28318 * cells(0.0075).x)) * 0.0011 + abs(fract(cells(0.0058).y + abs(fract(cells(0.0075).x) - 0.5)) - 0.5) * 0.0011) * soft(0.0075, px) + fn(p * 300.0) * 0.0003',
  csavart: 'cable(p, px)',
  farmer: 'abs(fract((fUV().x + fUV().y * 0.7) / 0.0019) - 0.5) * 0.00028 * soft(0.0019, px) + fn(p * 38.0) * 0.0009',
  bor: 'fn(p * 420.0) * 0.00028 * soft(0.004, px) + fn(p * 32.0) * 0.0014', gyapju: 'fn(p * 340.0) * 0.0006 * soft(0.005, px) + fn(p * 120.0) * 0.0004', barany: 'fn(p * 130.0) * 0.0042 + fn(p * 260.0) * 0.002',
  pufi: 'fn(p * vec3(34.0, 34.0, 60.0)) * 0.0032', szovet: 'fn(p * 700.0) * 0.00012 * soft(0.003, px) + fn(p * 14.0) * 0.0014', sport: 'fn(p * 18.0) * 0.0011', csipke: '0.0', harisnya: '0.0',
};
const mats = new Map<string, THREE.Material>();
/** vF: x,y irány körben, z hosszanti hely (m), w testrész; vRib: passzé (kötött szegély); vCut: vágás és szegélyszín. */
export function fabricMat(fab: Fabric, pat: string, order: number, opt: { trim?: boolean; rib?: boolean; cover?: number } = {}): THREE.Material {
  const pn = PAT[pat] ?? 0, key = [fab, pn, order, opt.trim, opt.rib, opt.cover].join('|'); let m = mats.get(key) as THREE.MeshPhysicalMaterial; if (m) return m; const [rough, sheen, env] = PROP[fab], lace = fab === 'csipke', sheer = fab === 'harisnya';
  m = new THREE.MeshPhysicalMaterial({ roughness: rough, sheen, sheenRoughness: 0.5, sheenColor: new THREE.Color('#ffffff').multiplyScalar(0.35), side: THREE.DoubleSide, envMapIntensity: env, polygonOffset: true, polygonOffsetFactor: 0, polygonOffsetUnits: -order * 60 }); if (sheer) { m.transparent = true; m.depthWrite = false; } if (lace) m.alphaTest = 0.5;
  m.onBeforeCompile = s => {
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 aTint; attribute vec3 aTwo; attribute vec4 aCut; attribute vec4 aF; attribute float aRib; varying vec3 vTint; varying vec3 vTwo; varying vec4 vCut; varying vec4 vF; varying float vRib;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvTint = aTint; vTwo = aTwo; vCut = aCut; vF = aF; vRib = aRib;');
    const pattern = ['', `vec2 q = cells(0.03); q.x += mod(floor(q.y), 2.0) * 0.5; float d = length(fract(q) - 0.5); k = 1.0 - smoothstep(0.2 - ap / 0.03, 0.2 + ap / 0.03, d);`,
      `float q = fract(vF.z / 0.052); k = smoothstep(0.0, ap / 0.052, q - 0.3) * (1.0 - smoothstep(0.0, ap / 0.052, q - 0.62));`,
      `float q = abs(fract(cells(0.019).x) - 0.5); k = 1.0 - smoothstep(0.09, 0.09 + ap / 0.019, q);`,
      `vec2 q = cells(0.022); vec2 e = smoothstep(vec2(0.25 - ap / 0.022), vec2(0.25 + ap / 0.022), abs(fract(q) - 0.5)); k = (e.x + e.y) * 0.5;`,
      `vec2 q = cells(0.085); vec2 e = abs(fract(q) - 0.5); float w = ap / 0.085; vec2 a = 1.0 - smoothstep(vec2(0.17 - w), vec2(0.17 + w), e); vec2 l = 1.0 - smoothstep(vec2(0.012), vec2(0.012 + w), abs(e - 0.33)); k = (a.x + a.y) * 0.42; k2 = max(l.x, l.y) * 0.75;`,
      `flower(0.075, 0.3, 0.9, ap, k, k2);`, `flower(0.034, 0.27, 0.72, ap, k, k2);`,
      `vec2 q = cells(0.058); q.x += mod(floor(q.y), 2.0) * 0.5; vec2 f = fract(q) - 0.5; float w = ap / 0.058; float d = min(length(f - vec2(-0.08, -0.08)), length(f - vec2(0.09, -0.1))) - 0.075; k = 1.0 - smoothstep(-w, w, d); float s = min(abs(f.x - 0.05 + f.y * 0.35), abs(f.x - 0.03 - f.y * 0.4)); k2 = (1.0 - smoothstep(0.01, 0.01 + w, s)) * step(-0.03, f.y) * step(f.y, 0.14); k2 = max(k2, 1.0 - smoothstep(-w, w, length((f - vec2(0.1, 0.14)) * vec2(1.0, 1.9)) - 0.07)); green = 1.0;`,
      `vec2 q = cells(0.034); q.x += mod(floor(q.y), 2.0) * 0.5; vec2 f = fract(q) - 0.5; float a = atan(f.y, f.x); k = 1.0 - smoothstep(-ap / 0.034, ap / 0.034, length(f) - 0.17 * (0.68 + 0.32 * cos(a * 5.0 - 1.57)));`,
      `float a = atan(vF.x, vF.y); float e = (vF.w > 0.5 ? abs(a - 1.5708) : min(abs(a - 1.5708), abs(a + 1.5708))) * fR(); k = 1.0 - smoothstep(0.0032, 0.0032 + ap, abs(abs(e) - 0.011)); k = max(k, 1.0 - smoothstep(0.0032, 0.0032 + ap, e));`,
      `vec2 q = cells(0.024); float z = abs(fract(q.x) - 0.5); k = smoothstep(0.35, 0.65, abs(fract((vF.z + z * 0.024) / 0.006) - 0.5) * 2.0) * 0.32 * soft(0.006, ap);`][pn];
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>\nvarying vec3 vTint; varying vec3 vTwo; varying vec4 vCut; varying vec4 vF; varying float vRib;\n${NOISE}
float cable(vec3 p, float px){ vec2 q = cells(0.05); float x = (fract(q.x) - 0.5) * 2.0, t = vF.z * 105.0; float rope = max(0.0, 0.42 - abs(x - 0.23 * sin(t))) + max(0.0, 0.42 - abs(x + 0.23 * sin(t))); float side = abs(x) > 0.66 ? (0.5 + 0.5 * cos(x * 42.0)) * 0.25 : 0.0; return rope * 0.0068 + side * 0.004 * soft(0.006, px) + fn(p * 300.0) * 0.0004; }
void flower(float s, float r, float dens, float ap, inout float k, inout float k2){ vec2 q = cells(s); float n = max(4.0, floor(6.28318 * fR() / s + 0.5)); vec2 c = floor(q); float w = ap / s; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { vec2 g = c + vec2(float(i), float(j)); vec3 h = vec3(mod(g.x, n), g.y, 3.0); float a = fh(h); if (a > dens) continue; vec2 o = vec2(fh(h + 5.1), fh(h + 9.7)) * 0.56 + 0.22, d = q - g - o; float rr = r * (0.55 + 0.6 * fh(h + 2.3)); float f = rosette(d, rr, a * 6.0); k = max(k, (1.0 - smoothstep(-w, w, f)) * (0.72 + 0.28 * smoothstep(0.0, rr, length(d)))); k2 = max(k2, 1.0 - smoothstep(-w, w, length(d) - rr * 0.22)); vec2 e = d - vec2(cos(a * 20.0), sin(a * 20.0)) * rr * 1.25; float b = a * 20.0; e = mat2(cos(b), -sin(b), sin(b), cos(b)) * e; k2 = max(k2, (1.0 - smoothstep(-w, w, length(e * vec2(1.0, 2.4)) - rr * 0.42)) * (1.0 - k) * 0.8); } }
float fHeight(vec3 p, float px){ float h = ${HEIGHT[fab]}; ${opt.rib ? 'h = mix(h, (0.5 + 0.5 * cos(6.28318 * cells(0.0062).x)) * 0.0024 * soft(0.0062, px), smoothstep(0.3, 0.6, vRib));' : ''} return h; }`)
      .replace('#include <map_fragment>', `diffuseColor.rgb *= vTint; if (vCut.x < 0.0) discard; float ap = fpx(); vec3 fp = fP3(); { float k = 0.0, k2 = 0.0, green = 0.0; ${pattern} vec3 leaf = mix(vTwo * 0.55 + vec3(0.02, 0.06, 0.01), vec3(0.03, 0.14, 0.03), green); diffuseColor.rgb = mix(diffuseColor.rgb, vTwo, clamp(k, 0.0, 1.0)); diffuseColor.rgb = mix(diffuseColor.rgb, ${pn === 5 ? 'vTwo * 0.35 + 0.35' : 'leaf'}, clamp(k2, 0.0, 1.0)); }
${fab === 'farmer' ? `{ float w = fn(fp * vec3(9.0, 9.0, 5.0)), front = vF.w > 0.5 ? smoothstep(0.1, 1.0, vF.y) : 0.35; diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * 0.45 + vec3(0.42, 0.5, 0.6) * (0.35 + 0.65 * dot(vTint, vec3(0.6))), front * (0.16 + 0.42 * w)); diffuseColor.rgb *= 0.86 + 0.28 * abs(fract((fUV().x + fUV().y * 0.7) / 0.0019) - 0.5) * 2.0 * soft(0.0019, ap); if (vF.w > 0.5 && vF.w < 1.5) { float a = abs(abs(atan(vF.x, vF.y)) - 1.5708) * fR(); diffuseColor.rgb *= 1.0 - 0.34 * (1.0 - smoothstep(0.0008, 0.0022 + ap, a)); float st = 1.0 - smoothstep(0.0005, 0.0009 + ap, abs(a - 0.004)); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.42, 0.22, 0.07), st * step(0.35, fract(vF.z / 0.006)) * 0.55); } }` : ''}
${fab === 'gyapju' || fab === 'kotott' || fab === 'csavart' ? 'diffuseColor.rgb *= 0.84 + 0.32 * fn(fp * 420.0);' : fab === 'barany' ? 'diffuseColor.rgb *= 0.72 + 0.5 * fn(fp * 130.0);' : ''}
${opt.trim ? 'if (vCut.x < 0.0014) diffuseColor.rgb = vCut.yzw;' : 'if (vCut.x < 0.0009) diffuseColor.rgb *= 0.82;'}
${lace ? 'vec2 lq = cells(0.013); vec2 lf = fract(lq) - 0.5; float la = rosette(lf, 0.34, 0.0); float net = min(abs(abs(lf.x) - 0.5), abs(abs(lf.y) - 0.5)); diffuseColor.a = (la < 0.0 && la > -0.13) || net < 0.07 || length(lf) < 0.09 || vCut.x < 0.0035 ? 1.0 : 0.0; if (ap > 0.0045) diffuseColor.a = 1.0;' : ''}
${sheer ? 'float ndv = abs(dot(normalize(vNormal), normalize(vViewPosition))); diffuseColor.a = mix(0.93, ' + (opt.cover ?? 0.35).toFixed(2) + ', smoothstep(0.05, 0.75, ndv));' : ''}`)
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>\n{ float hh = fHeight(fp, ap); vec3 sx = dFdx(-vViewPosition), sy = dFdy(-vViewPosition); vec3 r1 = cross(sy, normal), r2 = cross(normal, sx); float dt = dot(sx, r1) * (gl_FrontFacing ? 1.0 : -1.0); vec3 g = sign(dt) * (dFdx(hh) * r1 + dFdy(hh) * r2); vec3 nn = abs(dt) * normal - g; if (dot(nn, nn) > 1e-20) normal = normalize(mix(normal, normalize(nn), 0.85)); }`);
  };
  m.customProgramCacheKey = () => ['szovet', fab, pn, opt.trim, opt.rib, opt.cover].join(); mats.set(key, m); return m;
}
