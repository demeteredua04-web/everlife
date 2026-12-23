# Shaders for sewn clothes, trims, headwear and vestments, for whoever writes the Unity shaders

Sources: `fabricMat()` in `src/render/people/fabric.ts`, `trimMat()` in `trims.ts`, `mat()` in `vestment.ts`, three.js 0.188. All of them are three.js physical/standard materials; only the fabric has its own shader code.
The older, ready-made clothes with pictures (`tintMat`, names `festett|…`) are not described here; they belong to `Clothes.cs`/`Person.cs`.

| Material name | Made by | Shader |
|---|---|---|
| `szovet\|fab\|pattern\|order\|flags\|cover` | `Fabrics.FabricMat`, read with `Fabrics.Parse` | the fabric shader below |
| `trim\|#rrggbb\|kind\|units` | `Trims.TrimMat` | plain PBR, one colour |
| `papi\|szovet\|id`, `papi\|epi\|id` | `Vestments.Make` | plain PBR with a texture (`TEXTURES-clothes.md`) |
| `papi\|arany`, `papi\|klobuk` | `Vestments.Make` | plain PBR, one colour |

Everything is **two sided** (cull off; on back faces the interpolated normal is negated), casts and receives shadows, metallic/rough PBR with F0 0.04, no clearcoat.
Tone mapping of the whole picture is ACES filmic, exposure 0.82 (`stage.ts`).

## 0. How Unity does it

Written: `Assets/Everlife/Resources/Shaders/Cloth.shader` (section 1), `Trim.shader` (section 2), `ClothWeave.hlsl` (patterns, relief, cutting), `ClothLit.hlsl` (light), and `Assets/Everlife/Unity/ClothLook.cs` (materials by name). `Tools/checks/sewing/unity/run.sh` puts the browser and Unity side by side. Where they do not follow the text below:

- **One shader, no keyword per fabric.** Fabric, pattern and layer are numbers in the material, so all clothes share the SRP Batcher. `_LITE` (phones) drops relief, sheen and reflections and keeps pattern, seams and cuts.
- **Tights**: the original blends in screen colours, Unity in linear light. `Veil` converts colour and opacity (for a middle skin tone); without it dark tights look too thin and white ones too thick.
- **Trims and vestments**: some hems are wound against their normals (in the original too). `Facing` turns such normals towards the viewer; otherwise URP mirrors the sky in them and gold turns white. So belts and gold hems are lit normally; in the original they look greyer.
- **Reflections**: three.js also mirrors the hemisphere light. A scene without it in its reflection cube shows dark cloth a little too dark.
- **Flowers** look at the 4 nearest cells, not 9: same result on 4 million random points, about half the cost.
- **Fine noise** fades out where it is smaller than a pixel (`Calm`). The original glitters at the shoulders of leather and quilted jackets. This and the trims above are the two places where Unity looks different on purpose.

## 1. Fabric shader

The formulas for colour, patterns, opacity and height below were run against the original shader in a browser on 96 combinations and gave the same numbers; the normal, blending and depth parts were read from the source, not measured.

### Vertex data (`MeshData.Extra`, all passed on unchanged and interpolated)
| Name | Size | Meaning |
|---|---|---|
| `aTint` | 3 | main colour, **linear** |
| `aTwo` | 3 | pattern colour, linear |
| `aCut` | 4 | x: distance inside the cutting line in metres, negative = outside (cut away); yzw: seam colour, linear |
| `aF` | 4 | place on the cloth. x, y: direction around the trunk or limb (x = sine, y = cosine side; only the direction counts, 0 = front); z: length along it in metres; w: 0 trunk, 1 leg, 2 arm |
| `aRib` | 1 | 0 … 1, how much a place belongs to a ribbed edge (neckline, cuffs, hem) |

Pass `aF` as 32-bit floats and calculate everything below in `float`, never `half`: the hash takes fractions of large products. On `half` the flowers disappear or flicker.
Interpolate x and y and take the angle per pixel (as below), not per vertex, or there is a smeared stripe at the back. `Sewing.Unseam` has already split the triangles that needed it.

