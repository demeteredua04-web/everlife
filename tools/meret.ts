/** Lemeri minden bútor valódi méretét, és megírja a src/data/sizes.ts-t. Futtatás: node tools/meret.mjs */
import fs from 'fs';
const ctx: any = new Proxy(function () {}, { get: (_t, k) => k === 'getImageData' || k === 'createImageData' ? (_a: number, _b: number, w = 1, h = 1) => ({ data: new Uint8ClampedArray((w || 1) * (h || 1) * 4), width: w, height: h }) : k === 'measureText' ? () => ({ width: 10 }) : k === Symbol.toPrimitive ? () => 0 : ctx, apply: () => ctx, set: () => true });
(globalThis as any).document = { createElement: () => ({ width: 1, height: 1, getContext: () => ctx, toDataURL: () => '', style: {} }), createElementNS: () => ({ style: {}, addEventListener() {} }) };
(globalThis as any).window = globalThis;
const { furniture } = await import('../src/render/furniture'), { OBJECTS } = await import('../src/data/objects'), THREE = await import('three');
const out: string[] = [];
for (const d of OBJECTS) {
  const g = furniture({ defId: d.id, colors: [...d.colors], state: {} } as never); g.updateMatrixWorld(true); const b = [9, 9, 9, -9, -9, -9], v = new THREE.Vector3();
  g.traverse((m: any) => { if (!m.geometry || m.visible === false) return; const p = m.geometry.attributes.position; for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i).applyMatrix4(m.matrixWorld); const a = v.toArray(); for (let k = 0; k < 3; k++) { b[k] = Math.min(b[k], a[k]); b[k + 3] = Math.max(b[k + 3], a[k]); } } });
  out.push(`  ${d.id}: [${b.map(x => +x.toFixed(2)).join(', ')}],`);
}
fs.writeFileSync('src/data/sizes.ts', `/** Készült a tools/meret.ts-szel: a bútorok valódi mérete [x0, y0, z0, x1, y1, z1], a közepükhöz képest. */\nexport const SIZE: Record<string, [number, number, number, number, number, number]> = {\n${out.join('\n')}\n};\n`);
console.log(out.length + ' bútor lemérve');
