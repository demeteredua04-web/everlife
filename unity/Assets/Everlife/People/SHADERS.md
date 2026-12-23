# Shaders of people: skin, eyes, teeth, lashes, brows, beards, ready-made clothes, blanket, held things

For whoever writes the Unity shaders. Sources: `materials.ts`, `lashes.ts`, `data.ts` (textures) in `src/render/people/`, `character.ts`, three.js 0.188.
Everything here was **read from the source, not measured in a browser**, except where noted. The material names are listed at the top of `Person.cs`.

| Material name | Described in |
|---|---|
| `bor`, `szem\|…`, `fog`, `szemuveg\|…`, `pilla\|…`, `festett\|…`, blanket, held things | this file |
| `haj` | `SHADERS-hair.md` |
| `szovet\|…`, `trim\|…`, `papi\|…` | `SHADERS-clothes.md` |
| `ekszer-…`, `gyuru-…`, `stola` | list at the top of `Jewel.Pieces.cs`, depth in `SHADERS-hair.md` |

## 1. Common to all of them

- Metallic/rough PBR: GGX, F0 = 0.04 × specular intensity, F90 = specular intensity (1 unless given), metalness 0 unless given. Tone mapping ACES filmic, exposure 0.82. The canvas uses MSAA.
- Colours in material names are sRGB hex; turn them into linear. `aTint`, `aCut.yzw` are **already linear**. Values may exceed 1 (skin colour, long beards): keep them as floats.
- **Skinning**: 4 bones. `Extra "si"` = bone numbers (0–18 `Skeleton.Bones`, 19 left eye, 20 right eye), `Extra "sw"` = weights 0…1. The bind pose is a plain shift: inverse bind matrix of a bone = translation by minus its joint (`Rig.Bind`). `Rig.Skin` gives the finished matrices.
- **Face and grip** (`PersonPart.morphs`): `position += Σ Rig.Face[i] × morphs[i]`, before skinning. Order: blink, smile, sad, open mouth, grip left, grip right. Face parts have the first 4, body and rings all 6. Only positions move; the original does not bend the normals either.
- **Depth offset** = `order` × −60 units, factor 0 (`Offset 0, -60*order`). It decides which of two layers a millimetre apart is seen. "Units" are the smallest depth steps, so the same number is another distance on a 32-bit float buffer than on the web's 24-bit one: tune by eye together with the numbers in `SHADERS-clothes.md`. In Unity it can be replaced by moving the vertex towards the camera in clip space.
- Parts are drawn in the order of `Person.parts`. It only matters for the blended ones (brows, sheer stockings, glasses).
- `envMapIntensity` appears in the source for many materials. three.js 0.188 ignores it when reflections come from the scene (`WebGLRenderer.js`, `setProgram`), which is the case here. It was never visible; start without it.
- **Bump** means: the texture's red channel is a height. With `h = scale × tex.r`: `dBx = h(uv + ddx(uv)) − h(uv)`, `dBy = h(uv + ddy(uv)) − h(uv)`; `X = normalize(ddx(viewPos))`, `Y = normalize(ddy(viewPos))`; `R1 = cross(Y, N)`, `R2 = cross(N, X)`, `det = dot(X, R1) × (front face ? 1 : −1)`; `N' = normalize(|det| × N − sign(det) × (dBx × R1 + dBy × R2))`. X and Y are normalised, so the strength changes with distance to the camera. A normal map baked from the same height at one typical distance is cheaper and steadier.

## 2. Textures

The files of people are `.webp` pictures. If `info.json` has `a: 1` for a picture, the **left half is the picture and the right half its opacity** (red channel), so the real width is half.

| Used as | How it is made |
|---|---|
| grey (`festett`) | `SkinPaint.Grey(picture, alpha, …)`: R = red channel of the left half; if there is opacity, G = red channel of the right half × 1.12, at most 255. **Linear** data, no sRGB. Rows are stored from the bottom up |
| colour (`fog`, `szemuveg`, `szem`) | `SkinPaint.Coloured(picture, alpha)`: RGB (sRGB), A = red channel of the right half, or 255 |
| skin | painted for each person: `SkinPaint.Take(appearance, stage, size, pictures)`, sRGB, opaque. 1024 for ordinary people, 2048 in the editor. Give it back with `SkinPaint.Release(key)` |
| iris | `SkinPaint.Iris(picture "szem", colour)`, one per eye colour |

All: repeat, trilinear with mipmaps, anisotropy 4 (skin 8). While a picture loads the original shows R = 200 for clothes, (150, 0) for pictures with opacity, `#bebebe` for skin. `v` runs upwards, as in Unity.

## 3. Skin, `bor`

```
albedo   = Person.skinColor × skin.rgb                      // skinColor: linear tone × 0.9 / (190/255)^2.2, may exceed 1
N        = bump(vertexNormal, skin.r, 0.55)                 // skin.r is read from the sRGB picture, so it is the LINEAR red value
rim      = pow(1 − |dot(V, vertexNormal)|, 2.2)             // vertex normal, not the bumped one
emission = albedo × (0.16, 0.06, 0.035) × (0.25 + rim)      // warm light through the edges; not multiplied by any light
```
Roughness 0.56, specular intensity 0.55. Opaque, back faces culled, casts and receives shadows, no depth offset.
The emission is unlit, so skin glows a little in the dark. That is faithful; for the PC version replace it by real subsurface scattering (HDRP: Diffusion Profile, warm red, about 1 cm) and leave the emission out.
Triangles that clothes certainly cover are missing from the mesh (`Uncovered`). **Never show the skin mesh without its clothes**: hide or show a person as a whole, and do not fade clothes separately.

