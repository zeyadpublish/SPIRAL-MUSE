# Phase 1 Core Sketchfab Processing Report (Batch 1)

Date: 2026-12-20. Blender 5.2.5 LTS via MCP (mcp-for-blender 2.6.7), safe mode ON, telemetry off, localhost only. Inspection + normalization + FBX export only; no animation retargeting yet. Zips extracted to `Assets_Raw/Core/_extracted/<AssetID>/` (animations to `Assets_Raw/Animations/_extracted/`). Wrench zip contained a RAR5 archive; no unrar/7z on VM, so official 7-Zip 25.01 standalone was placed user-level in `~/workspace/tools/7zip/` (no system packages) and extracted `tools_pipe_wrench.FBX` successfully.

## Core assets

| Asset | Objects | Tris before -> after | Dims before (m) | Dims after (m) | Armature/bones | Clips | Materials/Images | Exported FBX (bytes) |
|---|---|---|---|---|---|---|---|---|
| CORE_Char_Archer | 45 | 52860 -> 32272 | 132.5802 x 32.0235 x 138.409 | 0.7184 x 0.1735 x 0.75 | Object_5 (56 bones) | Armature|ArmatureAction.001 | 8/7 | Assets/Models/Core/CORE_Char_Archer.fbx (3,383,084) |
| CORE_Char_Tinkerer | 17 | 66130 -> 39999 | 0.7868 x 0.4501 x 1.9707 | 71.3967 x 23.4299 x 125.06 | transform3 (100 bones) | - | 20/30 | Assets/Models/Core/CORE_Char_Tinkerer.fbx (19,404,732) |
| CORE_Tool_BowArrow | 16 | 1260 -> 1260 | 8.2049 x 59.4905 x 102.095 | 0.0563 x 0.4079 x 0.7 | Object_4 (8 bones) | Take 001 | 2/2 | Assets/Models/Core/CORE_Tool_BowArrow.fbx (616,668) |
| CORE_Tool_Wrench | 1 | 960 -> 960 | 0.1215 x 0.4955 x 0.0387 | 0.1104 x 0.45 x 0.0351 | - | - | 1/3 | Assets/Models/Core/CORE_Tool_Wrench.fbx (505,116) |
| CORE_Tool_Umbrella | 6 | 1364 -> 1364 | 3.2042 x 3.7842 x 1.7247 | 0.7621 x 0.9 x 0.4102 | - | - | 4/0 | Assets/Models/Core/CORE_Tool_Umbrella.fbx (82,924) |
| CORE_Tool_Flashlight | 9 | 2536 -> 2536 | 0.4045 x 0.0725 x 0.0725 | 0.25 x 0.0448 x 0.0448 | - | - | 1/4 | Assets/Models/Core/CORE_Tool_Flashlight.fbx (12,760,108) |
| CORE_Prop_Lantern | 5 | 7566 -> 7566 | 21.7672 x 28.306 x 31.6887 | 0.2404 x 0.3126 x 0.35 | - | - | 1/4 | Assets/Models/Core/CORE_Prop_Lantern.fbx (36,197,580) |
| CORE_Prop_Crate | 3 | 4150 -> 4150 | 0.0409 x 0.0233 x 0.0227 | 0.6 x 0.3413 x 0.3334 | - | - | 1/3 | Assets/Models/Core/CORE_Prop_Crate.fbx (21,216,572) |
| CORE_Prop_Cart | 4 | 11126 -> 11126 | 0.7056 x 2.0 x 0.5883 | 0.5645 x 1.6 x 0.4706 | - | - | 1/3 | Assets/Models/Core/CORE_Prop_Cart.fbx (3,543,548) |
| CORE_Prop_Lever | 6 | 2074 -> 2074 | 0.3 x 0.3133 x 0.4 | 0.45 x 0.47 x 0.6 | - | - | 2/5 | Assets/Models/Core/CORE_Prop_Lever.fbx (1,387,836) |
| CORE_Prop_Valve | 5 | 19971 -> 19971 | 0.2717 x 0.1101 x 0.2463 | 0.5001 x 0.2027 x 0.4533 | - | - | 1/3 | Assets/Models/Core/CORE_Prop_Valve.fbx (23,567,644) |
| CORE_Prop_Bottle | 7 | 2496 -> 2496 | 0.0871 x 0.0871 x 0.2392 | 0.1092 x 0.1092 x 0.3001 | - | - | 2/3 | Assets/Models/Core/CORE_Prop_Bottle.fbx (7,115,804) |
| CORE_Prop_MirrorPortal | 14 | 6722 -> 6722 | 143.957 x 24.7382 x 285.5501 | 1.1091 x 0.1906 x 2.2 | - | - | 2/6 | Assets/Models/Core/CORE_Prop_MirrorPortal.fbx (7,170,140) |
| CORE_Collectible_SpiralStatue | 4 | 18790 -> 18790 | 24.7457 x 29.8685 x 52.2763 | 0.1657 x 0.2 x 0.35 | - | - | 1/4 | Assets/Models/Core/CORE_Collectible_SpiralStatue.fbx (30,219,756) |
| CORE_Env_DungeonCorridor | 45 | 185988 -> 185988 | 36.5136 x 43.6831 x 2.2666 | 36.5136 x 43.6831 x 2.2666 | - | - | 5/14 | Assets/Models/Core/CORE_Env_DungeonCorridor.fbx (13,180,764) |
| CORE_Env_AncientRuins_Backup | 69 | 115674 -> 115674 | 19.9494 x 14.4666 x 3.2369 | 19.9494 x 14.4666 x 3.2369 | - | - | 2/4 | Assets/Models/Core/CORE_Env_AncientRuins_Backup.fbx (7,166,588) |

