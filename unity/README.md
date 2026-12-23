# Everlife for Unity

The Hungarian life simulator, moved from the browser to Unity 6.7 (`6000.7.1f1`). One project for Windows PCs and phones; so far only the Windows game has been built and played. iPhone needs a Mac to build.

## Play or build
1. Open this folder (`unity` in the repo of the browser game) in Unity Hub (**Add → Add project from disk**). The first time takes several minutes.
2. Press **Play** at the top of Unity.
3. Menu **Everlife → Make the Windows game** or **Make the Android app** makes a finished game in a folder you choose. The Android app is signed with Unity's test key: fine for your own phone, not for Google Play.

If something in the project settings looks wrong, use **Everlife → Set up again**.

## Where things are
Everything is below `Assets/Everlife`:

| Folder | What it holds |
|---|---|
| `Core` | The rules of the game: needs, moods, work, school, family, money, saving. Knows nothing about Unity. |
| `Building` | Walls, roofs, floors, doors and grass as shapes. |
| `People` | Bodies, faces, hair, clothes, movement. |
| `Nature` | Trees, bushes, flowers and the land around the lot as shapes, for the realistic look. |
| `Game` | The running game: camera, daylight, building and buying, menus (`Game/Ui`) as plain descriptions. |
| `Unity` | The only part that talks to Unity: draws all of the above, plays sounds, takes mouse, touch and keys. Starts in `Boot.cs`. |
| `Resources` | Furniture models, patterns, shaders, the tables of the game (`everlife-data`). |
| `Editor` | Setting up the project, making the finished game, taking test pictures. |

`Tools` has the checks that compare this version with the browser game, number by number, and `Tools/PORTING.md` has the rules everything follows.

## Good to know
- Saved games are kept in Unity's data folder for the game, one file each. Save codes copied from the browser game can be pasted in.
- **Picture quality:** `Assets/Everlife/Settings` has three sets: `Valodi` (realistic, for strong PCs: bounced light, reflections, photographed surfaces, detailed furniture), `PC` (as in the browser) and `Telefon` (light). The game picks one by itself; `Everlife.exe -look PC` picks another. The realistic look is in `Unity/RealLook.cs` (light), `RealFinishes.cs` (which photo goes on which surface) and `RealModels.cs` (detailed furniture). Phones leave its pictures (`Resources/Photo`) out.
- The photographed surfaces and the detailed furniture come from Poly Haven (CC0, free for any use). `Tools/get-photos.mjs` and `Tools/get-furniture.mjs` list and fetch them; `Tools/furniture` fits the furniture to the size of the game's own pieces and splits its colours, so the player can still recolour it.
- The plants, the grass, the fields and the mountains of the realistic look are our own work, made by code: `Assets/Everlife/Nature` grows the trees when the game starts, `Tools/nature` paints leaves, bark and turf and shapes the mountains (`Tools/nature/bake.sh -` makes `Resources/Nature` again), `Unity/Greenery.cs` puts plants in place of the simple models and `Unity/Countryside.cs` draws the grass, the woods and the land.
- All text in the game is Hungarian. Only our own or CC0 pictures, sounds and models may be added.

## Unfinished
- **Lamps:** in the realistic look only one of several switched-on lamps lights its surroundings. The two lamps tried alone (night, house 1) both worked, and switching shadows off changes nothing, so the fault is probably where the graphics card adds up several lamps (`LIGHT_LOOP_BEGIN` in the shaders, or Unity's list of lamps per part of the screen) and not in `Unity/RealLook.cs`.
- **Folds in clothes** (`Tools/folds.mjs`, `Shaders/ClothFolds.hlsl`) and **hair made of single hairs** (`People/Hair.Real.cs`, `People/HairSheet.cs`, `Shaders/HairReal.hlsl`) are switched off. To see them, set the variable `EVERLIFE_TRIAL` before starting Unity or the game. The new hair has not been looked at yet.
- **Clothes on top of each other:** some tops show patches of the layer below, for example the mother's in house 1.
- **Android:** the project is set up for it, but no phone version has been built or tried yet.
