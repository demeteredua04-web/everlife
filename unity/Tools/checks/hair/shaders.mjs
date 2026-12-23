// Compiles the passes of a hand-written URP shader with Microsoft's fxc (Windows SDK) against stand-ins for URP: names and signatures only, as read in the
// 6000.7/staging branch of Unity's Graphics repository (URP 17.7). Finds typing mistakes and wrong calls; Unity itself is the real test.
// Usage: node shaders.mjs [--real] <file.shader> ...
// --real: against the URP package of the installed Unity instead of the stand-ins (nothing is changed there), with more keyword sets. Still not Unity's own compiler, and only Direct3D 11.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmdirSync, symlinkSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { tmpdir } from 'node:os';
const real = process.argv.includes('--real'), files = process.argv.slice(2).filter(x => x !== '--real'), UNITY = 'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Resources/PackageManager/BuiltInPackages';
const kits = 'C:/Program Files (x86)/Windows Kits/10/bin', fxc = readdirSync(kits).map(v => join(kits, v, 'x64/fxc.exe')).filter(existsSync).pop(), tmp = join(tmpdir(), 'ev/hair', real ? 'shaders-real' : 'shaders'), lib = join(tmp, 'Packages/com.unity.render-pipelines.universal/ShaderLibrary');
mkdirSync(real ? tmp : lib, { recursive: true }); if (real && !existsSync(join(tmp, 'Packages'))) symlinkSync(UNITY, join(tmp, 'Packages'), 'junction'); if (real) process.on('exit', () => rmdirSync(join(tmp, 'Packages'))); // takes away the link only: nothing may ever clean this folder through it if (!fxc) throw new Error('no fxc');
const core = `#ifndef STUB_CORE
#define STUB_CORE
#define UNITY_REVERSED_Z 1
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
#define TEXTURE2D(t) Texture2D t
#define SAMPLER(s) SamplerState s
#define SAMPLE_TEXTURE2D(t, s, uv) t.Sample(s, uv)
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#define FRONT_FACE_TYPE bool
#define IS_FRONT_VFACE(VAL, FRONT, BACK) ((VAL) ? (FRONT) : (BACK))
#if defined(_CLUSTER_LIGHT_LOOP)
#define USE_CLUSTER_LIGHT_LOOP 1
#undef _ADDITIONAL_LIGHTS_VERTEX
#else
#define USE_CLUSTER_LIGHT_LOOP 0
#endif
#ifdef _EXPOSURE
#define URP_LIGHT_ACCUM3 float3
#define URP_LIGHT_ACCUM4 float4
#else
#define URP_LIGHT_ACCUM3 half3
#define URP_LIGHT_ACCUM4 half4
#endif
cbuffer Stub { float4x4 M, VP; float4 stubA; float3 eye; float _AlphaToMaskAvailable; };
struct InputData { float3 positionWS; float4 positionCS; float3 normalWS; half3 viewDirectionWS; float4 shadowCoord; half fogCoord; URP_LIGHT_ACCUM3 vertexLighting; URP_LIGHT_ACCUM3 bakedGI; float2 normalizedScreenSpaceUV; half4 shadowMask; half3x3 tangentToWorld; float preExposureMultiplier; };
struct SurfaceData { half3 albedo; half3 specular; half metallic; half smoothness; half3 normalTS; half3 emission; half occlusion; half alpha; half clearCoatMask; half clearCoatSmoothness; };
float3 TransformObjectToWorld(float3 p) { return mul(M, float4(p, 1)).xyz; }
float3 TransformObjectToWorldNormal(float3 n, bool normalize_ = true) { return mul((float3x3)M, n); }
float4 TransformWorldToHClip(float3 p) { return mul(VP, float4(p, 1)); }
half3 GetWorldSpaceNormalizeViewDir(float3 p) { return normalize(eye - p); }
float2 GetNormalizedScreenSpaceUV(float2 p) { return p * stubA.xy; }
float2 GetNormalizedScreenSpaceUV(float4 p) { return p.xy * stubA.xy; }
float GetPreExposureMultiplier() { return stubA.z; }
URP_LIGHT_ACCUM3 ClampExposed(URP_LIGHT_ACCUM3 c) { return c; }
#if defined(_ALPHATEST_ON)
bool IsAlphaToMaskAvailable() { return _AlphaToMaskAvailable != 0.0; }
#endif
#endif
`, lighting = `#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
bool MainLightShadowsAvailable() { return stubA.w > 0; }
float4 TransformWorldToShadowCoord(float3 p, bool isSurfaceTypeTransparent) { return float4(p, isSurfaceTypeTransparent); }
float3 ApplyShadowBias(float3 p, float3 n, float3 l) { return p + n * dot(n, l); }
float4 ApplyShadowClamping(float4 cs) { return cs; }
half3 SampleSH(half3 n) { return n * 0.5 + 0.5; }
URP_LIGHT_ACCUM3 VertexLighting(float3 p, half3 n) { return n; }
URP_LIGHT_ACCUM4 UniversalFragmentPBR(InputData d, SurfaceData s, bool isSpecularSetup, bool useSpecularHighlights, bool useAlphaPremultiply, bool useClearCoat, bool receiveShadows, bool isSurfaceTypeTransparent, bool useEnvironmentReflections)
{ return half4(s.albedo * d.bakedGI + s.specular * s.smoothness * useEnvironmentReflections + d.shadowCoord.xyz + d.vertexLighting + dot(d.normalWS, d.viewDirectionWS) + d.normalizedScreenSpaceUV.x, s.alpha); }
`;
if (!real) { writeFileSync(join(lib, 'Core.hlsl'), core); writeFileSync(join(lib, 'Lighting.hlsl'), lighting);
writeFileSync(join(lib, 'DistanceFog.hlsl'), 'half3 BlendDistanceFog(half3 c, float4 cs) { return c * cs.z; }\n#ifdef _EXPOSURE\nfloat3 BlendDistanceFog(float3 c, float4 cs) { return c * cs.z; }\n#endif\n');
writeFileSync(join(lib, 'PackNormalsTexture.hlsl'), 'half3 PackNormalWSToTexture(half3 n) { return n; }\n'); }
let bad = 0, done = 0;
for (const file of files) {
  const s = readFileSync(file, 'utf8').replace(/\r/g, ''), shared = s.match(/HLSLINCLUDE\n([\s\S]*?)ENDHLSL/)[1]; if ((s.match(/{/g) ?? []).length !== (s.match(/}/g) ?? []).length) { console.log(basename(file), 'braces do not match'); bad++; }
  const props = [...s.match(/Properties\s*{([\s\S]*?)\n    }/)[1].matchAll(/(_\w+)\s*\("[^"]*",\s*([^)]+\)?)\)\s*=/g)].map(m => m[1]), block = shared.match(/CBUFFER_START\(UnityPerMaterial\)([\s\S]*?)CBUFFER_END/)[1];
  console.log(basename(file), 'properties outside the material block (textures and states only, please):', props.filter(p => !new RegExp(p + '\\b').test(block)).join(' ')); if ((s.match(/CBUFFER_START/g) ?? []).length !== 1) { console.log('more than one material block'); bad++; }
  for (const m of s.matchAll(/Name "(\w+)"[\s\S]*?HLSLPROGRAM\n([\s\S]*?)ENDHLSL/g)) {
    const code = m[2], lines = [...code.matchAll(/#pragma multi_compile\w* (.*)/g)].map(x => x[1].trim().split(/\s+/)), v = code.match(/#pragma vertex (\w+)/)[1], f = code.match(/#pragma fragment (\w+)/)[1]; let sets = [[]]; const pick = real ? /_LITE|_BROWS|_CLUSTER|SHADOWS_CASCADE|SHADOWS_SCREEN|LIGHTS_VERTEX|_PUNCTUAL|NORMALS_OCT/ : /_LITE|_BROWS|_CLUSTER|_EXPOSURE|LIGHTS_VERTEX|_PUNCTUAL/;
    for (const l of lines) { const keep = l.filter(k => pick.test(k)); if (keep.length) sets = sets.flatMap(x => [x, ...keep.map(k => [...x, k])]); }
    if (real && m[1] === 'ForwardLit') sets.push(['_MAIN_LIGHT_SHADOWS_CASCADE', '_CLUSTER_LIGHT_LOOP', '_ADDITIONAL_LIGHTS', '_ADDITIONAL_LIGHT_SHADOWS', '_SHADOWS_SOFT', '_REFLECTION_PROBE_BLENDING', '_REFLECTION_PROBE_BOX_PROJECTION', '_REFLECTION_PROBE_ATLAS', '_SCREEN_SPACE_OCCLUSION', '_LIGHT_FALLOFF_QUADRATIC', 'FOG_EXP2'], ['_MAIN_LIGHT_SHADOWS', '_ADDITIONAL_LIGHTS', '_ADDITIONAL_LIGHT_SHADOWS', '_SHADOWS_SOFT_HIGH', 'FOG_LINEAR', '_EXPOSURE'], ['_MAIN_LIGHT_SHADOWS', '_ADDITIONAL_LIGHTS', '_SHADOWS_SOFT_LOW', 'FOG_LINEAR', '_LITE']);
    const src = join(tmp, basename(file) + '.' + m[1] + '.hlsl'); writeFileSync(src, (shared + code).replace(/^\s*#pragma .*$/gm, '').replace(/^\s*#include_with_pragmas.*$/gm, '').replace(/#include "(?!Packages)([^"]+)"/g, (_, n) => `#include "${resolve(dirname(file), n).replace(/\\/g, '/')}"`));
    let sizes = [];
    for (const set of sets) for (const [stage, entry] of [['vs_5_0', v], ['ps_5_0', f]]) {
      done++; try {
        const run = (exe, args) => execFileSync(exe, args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 1 << 26 }), D = l => l.flatMap(d => ['/D', d]); let from = src, on = set.map(k => k + '=1');
        // Unity preprocesses before it calls fxc, whose own preprocessor cannot read URP's headers; dxc does that part here
        if (real) { from = src + '.i'; run(fxc.replace('fxc.exe', 'dxc.exe'), ['-nologo', '-T', stage.replace('5_0', '6_0'), '-P', '-Fi', from, '-I', tmp, ...D([...on, 'SHADER_API_D3D11=1', 'UNITY_COMPILER_HLSL=1', 'SHADER_API_DESKTOP=1', 'UNITY_VERSION=60000701', 'SHADER_TARGET=50', 'UNITY_UV_STARTS_AT_TOP=1', stage[0] === 'v' ? 'SHADER_STAGE_VERTEX=1' : 'SHADER_STAGE_FRAGMENT=1']).map(x => (x === '/D' ? '-D' : x)), src]); writeFileSync(from, readFileSync(from, 'utf8').replace(/^\s*#pragma (?!pack|warning).*$/gm, '')); on = []; }
        const o = run(fxc, ['/nologo', '/T', stage, '/E', entry, ...(real ? ['/Gec'] : ['/WX', '/I', tmp]), ...D(on), from]); if (stage[0] === 'p') sizes.push(+(o.match(/Approximately (\d+) instruction/)?.[1] ?? 0)); }
      catch (e) { bad++; console.log(m[1], stage, set.join(' '), '\n' + String(e.stderr || e.message).split('\n').filter(x => !/warning/.test(x)).slice(0, 6).join('\n')); }
    }
    console.log(' ', m[1], sets.length, real ? 'keyword sets, fragment instructions' : 'keyword sets, own fragment instructions', Math.min(...sizes), 'to', Math.max(...sizes));
  }
}
console.log(done, 'compiled,', bad, 'problems'); process.exitCode = bad ? 1 : 0;
