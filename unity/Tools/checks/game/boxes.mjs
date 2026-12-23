// Replaces ray casting against real meshes by simple boxes, exactly like BoxWorld in Assets/Everlife/Game/World.cs.
export async function useBoxes(O) {
  const { LotView } = await O.load('/src/render/lotview.ts'), { SimView } = await O.load('/src/render/simview.ts'), { Stage } = await O.load('/src/render/stage.ts'), L = await O.load('/src/world/lot.ts'), THREE = O.THREE;
  const kind = (C, name, k) => Object.defineProperty(C.prototype, name, { configurable: true, get() { const a = []; a.kind = k; a.owner = this; return a; } });
  kind(LotView, 'pickable', 'thing'); kind(LotView, 'shell', 'shell'); kind(SimView, 'pickables', 'person');
  const slab = (r, lo, hi) => { let t0 = 0, t1 = 1e9; const o = [r.origin.x, r.origin.y, r.origin.z], d = [r.direction.x, r.direction.y, r.direction.z]; for (let i = 0; i < 3; i++) { const a = (lo[i] - o[i]) / d[i], b = (hi[i] - o[i]) / d[i]; t0 = Math.max(t0, Math.min(a, b)); t1 = Math.min(t1, Math.max(a, b)); } return t0 <= t1 ? t0 : null; };
  Stage.prototype.pick = function (px, py, list) {
    const r = this.rayAt(px, py), out = [], v = list.owner;
    if (list.kind === 'thing') { const l = v.lot, S = L.stride(l); for (const o of Object.values(l.objects)) { const n = L.levelOf(l, L.center(o).z); if ((!v.outside && n !== v.view) || v.hidden.has(o.id)) continue; const q = L.rectOf(o), up = n * L.LEVEL_H, back = n * S, d = slab(r, [q.x0, q.y0 + up, q.z0 - back], [q.x1, q.y1 + up, q.z1 - back]); if (d !== null) out.push({ distance: d, object: { visible: true, parent: null, userData: { objectId: o.id }, material: o.colors.length ? { visible: true, transparent: false, color: new THREE.Color(o.colors[0]) } : null } }); } }
    else if (list.kind === 'person') for (const s of v.engine.present) { const p = v.spot(s); if (!v.outside && L.levelOf(v.engine.lot, s.position.z) !== v.view) continue; for (const [heart, w, y0, y1] of [[false, 0.3, 0, 1.7], [true, 0.2, 1.75, 2.15]]) { const d = slab(r, [p.x - w, p.y + y0, p.z - w], [p.x + w, p.y + y1, p.z + w]); if (d !== null) out.push({ distance: d, object: { userData: { simId: s.id, heart } } }); } }
    return out.sort((a, b) => a.distance - b.distance);
  };
  return L;
}