### Constants per fabric
| fab | roughness | sheen | | fab | roughness | sheen |
|---|---|---|---|---|---|---|
| pamut (cotton) | 0.9 | 0 | | pufi (puffer) | 0.5 | 0 |
| bordas (ribbed) | 0.92 | 0.1 | | szovet (woven) | 0.86 | 0.1 |
| kotott (knit) | 0.96 | 0.25 | | sport | 0.62 | 0.1 |
| csavart (cable knit) | 0.96 | 0.25 | | barany (shearling) | 1 | 0.6 |
| farmer (denim) | 0.9 | 0 | | csipke (lace) | 0.85 | 0.1 |
| szaten (satin) | 0.34 | 0.3 | | harisnya (sheer tights) | 0.5 | 0.2 |
| bor (leather) | 0.4 | 0 | | selyem (silk) | 0.45 | 0.2 |
| gyapju (wool) | 0.98 | 0.4 | | | | |

Metalness 0. Sheen is the "Charlie" lobe with roughness 0.5 and colour white × 0.35 × the number above; it takes energy from the base layer: base × (1 − 0.35 × sheen × E(roughness, N·V)). In Unity HDRP use the Fabric (cotton/wool) lobe; in URP it has to be added by hand or left out on phones.
The source also gives an `envMapIntensity` per fabric (`Fabrics.Looks[..].env`). three.js 0.188 ignores it when the reflections come from the scene (`WebGLRenderer.js`, `setProgram`), as they do here, so it was **never visible**. Start without it.

### Shared functions (HLSL; `f` = the interpolated `aF`)
```hlsl
#define T2 6.28318
float  fmodf(float a, float n) { return a - n * floor(a / n); }          // not HLSL fmod: a can be -1
float  fh(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float  fn(float3 x)
{
    float3 i = floor(x), t = frac(x); t = t * t * (3.0 - 2.0 * t);
    return lerp(lerp(lerp(fh(i),                fh(i + float3(1,0,0)), t.x), lerp(fh(i + float3(0,1,0)), fh(i + float3(1,1,0)), t.x), t.y),
                lerp(lerp(fh(i + float3(0,0,1)), fh(i + float3(1,0,1)), t.x), lerp(fh(i + float3(0,1,1)), fh(i + float3(1,1,1)), t.x), t.y), t.z);
}
float  R(float4 f)     { return f.w < 0.5 ? 0.158 : f.w < 1.5 ? 0.092 : 0.058; }          // radius of trunk, leg, arm
float  turn(float4 f)  { return atan2(f.x, f.y); }                                        // -pi … pi, 0 = front
float2 fUV(float4 f)   { return float2(turn(f) * R(f), f.z); }                            // unrolled, metres
float3 fP3(float4 f)   { return float3(normalize(f.xy + 1e-5) * R(f), f.z); }             // on the cylinder: noise without a seam
float  fpx(float4 f)   { return max(fwidth(f.z), length(fwidth(f.xy)) * R(f)) + 1e-6; }   // size of a pixel in metres
float  around(float s, float4 f) { return max(4.0, floor(T2 * R(f) / s + 0.5)); }
float2 cells(float s, float4 f)  { float n = around(s, f); return float2(turn(f) / T2 * n + n, f.z / s); }   // whole number of cells around
float  soft(float s, float px)   { return 1.0 - smoothstep(0.22, 0.6, px / s); }          // fades detail of size s before it flickers
float  rosette(float2 q, float r, float a0) { return length(q) - r * (0.72 + 0.28 * cos((atan2(q.y, q.x) + a0) * 5.0)); }
```

### Colour, in this order
```hlsl
float ap = fpx(f); float3 p = fP3(f);        // derivatives before any clip()
clip(aCut.x);                                // aCut.x < 0 is cut away
float k = 0, k2 = 0, green = 0;              // PATTERN, see below
float3 leaf = pattern == SKOT ? aTwo * 0.35 + 0.35 : lerp(aTwo * 0.55 + float3(0.02, 0.06, 0.01), float3(0.03, 0.14, 0.03), green);
float3 c = lerp(aTint, aTwo, saturate(k));  c = lerp(c, leaf, saturate(k2));
```
Then, by fabric:
```hlsl
// farmer
float w = fn(p * float3(9, 9, 5)), front = f.w > 0.5 ? smoothstep(0.1, 1.0, f.y) : 0.35;
c = lerp(c, c * 0.45 + float3(0.42, 0.5, 0.6) * (0.35 + 0.65 * dot(aTint, 0.6)), front * (0.16 + 0.42 * w));      // worn front
c *= 0.86 + 0.28 * abs(frac((fUV(f).x + fUV(f).y * 0.7) / 0.0019) - 0.5) * 2.0 * soft(0.0019, ap);                // twill
if (f.w > 0.5 && f.w < 1.5) {                                                                                     // side seam of the legs
    float a = abs(abs(turn(f)) - 1.5708) * R(f);
    c *= 1.0 - 0.34 * (1.0 - smoothstep(0.0008, 0.0022 + ap, a));
    c = lerp(c, float3(0.42, 0.22, 0.07), (1.0 - smoothstep(0.0005, 0.0009 + ap, abs(a - 0.004))) * step(0.35, frac(f.z / 0.006)) * 0.55);
}
// gyapju, kotott, csavart
c *= 0.84 + 0.32 * fn(p * 420.0);
// barany
c *= 0.72 + 0.5 * fn(p * 130.0);
```
Then the edge: with flag `t`, `if (aCut.x < 0.0014) c = aCut.yzw;` otherwise `if (aCut.x < 0.0009) c *= 0.82;`. (`dot(aTint, 0.6)` means 0.6 × (r + g + b). `f.y` is taken as interpolated, not normalised; on the meshes made here its length is about 1.)

