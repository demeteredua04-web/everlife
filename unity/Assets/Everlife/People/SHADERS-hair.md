# Hair material and jewellery depth settings, for whoever writes the Unity shaders

Written in Unity as `Resources/Shaders/Hair.shader`, `Beard.shader`, `HairLit.hlsl`, `People/HairTexture.cs` and `Unity/HairLook.cs`; this file is the recipe they follow.

Source: `hairMat()` at the end of `src/render/people/hair.ts` (scalp hair, moustache; mesh material `haj`). Beards (`szakall_teljes`, `szakall_hosszu`) and eyebrows are fitted pieces with `tintMat(tex, 'haj')` / `tintMat(tex, 'szor')` from `materials.ts`; that is a different material, see the last section.
All hair of all people shares **one** material and one generated texture pair. Colour comes only from the mesh.

## Mesh inputs (MeshData from `HairMaker`)
| Data | Meaning |
|---|---|
| position, normal | bind pose, metres, three.js space. Normals are not the ribbon's true normals: they are bent towards the sides of the lock and away from the head (`n + b*u*0.6 + rad*0.5`), so keep them, never recalculate |
| UV0 | `x = (column + 0.5 ± 0.49) / 8`; `y` = 0 root … 1 tip (v upwards, as in three.js and Unity) |
| Extra `color` (3) | **linear** RGB, already hair colour × highlights/ombre × root darkening (0.62 at the root to 1.1 at the tip) × layer shade. Values can slightly exceed 1, so store as float/half or clamp; do not store as 8-bit sRGB |
| Extra `si`,`sw` (4) | bones 4 (head) and 2 (chest), weights 0..1 |

Material tint is white, so `albedo = map.rgb(sRGB→linear) * color.rgb`; `alpha = map.a`.

## Textures: 2048 x 512, eight columns of 256 px, generated once (seed `rng(5)`)
Columns: 0,1 dense (`Tomott`) · 2,3 medium (`Kozepes`) · 4,5 sparse (`Ritkas`) · 6 a few hairs (`Szal`) · 7 base on the scalp (cap, tubes, braids).
Work arrays, one value per pixel, y = 0 is the root: `L` = 0.8, `A` = 0, `D` = 0. `r()` is one shared random stream (Js.Rng(5)); the order of calls below matters. For each column c = 0..7:

1. `base = c == 7`; `n = base ? 420 : [230,230,78,78,30,30,10][c]`; `pad = base ? 0 : 7`; clump centres: `count = base ? 1 : c<2 ? 7 : c<4 ? 6 : 5`, each `0.12 + r()*0.76`.
2. If base or c < 2: solid area for `y < 512 * (base ? 0.6 : 0.42)`, `x` from `pad + (base?0:8)` to `256 - pad - (base?0:8)` (exclusive): `A = 1`, `L = 0.76`.
3. For each of the n hairs, in this order: `x0 = r()`; `g` = clump centre nearest to x0 (first one wins ties); `pull = base ? 0 : 0.35 + r()*0.4`; `end = base ? lerp(0.62,1,r()^1.4) : c<2 ? lerp(0.72,1,r()^0.7) : lerp(0.6,1,r()^0.6)`; `start = (c<4 || base) ? 0 : r()*0.12`; `w = (base ? 1.3 : c>3 ? 2.4 : c>1 ? 2.6 : 1.8) + r()*1.6`; `l = 0.8 + r()*0.2`; `f1 = r()*6.28`; `am = (base ? 0.004 : 0.012) * (0.4 + r())`. (Where a branch is not taken, `r()` is not called.)
   For `y = floor(start*512); y < end*512`: `v = y/512`; `u = lerp(x0, g, pull*smooth(0.35,1,v)) + sin(v*5+f1)*am`; `px = pad + u*(256 - 2*pad - 1)`; `ww = w*(0.45 + 0.55*smooth(end, end-0.18, v))`; for `dx = -ceil(ww)..ceil(ww)`: `x = round(px)+dx`, skip if `x < pad` or `x >= 256-pad`; `d = |x-px|/ww`, skip if `d > 1`; `A = 1`, `L = l*(1 - d*d*0.1)`, `D = (x-px)/ww`. Later hairs overwrite earlier ones. `smooth(a,b,v)` is `Js.Smooth` and also works with a > b.

`map` (sRGB): RGB = `L*255`, A = `A*255` (so alpha in level 0 is only 0 or 1). `normalMap` (linear, plain RGB, not DXT5nm): `R = 127.5 + D*70`, `G = 127`, `B = 235`, `A = 255`. Values are clamped and rounded to 8 bits. Row y = 0 is at v = 0 (no flip).
RGB is filled in everywhere, also where alpha is 0 (0.8 grey): keep it, otherwise mipmaps get dark or bright fringes. Sampler: clamp, trilinear, mipmaps, anisotropy 8. Plain box mipmaps; the original does **not** preserve alpha coverage. Compression is new: if used, check the alpha edge.

