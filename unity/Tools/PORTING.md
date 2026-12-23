# Porting Everlife to Unity: rules for everyone working on it

**Goal.** Turn the browser game in `..` (TypeScript + three.js, Hungarian life simulator) into a Unity 6 game. This round is a *straight port*: same behaviour, same looks. Later the PC version (target: RTX 3060) gets much richer visuals and the phone version stays light, so keep logic, geometry and engine glue apart, and make detail levels a parameter where the original has one.

**Unity 6000.7.1f1 is installed** (`C:/Program Files/Unity/Hub/Editor`). Everything except `Assets/Everlife/Unity` and `Assets/Everlife/Editor` stays engine-free C# (no `UnityEngine`), so it can be compiled and compared with the browser game in seconds and can run on worker threads. C# 9, .NET Standard 2.1 *and* .NET Framework 4.8 (the quick checks compile with it): no Span-only APIs, no `MathF`, no `HashCode`, no records, no default interface methods.
- `Tools/build-real.sh <project Unity has opened once>`: compiles everything against the real Unity in seconds.
- `Tools/snap.sh <project> <pictures> "jobs"`: starts the game without a window and takes pictures (`Editor/Snap.cs` lists the views).
- `Tools/make-game.sh <project> Win64|Android <folder>`: the finished game.
- `Tools/assemble.mjs <folder>` puts the project together for Unity: models, patterns and pictures go below `Resources`. Work in this folder, never in the assembled copy.

**Light.** Light energies are the browser's divided by pi. Soft light and reflections come from `Unity/RoomLight.cs` (measured from the browser), the film curve from `Shaders/Film.shader`. Shaders for people: vertex channels as in `Unity/PeopleLooks.cs`.

## Layout
| Folder | What | Namespace |
|---|---|---|
| `Assets/Everlife/Core` | rules, engine, world, saves, data | `Everlife.Core` |
| `Assets/Everlife/Geometry` | `V3`, `Quat`, `M4`, `MeshData` (Geo.cs), three.js-identical shapes (Prim.cs) | `Everlife.Geometry` |
| `Assets/Everlife/Building` | walls, floors, roofs | `Everlife.Building` |
| `Assets/Everlife/People` | bodies, hair, clothes, movement (shared types: Contracts.cs) | `Everlife.People` |
| `Assets/Everlife/Nature` | plants and land of the realistic look, engine-free | `Everlife.Nature` |
| `Assets/Everlife/Game` | what the player does: session, build mode, menus as plain data | `Everlife.Game` |
| `Assets/Everlife/Resources` | `everlife-data.json` (all data tables) | |
| `Tools/checks/<piece>` | tests comparing C# with the original | |

Read first: `Core/Js.cs` (JS-identical helpers: Floor, Round, Hypot, Rng, Sort, Pick, Fmt, MixHex, Shade, Smooth, HashStr, and `Map<V>`, an ordered JS-object-like dictionary: a missing key reads as default), `Core/Types.cs`, `Core/Db.cs` (`Db.Obj["agy"]`, `Db.T.PARTS`…), `Geometry/Geo.cs`, and for people `People/Contracts.cs`.

## Rules
1. Only create or change the files your task lists as yours. Never change `..`. If a shared file (Core, Geo.cs, Contracts.cs, Db.cs) has a bug or lacks something, work around it in your own file and report it; do not edit it.
2. Other people are writing other files at the same moment. Compile only what you need, and write output to your own folder: `Tools/build.sh "$LOCALAPPDATA/Temp/ev/<piece>/x.exe" <files/folders>` (Git Bash).
3. Faithful means: same constants, same order of operations, same order and number of random calls. Keep data ids, asset names and all Hungarian player-facing text letter for letter. Code comments in English, short, only where they help.
4. Coordinates stay as in three.js (right-handed, y up, CCW, metres). The Unity adapter converts later.
5. Meshes are `MeshData`; materials are only *named* (`Material = "kind|colour|texture…"`); document the naming at the top of your file.
6. Mind phones: no per-frame allocations in code that runs every frame; cache what the original caches.
7. Test against the original: `Tools/checks/ts.mjs` loads any TypeScript module in Node (run with `..` as current directory; three.js works there, canvas does not, so stub `document` if a module draws textures). Write numbers from the original to a JSON file, compare in a small C# program. Compare vertex/triangle counts, positions, normals, UVs (tolerance about 1e-4), not just "it runs". Cover all variants, not one sample.
8. No downloads, installs, git commits, pushes or publishing. No network use. Start no dev server unless your task says so; stop any process you start.
9. Content rules of the game: text Hungarian; only own or CC0 content; no nudity (a person is never shown without clothes); no yoga or other spiritual content beyond the Christian content that is there.
10. Finish by reporting: files written, what was compared with what result (real numbers), what is missing or unverified, bugs found in shared files. Do not claim what you did not run.

**More data tables:** `everlife-data.json` holds all tables of `src/data/*.ts` under their TypeScript names. Tables missing from `Db.T` (JEWELS, EARS, REGIONS-like lists, CLOTH_COLORS…) are read with `Db.More<MyTables>()`, where `MyTables` is a small class in your own file with fields named like the tables. Functions and tables outside `src/data` you port by hand.