Opacity:
```hlsl
// csipke: hard cut at 0.5, no alpha to coverage
float2 l = frac(cells(0.013, f)) - 0.5; float la = rosette(l, 0.34, 0), net = min(abs(abs(l.x) - 0.5), abs(abs(l.y) - 0.5));
bool solid = (la < 0 && la > -0.13) || net < 0.07 || length(l) < 0.09 || aCut.x < 0.0035 || ap > 0.0045;   // solid from afar
clip(solid ? 1 : -1);
// harisnya: denser at the outline. N = interpolated normal, V = to the camera
alpha = lerp(0.93, cover, smoothstep(0.05, 0.75, abs(dot(N, V))));
```

### Patterns (`PatternIds`; the number is the place in the list)
`w` below is `ap / cell size`; `q.x += fmodf(floor(q.y), 2) * 0.5` shifts every other row by half a cell.

| No | id | formula |
|---|---|---|
| 0 | sima | nothing |
| 1 | pottyos (dots) | `q = cells(0.03)`, shifted rows; `d = length(frac(q) - 0.5)`; `k = 1 - smoothstep(0.2 - w, 0.2 + w, d)` |
| 2 | csikos (stripes across) | `q = frac(f.z / 0.052)`; `k = smoothstep(0, w, q - 0.3) * (1 - smoothstep(0, w, q - 0.62))` |
| 3 | hajszal (pinstripe) | `q = abs(frac(cells(0.019).x) - 0.5)`; `k = 1 - smoothstep(0.09, 0.09 + w, q)` |
| 4 | kockas (gingham) | `e = smoothstep(0.25 - w, 0.25 + w, abs(frac(cells(0.022)) - 0.5))`; `k = (e.x + e.y) * 0.5` |
| 5 | skot (tartan) | `e = abs(frac(cells(0.085)) - 0.5)`; `a = 1 - smoothstep(0.17 - w, 0.17 + w, e)`; `l = 1 - smoothstep(0.012, 0.012 + w, abs(e - 0.33))`; `k = (a.x + a.y) * 0.42`; `k2 = max(l.x, l.y) * 0.75` |
| 6 | viragos (flowers) | `flower(0.075, 0.3, 0.9)` |
| 7 | aprovirag (small flowers) | `flower(0.034, 0.27, 0.72)` |
| 8 | cseresznye (cherries) | `q = cells(0.058)`, shifted; `u = frac(q) - 0.5`; `d = min(length(u + float2(0.08, 0.08)), length(u - float2(0.09, -0.1))) - 0.075`; `k = 1 - smoothstep(-w, w, d)`; `s = min(abs(u.x - 0.05 + u.y * 0.35), abs(u.x - 0.03 - u.y * 0.4))`; `k2 = (1 - smoothstep(0.01, 0.01 + w, s)) * step(-0.03, u.y) * step(u.y, 0.14)`; `k2 = max(k2, 1 - smoothstep(-w, w, length((u - float2(0.1, 0.14)) * float2(1, 1.9)) - 0.07))`; `green = 1` |
| 9 | csillagos (stars) | `q = cells(0.034)`, shifted; `u = frac(q) - 0.5`; `k = 1 - smoothstep(-w, w, length(u) - 0.17 * (0.68 + 0.32 * cos(atan2(u.y, u.x) * 5 - 1.57)))` |
| 10 | oldalcsik (side stripes) | `a = turn(f)`; `e = (f.w > 0.5 ? abs(a - 1.5708) : min(abs(a - 1.5708), abs(a + 1.5708))) * R(f)`; `k = 1 - smoothstep(0.0032, 0.0032 + ap, abs(abs(e) - 0.011))`; `k = max(k, 1 - smoothstep(0.0032, 0.0032 + ap, e))` |
| 11 | halszalka (herringbone) | `z = abs(frac(cells(0.024).x) - 0.5)`; `k = smoothstep(0.35, 0.65, abs(frac((f.z + z * 0.024) / 0.006) - 0.5) * 2) * 0.32 * soft(0.006, ap)` |

