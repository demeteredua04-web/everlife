// A tiny DOM: just enough for the browser game's own interface code to run in Node. Nothing is laid out;
// sizes are fixed numbers (see SIZE) that the C# side is given as well.
export const SIZE = { w: 300, h: 200 };
class Style { constructor() { this._p = {}; } setProperty(k, v) { this._p[k] = String(v); } getPropertyValue(k) { return this._p[k] ?? ''; } }
class ClassList {
  constructor(e) { this.e = e; } get l() { return this.e.className.split(/\s+/).filter(Boolean); } set(l) { this.e.className = l.join(' '); }
  contains(c) { return this.l.includes(c); } add(...c) { this.set([...new Set([...this.l, ...c])]); } remove(...c) { this.set(this.l.filter(x => !c.includes(x))); }
  toggle(c, f) { const on = f === undefined ? !this.contains(c) : !!f; on ? this.add(c) : this.remove(c); return on; }
}
export class Node { constructor() { this.parentNode = null; } get parentElement() { return this.parentNode; } remove() { if (this.parentNode) { const l = this.parentNode.childNodes, i = l.indexOf(this); if (i >= 0) l.splice(i, 1); this.parentNode = null; } } }
export class Text extends Node { constructor(t) { super(); this.data = String(t); } get textContent() { return this.data; } }
function match(e, sel) { // one simple selector: tag, .class, [attr], combined
  const m = sel.match(/^([a-z0-9]*)((?:\.[\w-]+)*)((?:\[[^\]]+\])*)$/i); if (!m) throw new Error('selector ' + sel); if (m[1] && e.tagName.toLowerCase() !== m[1].toLowerCase()) return false;
  for (const c of m[2].split('.').filter(Boolean)) if (!e.classList.contains(c)) return false;
  for (const a of m[3].match(/\[[^\]]+\]/g) ?? []) { const k = a.slice(1, -1); if (k.startsWith('data-') ? !(k.slice(5) in e.dataset) : e.getAttribute(k) === null) return false; } return true;
}
const matches = (e, sel) => sel.split(',').some(s => { const p = s.trim().split(/\s+/); if (!match(e, p[p.length - 1])) return false; let q = e.parentNode; for (let i = p.length - 2; i >= 0; i--) { while (q && !(q instanceof Element && match(q, p[i]))) q = q.parentNode; if (!q) return false; q = q.parentNode; } return true; });
export class Element extends Node {
  constructor(tag) { super(); this.tagName = tag.toUpperCase(); this.childNodes = []; this.className = ''; this.style = new Style(); this.dataset = {}; this.attrs = {}; this.on = {}; this.scrollTop = 0; this.scrollLeft = 0; this.classList = new ClassList(this); this.title = ''; }
  get children() { return this.childNodes.filter(c => c instanceof Element); } get firstElementChild() { return this.children[0] ?? null; } get firstChild() { return this.childNodes[0] ?? null; }
  append(...l) { for (let c of l) { if (!(c instanceof Node)) c = new Text(c); c.remove(); c.parentNode = this; this.childNodes.push(c); } }
  prepend(...l) { l.reverse().forEach(c => { c.remove(); c.parentNode = this; this.childNodes.unshift(c); }); }
  insertBefore(n, ref) { n.remove(); n.parentNode = this; const i = ref ? this.childNodes.indexOf(ref) : -1; i < 0 ? this.childNodes.push(n) : this.childNodes.splice(i, 0, n); return n; }
  replaceChildren(...l) { for (const c of [...this.childNodes]) c.remove(); this.append(...l); }
  replaceWith(n) { const p = this.parentNode; if (!p) return; const i = p.childNodes.indexOf(this); this.parentNode = null; n.remove(); n.parentNode = p; p.childNodes[i] = n; }
  get textContent() { return this.childNodes.map(c => c.textContent).join(''); } set textContent(v) { this.replaceChildren(); if (v !== '') this.append(new Text(v)); }
  get innerHTML() { return this._html ?? ''; } set innerHTML(v) { this._html = String(v); this.replaceChildren(); }
  setAttribute(k, v) { if (k === 'class') this.className = v; else if (k === 'style') this.attrs.style = String(v); else if (k.startsWith('data-')) this.dataset[k.slice(5)] = String(v); else this.attrs[k] = String(v); if (k === 'disabled') this.disabled = true; }
  getAttribute(k) { return k === 'class' ? this.className : k.startsWith('data-') ? this.dataset[k.slice(5)] ?? null : this.attrs[k] ?? null; } removeAttribute(k) { delete this.attrs[k]; if (k === 'disabled') this.disabled = false; }
  toggleAttribute(k, f) { const on = f === undefined ? !(k in this.attrs) : !!f; on ? this.setAttribute(k, '') : this.removeAttribute(k); return on; }
  addEventListener(t, f) { (this.on[t] ??= []).push(f); } removeEventListener(t, f) { this.on[t] = (this.on[t] ?? []).filter(x => x !== f); }
  dispatch(t, o = {}) { const e = { type: t, target: this, currentTarget: this, preventDefault() {}, stopPropagation() {}, ...o }; for (const f of [...(this.on[t] ?? [])]) { e.currentTarget = this; f(e); } return e; }
  click() { if (this.disabled) return; let e = this; const ev = { type: 'click', target: this, preventDefault() {}, stopPropagation() {} }; while (e instanceof Element) { for (const f of [...(e.on.click ?? [])]) { ev.currentTarget = e; f(ev); } e = e.parentNode; } }
  querySelectorAll(s) { const r = []; const go = e => { for (const c of e.children) { if (matches(c, s)) r.push(c); go(c); } }; go(this); return r; } querySelector(s) { return this.querySelectorAll(s)[0] ?? null; }
  matches(s) { return s === ':active' ? !!this._active : matches(this, s); } closest(s) { let e = this; while (e instanceof Element) { if (matches(e, s)) return e; e = e.parentNode; } return null; }
  contains(n) { while (n) { if (n === this) return true; n = n.parentNode; } return false; }
  get offsetWidth() { return SIZE.w; } get offsetHeight() { return SIZE.h; } get clientWidth() { return this._w ?? SIZE.w; } get clientHeight() { return this._h ?? SIZE.h; } get offsetParent() { return this.parentNode; }
  getBoundingClientRect() { const w = this._w ?? SIZE.w, h = this._h ?? SIZE.h; return { left: 0, top: 0, width: w, height: h, right: w, bottom: h, x: 0, y: 0 }; }
  setPointerCapture() {} focus() {} blur() {} select() {} scrollIntoView() {}
}
class Button extends Element { constructor(t) { super(t); this.disabled = false; this.type = 'submit'; } }
class Input extends Element { constructor(t) { super(t); Object.assign(this, { type: 'text', value: '', checked: false, min: '', max: '', step: '', maxLength: -1, disabled: false, placeholder: '', readOnly: false, rows: 2 }); } }
class Option extends Element { constructor(t) { super(t); this.value = ''; this.selected = false; } }
class Select extends Element { constructor(t) { super(t); this._v = null; } get value() { return this._v ?? (this.children.find(o => o.selected) ?? this.children[0])?.value ?? ''; } set value(v) { this._v = v; } }
class Img extends Element { constructor(t) { super(t); this.src = ''; this.alt = ''; this.loading = ''; } }
class Canvas extends Element { constructor(t) { super(t); this.width = 300; this.height = 150; } getContext() { return ctx; } toDataURL() { return 'data:,'; } }
const gradient = { addColorStop() {} }; const ctx = new Proxy({}, { get: (t, k) => k in t ? t[k] : k === 'createLinearGradient' || k === 'createRadialGradient' || k === 'createPattern' ? () => gradient : k === 'getImageData' || k === 'createImageData' ? (a, b, c, d) => ({ data: new Uint8ClampedArray(4 * (c ?? a) * (d ?? b)), width: c ?? a, height: d ?? b }) : k === 'measureText' ? () => ({ width: 10 }) : () => {}, set: (t, k, v) => { t[k] = v; return true; } });
const make = t => t === 'button' ? new Button(t) : t === 'input' || t === 'textarea' ? new Input(t) : t === 'option' ? new Option(t) : t === 'select' ? new Select(t) : t === 'img' ? new Img(t) : t === 'canvas' ? new Canvas(t) : new Element(t);
/** Creates the globals the game expects. */
export function install(o = {}) {
  const G = globalThis, body = new Element('body'), html = new Element('html'), ui = new Element('div'), view = make('canvas'); view._w = o.width ?? 1280; view._h = o.height ?? 720; html.append(body); body.append(view, ui);
  const doc = new Element('document'); Object.assign(doc, { body, documentElement: html, hidden: false, activeElement: body, createElement: make, createElementNS: (_, t) => make(t), getElementById: i => i === 'ui' ? ui : i === 'view' ? view : null, title: '' }); doc.append(html);
  const win = {}, L = {}; const set = (k, v) => Object.defineProperty(G, k, { value: v, writable: true, configurable: true });
  const media = q => { const m = new Element('m'); m.matches = q.includes('landscape') ? !!o.low : !!o.upright; return m; };
  set('document', doc); set('matchMedia', media); set('innerWidth', view._w); set('innerHeight', view._h); set('devicePixelRatio', 1); set('addEventListener', (t, f) => (L[t] ??= []).push(f)); set('removeEventListener', (t, f) => { L[t] = (L[t] ?? []).filter(x => x !== f); });
  set('HTMLElement', Element); set('HTMLButtonElement', Button); set('HTMLInputElement', Input); set('HTMLCanvasElement', Canvas); set('screen', { orientation: {} }); set('ResizeObserver', class { observe() {} }); set('requestAnimationFrame', f => { win.raf = f; return 1; }); set('window', G);
  const store = new Map(); set('localStorage', { get length() { return store.size; }, key: i => [...store.keys()][i], getItem: k => store.get(k) ?? null, setItem: (k, v) => { store.set(k, v); win.saved?.(k, v); }, removeItem: k => store.delete(k) }); set('indexedDB', undefined);
  Object.assign(win, { ui, view, listeners: L, key: (t, k, x = {}) => { for (const f of [...(L[t] ?? [])]) f({ type: t, key: k, target: body, preventDefault() {}, ...x }); } }); return win;
}
