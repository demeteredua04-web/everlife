# Textures of the sewn clothes, headwear and vestments

**Nothing has to be exported from the browser.** Everything `fabric.ts`, `trims.ts` and `vestment.ts` show is either calculated per pixel (fabrics, see `SHADERS-clothes.md`) or painted in C# by `Vestments.Paint`. Trims, hems and the klobuk have plain colours.
The pictures of the older ready-made clothes (`Textures/people/*_x0.png` …) belong to `Clothes.cs`/`Person.cs` and are not listed here.

## Vestments: `Pixels Vestments.Paint(material)`
| Material | Size | Drawn |
|---|---|---|
| `papi\|szovet\|romai_feher` | 1024 x 1024 | base #f3ecdc, panel #ead9b0: tendrils, a pillar on the front, a cross on the back, 2 medals |
| `papi\|szovet\|romai_bordo` | 1024 x 1024 | base #7a1f2b, panel #8f2a35: the same |
| `papi\|szovet\|gotikus` | 1024 x 1024 | base #efe6d2, panel #7a1f2b: faint tendrils, one band and medal on each side |
| `papi\|szovet\|felon_arany` | 1024 x 1024 | base #dcc188, panel #c79a3e: tendrils, 49 small medals, a large one on the back |
| `papi\|szovet\|felon_kek` | 1024 x 1024 | base #274b7c, panel #1d3a63: the same |
| `papi\|epi\|felon_arany` | 256 x 1024 | epitrachelion, base #e3cb94 |
| `papi\|epi\|felon_kek` | 256 x 1024 | epitrachelion, base #2c5389 |

- `szovet`: left half = front, right half = back; 512 pixels are 0.75 m on a person 1.72 m tall (it grows with the person).
- Format: RGBA, 8 bits, **sRGB**, alpha always 255. Wrap repeat, trilinear, mipmaps, anisotropy 8. No normal map.
- The **first row is the top** of the picture (v = 1). `Texture2D.SetPixelData`/`LoadRawTextureData` start at the bottom (v = 0), so turn the rows around; do not change the UVs.
- One picture takes about 0.1 to 0.2 s for the large and 0.02 s for the small ones on one PC core. The function keeps nothing: call it on a background thread and keep the result. It is safe to call from several threads.
- `Paint` returns null for every other material name.

## Baked cloth, optional (phones, menu pictures)
`Fabrics.Paint(spec, part, colour, pattern colour, z0, length, w, h)` gives the colour (sRGB + opacity), `Fabrics.Relief(spec, part, z0, length, w, h, ribbed)` a normal map (linear, x along u, y up; alpha = height, 255 = highest). `spec` comes from `Fabrics.Parse(material)`. First row = top here as well.
One picture is one turn around the trunk (0.99 m), a leg (0.58 m) or an arm (0.36 m); u repeats without a seam, v does not (clamp, or choose the full length). For the weave to show, a pixel should be under about 1 mm, for lace under 2 mm.
The normal map is new: the browser game never had one (it takes the slope of the height on screen), so there was nothing to compare it with.