## 4. Eyes `szem|#rrggbb`, teeth `fog`, glasses `szemuveg|picture`, lashes `pilla|#rrggbb`

| | albedo | roughness | metal | other |
|---|---|---|---|---|
| eyes | iris picture | 0.16 | 0 | clearcoat 1, clearcoat roughness 0.03; back faces culled |
| teeth | colour picture `fog` | 0.32 | 0 | back faces culled |
| glasses | colour picture | 0.25 | 0.2 | alpha blended (`SrcAlpha, OneMinusSrcAlpha`), depth write **on**, two sided, alpha below 0.04 cut |
| lashes | the colour | 0.7 | 0 | opaque, two sided; real geometry, no picture (UV is zero) |

None of them casts shadows; all receive them. Teeth and lashes are marked `fine`: the original hides them when the person is far (`Actor.Fine`).
Lashes are thinner than a pixel from a few metres on: without MSAA or TAA they flicker, so switch `fine` parts off earlier on phones.

## 5. Ready-made clothes, brows, beards: `festett|picture|kind|cut|order|plain`

One shader with variants. Inputs: `aTint` (3), with `cut` = 1 also `aCut` (4: x = distance from the trimmed edge in metres, negative = cut away; yzw = colour of the hem), the grey picture (or `-`: none).

```
c = aTint;  a = 1
if picture:
    t = tex.r
    if plain: t = lerp(0.784, tex(uv, mip bias +6).r, 0.35)   // printed pattern blurred away, only broad light and shade stay
    if haj:   c = lerp(c, 0, smoothstep(0.55, 0.78, t))        // see the note on aHi below
    g = pow(t / P, Q);  if szor: g = max(g, 0.55)
    c = c × min(g, 3)  + (haj or szor ? 0.012 × g : 0)
    if picture has opacity: a = tex.g
if cut:
    if aCut.x < 0: discard
    if aCut.x < 0.0011: c = aCut.yzw                           // 1.1 mm wide hem, replaces the colour completely
```

| kind | P | Q | roughness | specular | sheen | bump | two sided normals |
|---|---|---|---|---|---|---|---|
| `ruha` cloth | 0.784 | 2.2 | 0.88 | 1 | – | 0.9 | flipped on back faces |
| `selyem` shiny cloth | 0.784 | 2.2 | 0.5 | 1 | – | 0.9 | flipped |
| `cipo` shoes | 0.784 | 2.2 | 0.45 | 1 | – | 0.9 | flipped |
| `szor` brows | 0.588 | 1.1 | 0.52 | 0.55 | 0.25 | 0.7 | **not** flipped |
| `haj` beards | 0.588 | 0.55 | 0.88 | 0.12 | 0.1 | 0.08 | **not** flipped |

Sheen is white, roughness 0.4. All are drawn two sided. Bump reads the same grey picture; with `plain` = 1 or no picture there is **no** bump.
Brows and beards, after bump: `d = dot(N, V); if (d < 0.22) N = normalize(N + V × (0.22 − d))`, so cards seen edge-on do not go black.

Opacity:
- `szor`: blended (`SrcAlpha, OneMinusSrcAlpha`), **no depth write**, alpha below 0.04 cut. Order 2, casts no shadow.
- others with an opacity picture or `cut` = 1: alpha test with alpha to coverage, threshold 0.5 (beards 0.24): `a = smoothstep(T, T + fwidth(a), a); if (a == 0) discard;`, depth write on, `AlphaToMask On`. The `aCut` edge itself is a hard discard.
- the rest: plain opaque.

Shadows: the original's shadow pass knows neither `aCut` nor the green channel (it reads `.a`, which is 1 in a two-channel texture), so shadows come from the whole, uncut mesh. Cutting them properly in Unity is an improvement, not a deviation to worry about.

`aHi`: the original's beard shader also reads a highlight colour `aHi` that no mesh supplies. WebGL then gives (0,0,0,1), so the lightest hairs of beards turn **black**, as written above. That looks like an oversight in the original. Leaving the line out gives lighter, softer beards; compare both on screen before deciding.

Orders in use: beard 0, brows 2, ready-made and simple tight clothes `round(rank) + 2`, +1 for some upper layers.

## 6. Blanket

`Person.Drape(rig)` gives a grid in the space of the person. Colour = `AnimState.blanket` (hex), roughness 0.95, two sided with flipped normals, opaque, casts and receives shadows. Not skinned: it is made for the pose at the moment of falling asleep.

## 7. Held things (`Props`)

Names are `kind|#rrggbb`, the same materials as furniture:

| kind | roughness | metal | other |
|---|---|---|---|
| `matt` | 0.85 | 0 | |
| `fenyes` | 0.18 | 0 | |
| `fem` | 0.3 | 0.75 | |
| `fa` | 0.62 | 0 | colour × wood picture (`woodTex`) |
| `szovet` | 0.95 | 0 | bump `fabricBump` × 0.6. **Not** the `szovet\|fab\|…` of clothes: that name has six fields, this one two |
| `level` | 0.8 | 0 | two sided |
| `viz` | 0.06 | 0.15 | blended, opacity 0.82, casts no shadow |
| `feny` | 0.7 | 0 | two sided, emission `#ffd9a0`; 0.05 in daylight, raised with the lamps in the evening |

## 8. PC and phone

PC (RTX 3060 class): real subsurface scattering for skin, a parallax cornea over the iris, `detail` 1, skin at 2048, contact shadows. Phone: skin without bump and emission in one texture lookup plus lighting, no clearcoat, `Person.Build(detail: 0.4)`, skin at 512, no `fine` parts beyond a few metres. These are suggestions; none has been tried.