## Lighting inputs
Metallic/rough standard PBR (three.js `MeshStandardMaterial`): roughness 0.58, metalness 0, environment light × the scene's `environmentIntensity` only (0.35 at start, changes with the time of day in `stage.ts`; 0.45 in the character editor), normal map strength `(0.16, 0.16)` applied to `n.xy` after `n = tex*2-1`, before normalising. The source also says `envMapIntensity: 0.22`, but three.js r188 ignores a material's own value when the environment comes from the scene (`WebGLRenderer.js`, `setProgram`), so 0.22 was never visible; the same goes for the 0.7 in `tintMat`. No tangents in the mesh: three.js derives them from screen derivatives of position and UV (`dFdx/dFdy`); do the same or use the U direction.

**Two sided** (`DoubleSide`, no culling): on back faces three.js negates the interpolated normal before the normal map. The hair relies on it.

Then, after the normal map, all in view space, V = unit vector from the surface to the camera:
```
N = normalize( N + V * max( 0, 0.42 - dot(N, V) ) );
```
This stops ribbons seen edge-on from going black. Use this N for direct light, ambient and reflections alike.
Casts and receives shadows; the shadow pass uses the same map, two sided, but cuts at alpha **0.5** (`WebGLShadowMap.js` does that for every material with alpha to coverage), a little thinner than the visible 0.3.

## Alpha, blending, depth
- Alpha **test**, not transparency: opaque queue, depth write on, depth test less-equal, no sorting, no depth offset. Order against skin and hats does not matter; the depth buffer decides. Locks are drawn in mesh order (scalp cap first), which matters only through depth.
- `alphaTest = 0.3` with `alphaToCoverage`. In three.js r188 that means, with or without MSAA: `a = smoothstep(0.3, 0.3 + fwidth(a), a); if (a == 0) discard;`. With MSAA the resulting `a` becomes sample coverage; without it the pixel is simply drawn whole. (`fwidth` is taken of the alpha read from the texture.)
- Blend is explicitly `One, Zero` for colour and `One, One` for alpha. It only exists because the web page has a transparent canvas: coverage alpha must not make the picture see-through. In Unity: `Blend One Zero, One One` for portraits/thumbnails rendered into a texture with alpha, otherwise plain opaque.

Unity state in short: `Queue=AlphaTest`, `Cull Off`, `ZWrite On`, `ZTest LEqual`, `AlphaToMask On`, `Blend One Zero, One One`.

Phone: MSAA 4x keeps the alpha-to-coverage look; without it use the plain cut. The normal map contributes little (0.16) and can be dropped first. Alpha-tested overdraw is the main cost, so lower `detail` before touching the shader.

## Jewellery
Plain PBR; colours, roughness, metalness and clearcoat are listed by material name at the top of `Jewel.Pieces.cs`. Depth offset: factor 0, units −1000 (metal, pearl), −1010 (black stone, so it wins over its own setting), −850 (stole), 0 (rings). In Unity do not use ShaderLab's `Offset`: on a 32-bit float depth buffer its units are other distances. `Nearer()` in `Resources/Shaders/HairLit.hlsl` shifts the vertex by the original's 24-bit units instead (property `_DepthUnits`). URP's own Lit shader has no depth offset, so jewellery made with it has none.
`gyuru-kristaly` is flat shaded: normal = `normalize(cross(dFdx(viewPos), dFdy(viewPos)))`, ignoring the mesh normals. Rings: all their triangles are wound inwards while the normals point outwards (measured, in the original as well), because the original places them with a mirroring matrix. The browser therefore culls the near side and shows the inside of the far side. Culling off with the mesh normals **not** flipped on back faces shows them as they were meant.

## Beards (`tintMat`, kind `haj`), for reference
Written by the clothing side for cloth; the hair branch differs as follows. Inputs: `aTint` (3, linear colour), `aHi` (4: highlight colour and strength; never filled, see note), texture R = brightness, G = alpha.
```
c  = aTint;  t = tex.r
c  = lerp(c, aHi.rgb, aHi.a * smoothstep(0.55, 0.78, t))
gv = pow(t / 0.588, 0.55)
c  = c * min(gv, 3) + 0.012 * gv ;  alpha = tex.g          // alpha test 0.24, alpha to coverage
```
Roughness 0.88, specular intensity 0.12, sheen 0.1 (white, roughness 0.4), bump from the same texture × 0.08, two sided **without** flipping the normal on back faces, then `d = dot(N,V); if (d < 0.22) N = normalize(N + V*(0.22 - d))`.
Eyebrows (`szor`): no `aHi`; `gv = max(pow(t/0.588, 1.1), 0.55)`; roughness 0.52, specular 0.55, sheen 0.25, bump × 0.7; blended (`transparent`), no depth write, alpha test 0.04, units −120.
Note (read from the code, not seen on screen): no mesh ever sets `aHi`, and an attribute without data reads (0,0,0,1) in WebGL, so beards go to black where `t > 0.78` and partly from 0.55. If beards look too light in Unity, this may be why; `aHi = (0,0,0,1)` gives the same numbers.