Normalization: protagonists scaled to 0.75 m tall; crate 0.6 m, cart 1.6 m long, mirror 2.2 m tall,
statue 0.35 m, lantern 0.35 m, flashlight 0.25 m, bottle 0.3 m, bow 0.7 m, wrench 0.45 m,
umbrella 0.9 m across (open+closed states side by side in one mesh), lever 0.6 m, valve 0.5 m.
Bottom-center pivot via an empty root named after the asset at world origin (geometry offset so
bbox center x/y = 0, min z = 0); environment packs exported unscaled/as-is.
FBX: embedded textures (path_mode COPY), axis_forward -Z / axis_up Y for Unity.
Note several FBX are large (lantern 36 MB, statue 30 MB, valve 24 MB, crate 21 MB) because
4K textures are embedded uncompressed-ish; texture downscaling is a later optimization pass.

## Failures / gaps (important)

1. **CORE_Char_Archer rig imports broken in Blender.** Import-only test (no processing) already
   shows stretched arms, displaced clothing meshes, and a lying rest pose. Cause appears to be
   the Sketchfab GLB conversion (armature under scale-100 empty, cm units). Exported FBX is
   0.75 m and decimated 52,860 -> 32,272 tris, but the rig/pose cannot be trusted. Recommend:
   re-download the source FBX format for this model, or pick an alternate protagonist.
   Preview PNG shows the breakage honestly.
2. **CORE_Char_Tinkerer pose issue.** FBX imports with exploded pose transforms, but rest pose
   is correct (preview rendered in REST pose; 100-bone CC rig, no clips). Decimated
   66,130 -> 40,000 tris; CC_Base_Body/CC_Base_Tongue skipped (shape keys block decimate-apply),
   so the <=20k target was NOT met for either protagonist (Archer body mesh '0' also shape-keyed).
   Removing shape keys would allow full decimation at the cost of facial blendshapes — decision needed.
   Also includes a skateboard mesh and stray icospheres from the source file.
3. **Bow** has an 8-bone rig + 'Take 001' clip; scaled without applying armature scale.
4. **Umbrella** has no textures (vertex/material colors only) and contains open+closed states
   in one asset — split later.
5. **Environment packs**: Dungeon Corridor 45 objects / 185,988 tris / 36.5 x 43.7 x 2.3 m,
   modular corridor pieces (Corridor X2/X4, CrossCorridor, etc., 5 materials, 14 images).
   Ancient Ruins 69 objects / 115,674 tris / 19.9 x 14.5 x 3.2 m, modular walls/pillars/bricks
   (2 materials, 4 images). Both exported as-is; kitbashing later. Corridor height 2.27 m is
   low vs 0.75 m children in an oversized world — likely scale up ~2x when kitbashing.
6. Previews are Workbench renders (Xvfb/software GL); MCP `look` tool was not used.
   Mirror portal and dungeon corridor previews look correct; Archer preview shows rig breakage;
   Tinkerer preview is rest pose (hoodie renders pale grey — texture/material check needed in Unity).

## Animation files (inspect only)

