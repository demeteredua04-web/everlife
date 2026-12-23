// Colour pass of Cloth.shader, for both of its halves. CLOTH_FOLDS: with folds (realistic look).
Varyings LitVertex (Attributes a)
{
    Varyings o = (Varyings)0; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), _DepthUnits); o.normal = TransformObjectToWorldNormal(a.normal); o.f = a.f; o.cut = a.cut; o.two = float4(a.two.xyz, a.rib.x); o.color = a.color.rgb;
#ifdef CLOTH_FOLDS
    o.fold = a.fold;
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    o.lamps = VertexLighting(o.ws, o.normal);
#endif
    return o;
}
half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
{
    Spot s = MakeSpot(i.f); float edge = max(fwidth(i.cut.x), 1e-6), face = IS_FRONT_VFACE(side, 1.0, -1.0); half alpha = 1; half3 v = GetWorldSpaceNormalizeViewDir(i.ws); float3 n = normalize(i.normal) * face; bool sheer = _Cover > 0;
    // the cutting line: with MSAA spread over one pixel, otherwise a plain cut
    if (!sheer && IsAlphaToMaskAvailable()) { alpha = saturate(i.cut.x / edge + 0.5); clip(alpha - 0.001); } else clip(i.cut.x);
    [branch] if (_Lace > 0.5) clip(Lace(s, i.cut.x) - 0.5);
    if (sheer) alpha = lerp(0.93, _Cover, smoothstep(0.05, 0.75, abs(dot(n, v)))); // stockings look denser at the outline
#ifdef CLOTH_FOLDS
    Folds k = FoldLook(i.f, i.fold); half3 c = ClothColour(s, i.color, i.two.xyz, i.cut, k); n = Folded(i.ws, n, i.f, k, ClothHeight(s, i.two.w), face);
#else
    half3 c = ClothColour(s, i.color, i.two.xyz, i.cut);
    #ifndef _LITE
    n = Relief(i.ws, n, ClothHeight(s, i.two.w), face);
    #endif
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half3 lamps = i.lamps;
#else
    half3 lamps = 0;
#endif
    half4 o = Shade(i.ws, i.cs, lamps, n, v, c, 0, _Smoothness, _Sheen, alpha, sheer); return sheer ? Veil(o.rgb, c, alpha) : o;
}