```hlsl
void flower(float s, float r, float dens, float ap, float4 f, inout float k, inout float k2)
{
    float2 q = cells(s, f), c = floor(q); float n = around(s, f), w = ap / s;
    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
    {
        float2 g = c + float2(i, j); float3 h = float3(fmodf(g.x, n), g.y, 3.0); float a = fh(h); if (a > dens) continue;
        float2 d = q - g - (float2(fh(h + 5.1), fh(h + 9.7)) * 0.56 + 0.22); float rr = r * (0.55 + 0.6 * fh(h + 2.3)), l = length(d);
        k  = max(k,  (1 - smoothstep(-w, w, rosette(d, rr, a * 6))) * (0.72 + 0.28 * smoothstep(0, rr, l)));      // petals
        k2 = max(k2,  1 - smoothstep(-w, w, l - rr * 0.22));                                                      // middle
        float b = a * 20, cb = cos(b), sb = sin(b); float2 e = d - float2(cb, sb) * rr * 1.25; e = float2(cb * e.x + sb * e.y, cb * e.y - sb * e.x);
        k2 = max(k2, (1 - smoothstep(-w, w, length(e * float2(1, 2.4)) - rr * 0.42)) * (1 - k) * 0.8);            // leaf
    }
}
```

### Height of the weave, in metres (`px` = `ap`)
| fab | h |
|---|---|
| pamut | `fn(p * 900) * 0.00005 * soft(0.0022, px)` |
| selyem | `fn(p * 24) * 0.0011` |
| szaten | `fn(p * float3(26, 26, 9)) * 0.0016` |
| bordas | `abs(frac(cells(0.0052).x) - 0.5) * 0.0021 * soft(0.0052, px)` |
| kotott | `((0.5 + 0.5 * cos(T2 * x)) * 0.0011 + abs(frac(f.z / 0.0058 + abs(frac(x) - 0.5)) - 0.5) * 0.0011) * soft(0.0075, px) + fn(p * 300) * 0.0003`, with `x = cells(0.0075).x` |
| csavart | `x = (frac(cells(0.05).x) - 0.5) * 2`; `s = 0.23 * sin(f.z * 105)`; `rope = max(0, 0.42 - abs(x - s)) + max(0, 0.42 - abs(x + s))`; `side = abs(x) > 0.66 ? (0.5 + 0.5 * cos(x * 42)) * 0.25 : 0`; `h = rope * 0.0068 + side * 0.004 * soft(0.006, px) + fn(p * 300) * 0.0004` |
| farmer | `abs(frac((fUV.x + fUV.y * 0.7) / 0.0019) - 0.5) * 0.00028 * soft(0.0019, px) + fn(p * 38) * 0.0009` |
| bor | `fn(p * 420) * 0.00028 * soft(0.004, px) + fn(p * 32) * 0.0014` |
| gyapju | `fn(p * 340) * 0.0006 * soft(0.005, px) + fn(p * 120) * 0.0004` |
| barany | `fn(p * 130) * 0.0042 + fn(p * 260) * 0.002` |
| pufi | `fn(p * float3(34, 34, 60)) * 0.0032` |
| szovet | `fn(p * 700) * 0.00012 * soft(0.003, px) + fn(p * 14) * 0.0014` |
| sport | `fn(p * 18) * 0.0011` |
| csipke, harisnya | 0 |

With flag `r`: `h = lerp(h, (0.5 + 0.5 * cos(T2 * cells(0.0062).x)) * 0.0024 * soft(0.0062, px), smoothstep(0.3, 0.6, aRib));`