| File | Objects | Tris | Armatures/bones | Actual clip names |
|---|---|---|---|---|
| ANIM_Archer | 43 | 1400 | none (mesh-node hierarchy) | Take 001 |
| ANIM_Climb | 9 | 2880 | Object_4 (42) | mixamo.com |
| ANIM_Fall | 10 | 10380 | Object_4 (66) | mixamo.com |
| ANIM_PushHeavy | 8 | 41084 | Object_4 (53) | Push_Trim |
| ANIM_Pack_Heroes | 9 | 8448 | Firefighter_Rig (29), Racer_Rig (29), Tourist_Rig (29) | aim_pistol, aim_rifle, car_enter, car_exit, carry_idle, carry_walk, cheer, crawl, crouch, crouch_walk, die, drive, drive_back, drive_bump, drive_wave, fall, get_up, handbrake, hit, horn, idle, idle_look, jump, kick, knife, knockdown, land, laugh, no, pick_up, point, prone, punch, push, put_down, refuel, repair, repair_low, run, shoot_pistol, shoot_rifle, shove, sit, sit_ground, steer_left, steer_right, strafe_left, strafe_right, swing, talk, think, walk, walk_back, wave, yes |
| ANIM_Pack_BlockyPeople | 9 | 456 | Chef (7), PoliceOfficer (7), SkaterGirl (7) | aim-pistol, aim-rifle, attack, block, carry, cheer, climb, crawl, crouch, cry, dance, die, eat, emote, emote-no, emote-yes, fall, fly, hit, idle, interact, jump, kick, laugh, lie, pick-up, pull, push, roll, run, shoot-pistol, shoot-rifle, sit, sneak, swim, talk, throw, walk, wave |

Notes: ANIM_Archer has no armature (43 mesh/empty nodes, single 'Take 001' clip).
ANIM_Climb/ANIM_Fall clips are both named 'mixamo.com' (42/66-bone Mixamo rigs).
ANIM_PushHeavy clip 'Push_Trim' (53 bones). Heroes pack: 3 rigs x 29 bones, 55 clips listed
above. BlockyPeople: 3 rigs x only 7 bones, 39 clips — retargeting to humanoid rigs will be
very limited. No glide clip anywhere; 'fall' clips are the closest.


## Archer replacement candidates (2026-12-20, Sebastian gave full decision access)

Previous Archer (Stylized Hooded Girl) rejected: broken rig + unclothed adult.
Three alternates extracted to `_extracted/<AssetID>/`, imported via Blender MCP
(safe mode ON), previewed (Workbench/Xvfb, rest pose), normalized to 0.75 m
with bottom-center pivot (empty root), exported FBX (embedded textures,
axis -Z/Y). A stray unparented Icosphere leftover in the scene was removed
before measuring/exporting PlushAlt/BoyAlt.

| Candidate | Tris | Dims before -> after (m) | Bones | Clips actually present | Materials/Images | Verdict |
|---|---|---|---|---|---|---|
| CORE_Char_KidAlt (Mini Chibi Kid) | 1,442 | 0.969x1.135x1.219 -> 0.596x0.698x0.750 | 28 (Mixamo-style names) | Idle 01, Walk 01, Run 01, Jump 01, Loose 01, TPose 01 | 2 mats, 1x 256px texture | Clothed chibi kid with cap, rig imports cleanly, sane rest pose. Very chibi proportions, stub arms/no hands (poor bow grip), modern cap look, demo-of-paid-pack license risk. Exported as backup: Assets/Models/Core/CORE_Char_KidAlt.fbx (1,345,436 bytes) |
| CORE_Char_PlushAlt (Avri) | 11,420 | 1.627x0.802x2.619 -> 0.466x0.230x0.750 | 45 (incl. fingers) | idle, walk, run, crouch, prone | 8 flat-color mats, no image textures | **WINNER.** Clothed doll-like child, dark outfit + red eyes fit horror tone, rig imports cleanly, sane rest pose, stealth-relevant crouch/prone clips, game-ready tri count, no texture dependency. Exported as Assets/Models/Core/CORE_Char_Archer.fbx (1,735,596 bytes, overwrites rejected export) and CORE_Char_PlushAlt.fbx (same size) |
| CORE_Char_BoyAlt (Fashion model) | 105,567 | 1.275x0.308x1.655 -> 0.578x0.140x0.750 | 106 | none | 28 mats, 17 images all 0x0 (missing) | Clothed boy, clean T-pose, but textures missing (magenta skin/hair in preview), 105k tris, zero clips. Exported as backup/enemy base only: Assets/Models/Core/CORE_Char_BoyAlt.fbx (4,986,124 bytes) |

Decision: **CORE_Char_PlushAlt (Avri) is the new Archer.** Best combination of
clothed miniature-child proportions, clean rig, usable clips (incl. crouch/
prone for stealth), horror-appropriate look, and sane polycount. KidAlt kept
as backup protagonist/enemy base; BoyAlt kept as enemy base pending texture
fix + decimation. Winner FBX verified by re-import: 0.466x0.230x0.750 m,
min z = 0, 45 bones, 11,420 tris, 5 actions (crouch/idle/prone/run/walk).
Previews: _previews/CORE_Char_KidAlt.png, CORE_Char_PlushAlt.png,
CORE_Char_BoyAlt.png. Note: none of the three has bow aim/shoot clips; bow
animation still comes from the ANIM_Archer retarget path.