### Normal from the height
`N` = normal after the back-face flip, `P` = position, both in view space (any one space will do), `face` = +1 front, −1 back.
```hlsl
float3 sx = ddx(P), sy = ddy(P), r1 = cross(sy, N), r2 = cross(N, sx); float dt = dot(sx, r1) * face;
float3 g = sign(dt) * (ddx(h) * r1 + ddy(h) * r2), nn = abs(dt) * N - g;
if (dot(nn, nn) > 1e-20) N = normalize(lerp(N, normalize(nn), 0.85));
```
By calculation (not tried in Unity) the result does not depend on the direction of `ddy` or on mirroring x for Unity's left-handed space, because every sign appears twice. `face` must be the original's front side: Unity's `IS_FRONT_VFACE` after `Convert.cs` has swapped the winding. Use the changed `N` for all light. The opacity of stockings uses the unchanged one.

### Blending and depth
- All but stockings: opaque, depth write on, depth test less-equal. Queue: geometry; lace: alpha test.
- `harisnya`: blended (`SrcAlpha OneMinusSrcAlpha`, alpha channel `One OneMinusSrcAlpha`), **no depth write**. three.js draws such two-sided meshes twice: back faces first, then front faces.
- Shadow pass: the original uses the plain mesh, so neither the cut (`aCut.x < 0`) nor the holes of the lace show in shadows, and stockings cast full ones. A shadow pass with `clip(aCut.x)` is more correct; that would be a (small) change.
- Depth offset: factor 0, units −60 × order. Clothes lie millimetres apart, this decides who wins. See section 3.

## 2. Plain materials
| Material | colour | roughness | metalness | units |
|---|---|---|---|---|
| `trim\|c\|fem\|u` (zips, buckles) | c | 0.28 | 0.75 | u |
| `trim\|c\|gomb\|u` (buttons) | c | 0.42 | 0 | u |
| `trim\|c\|anyag\|u` (ties, cords, bows) | c | 0.85 | 0 | u |
| `papi\|szovet\|id` | texture | 0.5 | 0.08 | −1000 |
| `papi\|epi\|id` | texture | 0.5 | 0.08 | −950 |
| `papi\|arany` | #d6ab4b | 0.42 | 0.45 | −1100 |
| `papi\|klobuk` | #1b1a1e | 0.92 | 0 | 0 |

`c` is an sRGB value. u = −900, or −520 for trims of trousers and skirts (clothing slot `also`).
All opaque, no alpha, no vertex colours. Vestments and trims carry `si`/`sw`; only the two textured ones have UVs that matter.

## 3. Order and depth offsets
`character.ts` picks the order of a fabric like this (rank = place of the garment from the skin outwards):

| Piece | order |
|---|---|
| skirts, sewn pieces | `round(rank) + 2` |
| collars, lapels, hoods (`#kihajto`, `#kapucni`) | `round(rank) + 3` |
| sheer tights | 2 |
| shoe soles (`bor`) | 4 |
| trims of the garment's own cloth | 11 on coats, otherwise 6 |
| headwear | 9 |

"Units" are smallest steps of a 24-bit depth buffer: 1 unit = 2^-24 = 5.96e-8 of the 0 … 1 range. With the near plane n, at distance z that is about `units × 5.96e-8 × z² / n` metres towards the camera: 900 units are 11 mm at 8 m in the game (n = 0.3) and 17 mm at 4 m in the character editor (n = 0.05).
Unity's `Offset 0, -900` means the same only on a 24-bit integer depth buffer. On 32-bit float ones (usual on PC) the step depends on the depth. To get the original distances everywhere, leave `Offset` out and shift the position in the vertex shader (not tried in Unity yet):
```hlsl
#if UNITY_REVERSED_Z
    pos.z += -units * 5.96e-8 * pos.w;      // units is negative: towards the camera
#else
    pos.z += units * 5.96e-8 * 2.0 * pos.w; // OpenGL: -1 … 1
#endif
```
This also needs the same near plane as above, or the number scaled by near / 0.3. Do not shift the shadow pass.

## 4. Quality steps
- PC: as above. Cost is in `fn` (8 hashes; twice for most knits) and in `flower` (9 cells). Pick pattern and fabric with shader keywords, as the original does (one program for each combination of fabric, pattern, trim, rib and cover); do not branch per pixel over all of them.
- Phone: bake each colour combination once with `Fabrics.Paint` and `Fabrics.Relief` (same formulas in C#), or leave out height and sheen first: `soft()` fades most of the height away at the usual distance anyway.
- Baked cloth: `u = atan2(aF.x, aF.y) / 2π + 0.5` per pixel, `v = (aF.z - z0) / len`, separate images for trunk, leg and arm. The jump of u at the back breaks mip selection: sample with derivatives of `aF`, or accept a one-pixel line. The seam colour, the cut and ribbed edges stay in the shader.
