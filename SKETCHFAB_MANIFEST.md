# Sketchfab Asset Download Manifest — SPIRAL

Policy (mandatory, zero exceptions): everything visual and animated in the
game comes from FREE, DOWNLOADABLE Sketchfab models. No Unity primitives, no
scratch modeling, no hand-keyframed/procedural animation. Muse searches and
verifies each model, Sebastian downloads it to the exact `Assets_Raw/...` path
below and confirms, then Blender MCP processes it and exports FBX to
`Assets/Models/`. Licenses (CC0/CC-BY) recorded here; attribution in CREDITS.md.

Status key: `Downloaded 2026-12-20` -> `Downloaded (Sebastian confirmed)` ->
`Processed in Blender` -> `In Unity`.

## Phase 1 — Core (protagonists, animations, tools/props, starter environment)

Research in progress 2026-12-20 — verified entries will be added here with
direct Sketchfab URLs, license, rigged/animated tags, format, and save path.
Do not download anything for Phase 1 until the table below is filled in.

| Asset ID | Category | Model Title | Sketchfab URL | License | Tags | Format | Save path | Status |
|----------|----------|-------------|---------------|---------|------|--------|-----------|--------|

## Chapters 1–6 (per Act)
Manifests added Act by Act (8 rooms per milestone), awaiting Sebastian's
download confirmation before any Blender/Unity work on that Act.

### Phase 1 props & starter environment (verified 2026-12-20)
All pages titled "Download Free 3D model". Format: choose .glb in the download
dialog if offered, else .fbx/original and tell Muse which you got.

| Asset ID | Category | Model Title (author) | Sketchfab URL | License | Tags | Format | Save path | Status |
|----------|----------|----------------------|---------------|---------|------|--------|-----------|--------|
| CORE_Prop_Lantern | Prop | Rusty Old Oil Lantern (chrisg4919) | https://sketchfab.com/3d-models/rusty-old-oil-lantern-de28cba29f58414c914298f648da90bf | CC Attribution | Free/Downloadable, 7.6k tris | .glb | Assets_Raw/Core/CORE_Prop_Lantern.glb | Downloaded 2026-12-20 |
| CORE_Prop_Crate | Prop | Game-Ready Weathered Wooden Crate / Box (maherart) | https://sketchfab.com/3d-models/59eed5542fb246d8a9463ccd877309db | CC Attribution | Free/Downloadable, 4.2k tris, horror/weathered | .glb | Assets_Raw/Core/CORE_Prop_Crate.glb | Downloaded 2026-12-20 |
| CORE_Prop_Cart | Prop | Old dray cart (jura) | https://sketchfab.com/3d-models/old-dray-cart-50d3524c6f954c5e903f647940fd2df4 | CC Attribution | Free/Downloadable, 11.1k tris, game-ready | .glb | Assets_Raw/Core/CORE_Prop_Cart.glb | Downloaded 2026-12-20 |
| CORE_Prop_Lever | Prop | Rusty Wall Lever (Jimmy Johansson) | https://sketchfab.com/3d-models/rusty-wall-lever-455bbb6486e3438cb83834b5f28ef77b | CC Attribution | Free/Downloadable, 2.1k tris, horror | .glb | Assets_Raw/Core/CORE_Prop_Lever.glb | Downloaded 2026-12-20 |
| CORE_Prop_Valve | Prop | Pipe Wheel 3D scan (grafi) | https://sketchfab.com/3d-models/pipe-wheel-3d-scan-5b8d5bb5ecdd4d8a80f71eabd4d08249 | CC Attribution | Free/Downloadable, 20k tris (decimate) | .glb | Assets_Raw/Core/CORE_Prop_Valve.glb | Downloaded 2026-12-20 |
| CORE_Prop_Bottle | Prop | Glass Bottle (Aullwen) | https://sketchfab.com/3d-models/glass-bottle-00beb4f7241e496e8a2ebb47fdb4f93c | CC Attribution | Free/Downloadable, 2.5k tris, removable cork | .glb | Assets_Raw/Core/CORE_Prop_Bottle.glb | Downloaded 2026-12-20 |
| CORE_Prop_MirrorPortal | Prop | Magic Mirror (allyc3d) | https://sketchfab.com/3d-models/magic-mirror-184baa16500841ef86fdc94e62017e58 | CC Attribution | Free/Downloadable, 6.7k tris, portal/ornate | .glb | Assets_Raw/Core/CORE_Prop_MirrorPortal.glb | Downloaded 2026-12-20 |
| CORE_Collectible_SpiralStatue | Collectible | Photogammetry Angel (Josie_Calderone) | https://sketchfab.com/3d-models/photogammetry-angel-db896dbb080b4ae597063b94089793d8 | CC Attribution | Free/Downloadable, 18.8k tris (decimate) | .glb | Assets_Raw/Core/CORE_Collectible_SpiralStatue.glb | Downloaded 2026-12-20 |
| CORE_Env_DungeonCorridor | Environment | Dungeon Corridor Pack w/ Assets And Modules (Hawtor Studio) | https://sketchfab.com/3d-models/dungeon-corridor-pack-w-assets-and-modules-af3af5a654c84f1d8a2fc1465c6022a3 | Verify in download dialog (author: free use with credit) | Free/Downloadable, modular, 186k tris total pack | .glb | Assets_Raw/Core/CORE_Env_DungeonCorridor.glb | Downloaded 2026-12-20 |
| CORE_Env_AncientRuins_Backup | Environment (backup) | Ancient Ruins Pack (Hawtor Studio) | https://sketchfab.com/3d-models/ancient-ruins-pack-4dad3b80562842f88d6568c5e1c469c2 | CC Attribution | Free/Downloadable, modular, 115.8k tris total pack | .glb | Assets_Raw/Core/CORE_Env_AncientRuins_Backup.glb | Downloaded 2026-12-20 (backup) |

### Phase 1 protagonists (verified 2026-12-20)
No free rigged+animated hooded/raincoat child exists on Sketchfab in search
results — primaries below are the closest compromises; identity comes from
scale (~0.75 m) + dark retexture in Blender. Alternates optional.

| Asset ID | Category | Model Title (author) | Sketchfab URL | License | Tags | Format | Save path | Status |
|----------|----------|----------------------|---------------|---------|------|--------|-----------|--------|
| CORE_Char_Archer | Protagonist P1 | Stylized Hooded Girl (-YFan-) | https://sketchfab.com/3d-models/529e58985514402d905964168d6c73c6 | CC Attribution | Free/Downloadable, Rigged, hood silhouette, 52.8k tris (decimate); adult proportions + AI-generated base disclosed | .glb | Assets_Raw/Core/CORE_Char_Archer.glb | Downloaded 2026-12-20 |
| CORE_Char_Tinkerer | Protagonist P2 | Free Stylized Cartoon Game Boy Character Rigged (Canino3d) | https://sketchfab.com/3d-models/free-stylized-cartoon-game-boy-character-rigged-92b4b22d14194be191c0df00f6e62b3d | CC Attribution | Free/Downloadable, Rigged, kid/boy, 66.1k tris (decimate), face blendshapes | .fbx | Assets_Raw/Core/CORE_Char_Tinkerer.fbx | Downloaded 2026-12-20 |
| CORE_Char_KidAlt | Protagonist alt (optional) | Mini Chibi Kid (Free Demo) (joaobaltieri) | https://sketchfab.com/3d-models/mini-chibi-kid-free-demo-6feb5bd7ade54b5fac25a0e1e5fbe729 | Verify on page (demo of paid pack) | Free/Downloadable, Rigged, Walk/Run/Jump clips, 1.4k tris | .glb | Assets_Raw/Core/CORE_Char_KidAlt.glb | Optional, license check first |
| CORE_Char_PlushAlt | Protagonist alt (optional) | Avri - Plush Character, Rigged (Avri) | https://sketchfab.com/3d-models/avri-plush-character-rigged-375f61e355104876971f82af2fa83573 | CC Attribution | Free/Downloadable, Rigged+Animated idle/walk/run/crouch/prone, 11.4k tris | .glb | Assets_Raw/Core/CORE_Char_PlushAlt.glb | Optional |

### Phase 1 animation packs (verified 2026-12-20)
Coverage: idle/walk/run/crouch/sneak/jump/climb/push/pull/carry/tool-swing/
bow-attack/fall/death. GAPS: no umbrella-glide clip (fall clips are closest),
no bow aim/draw/hold set (single archer attack). Retargeting across rigs must
be tested in Blender before committing.

| Asset ID | Category | Model Title (author) | Sketchfab URL | License | Clips listed | Format | Save path | Status |
|----------|----------|----------------------|---------------|---------|--------------|--------|-----------|--------|
| ANIM_Pack_Heroes | Animations | Animated Low Poly Characters FREE - 3 Heroes (Sneznyj) | https://sketchfab.com/3d-models/animated-low-poly-characters-free-3-heroes-fd249d0a48a74b25b24e5f3686a1104a | CC BY 4.0 | 55/hero: idle, walk, run, jump, fall, land, pick up, carry, repair, push, tool swing, hit, die, crouch, crawl, aim/shoot | .fbx | Assets_Raw/Animations/ANIM_Pack_Heroes.fbx | Downloaded 2026-12-20 |
| ANIM_Pack_BlockyPeople | Animations | Animated Blocky People FREE - 3 Characters (Sneznyj) | https://sketchfab.com/3d-models/animated-blocky-people-free-3-characters-35bd383fe83e49dd9e97324a86b40ccd | CC BY 4.0 | 39/char: idle, walk, run, jump, fall, roll, crouch, sneak, crawl, climb, throw, push, pull, carry, interact, die | .fbx | Assets_Raw/Animations/ANIM_Pack_BlockyPeople.fbx | Downloaded 2026-12-20 |
| ANIM_Archer | Animations | Low Poly Archer (Rigged) (Yanez Designs) | https://sketchfab.com/3d-models/low-poly-archer-rigged-572c487b457745f5985b6691dcea0e21 | CC Attribution | idle, walk, bow attack | .glb | Assets_Raw/Animations/ANIM_Archer.glb | Downloaded 2026-12-20 |
| ANIM_Climb | Animations | Mountain Climber (Charles Wooll) | https://sketchfab.com/3d-models/mountain-climber-4a4366bb54fa41a192486b7b6e1a0218 | CC Attribution | climbing to top | .glb | Assets_Raw/Animations/ANIM_Climb.glb | Downloaded 2026-12-20 |
| ANIM_PushHeavy | Animations | Maniquen pushing low heavy object (f1___) | https://sketchfab.com/3d-models/maniquen-pushing-low-heavy-object-6720611ad93743d9849d4331087f2f01 | CC Attribution | push heavy object | .glb | Assets_Raw/Animations/ANIM_PushHeavy.glb | Downloaded 2026-12-20 |
| ANIM_Fall | Animations | Stickman Falling (Creative Mango) | https://sketchfab.com/3d-models/stickman-falling-ece40775f2b54fdcb296efa432feb43b | CC Attribution | falling (glide substitute) | .glb | Assets_Raw/Animations/ANIM_Fall.glb | Downloaded 2026-12-20 |

### Phase 1 tools (verified 2026-12-20)
| Asset ID | Category | Model Title (author) | Sketchfab URL | License | Tags | Format | Save path | Status |
|----------|----------|----------------------|---------------|---------|------|--------|-----------|--------|
| CORE_Tool_BowArrow | Tool | Bow and Arrow (Rigged) (Free Download) (conn0) | https://sketchfab.com/3d-models/bow-and-arrow-rigged-free-download-75978e5d4f9e467f8f685f166c87b966 | CC Attribution | Free/Downloadable, Rigged bow+arrow, 606 tris | .glb | Assets_Raw/Core/CORE_Tool_BowArrow.glb | Downloaded 2026-12-20 |
| CORE_Tool_Wrench | Tool | Tools_Pipe_Wrench_011220 (3D Error 404) | https://sketchfab.com/3d-models/3bc897bfbb314f90a14accce01d91553 | CC Attribution | Free/Downloadable, pipe wrench, 960 tris, PBR | .fbx | Assets_Raw/Core/CORE_Tool_Wrench.fbx | Downloaded 2026-12-20 |
| CORE_Tool_Umbrella | Tool | low Poly Umbrella Open And Closed (rbkavin) | https://sketchfab.com/3d-models/low-poly-umbrella-open-and-closed-056e8d825bb34edf9669c70e007b468a | CC Attribution | Free/Downloadable, open+closed states, 1.4k tris | .glb | Assets_Raw/Core/CORE_Tool_Umbrella.glb | Downloaded 2026-12-20 |
| CORE_Tool_Flashlight | Tool | Flashlight (Onur) | https://sketchfab.com/3d-models/flashlight-d73e5a7dc8464bf0a065e677f3c4d55c | CC Attribution | Free/Downloadable, game asset, 2.5k tris | .glb | Assets_Raw/Core/CORE_Tool_Flashlight.glb | Downloaded 2026-12-20 |

### Archer replacement candidates (downloaded 2026-12-20, all CC Attribution)
Original CORE_Char_Archer (Stylized Hooded Girl) REJECTED after Blender preview:
broken rig + unclothed adult model. Candidates below downloaded for inspection;
winner: CORE_Char_PlushAlt (Avri) — now CORE_Char_Archer.
| CORE_Char_KidAlt | Mini Chibi Kid (Free Demo) (joaobaltieri) | CC Attribution (dialog-verified) | Assets_Raw/Core/CORE_Char_KidAlt.zip | Downloaded |
| CORE_Char_PlushAlt | Avri - Plush Character, Rigged (Avri) | CC Attribution | Assets_Raw/Core/CORE_Char_PlushAlt.zip | Downloaded |
| CORE_Char_BoyAlt | Stylized Boy Model Rigged and Textured Lowpoy (pranavy94) | CC Attribution | Assets_Raw/Core/CORE_Char_BoyAlt.zip | Downloaded |

### Mixamo assets (downloaded 2026-12-20, Sebastian signed in via Adobe/Google)
Policy amendment: Mixamo animations + characters allowed. License: Mixamo
(Adobe) free for commercial use, no attribution required; credited anyway.
Animations (X_Bot, FBX for Unity, no skin) -> Assets_Raw/Animations/Mixamo/
+ Assets/Animations/Mixamo/: Idle, Walking, Running, Crouching_Idle,
Sneaking_Forward, Jumping_Up, Falling_Idle, Climbing_Ladder, Pushing,
Pull_Heavy_Object, Shooting_Arrow, Throwing, Carrying,
Standing_Melee_Attack_Horizontal, Hit_Reaction, Dying.
Boss characters (with skin) -> Assets_Raw/Characters/Mixamo/ +
Assets/Models/Mixamo/: Parasite_L_Starkie, Skeletonzombie_T_Avelange,
Mutant, Ch25_nonPBR, Pumpkinhulk_L_Shaw, Demon_T_Wiezzorek,
goblin_d_shareyko.
Boss characters batch 2 (Phase 1e, imported Humanoid, textures assigned):
Ch04_nonPBR, Ch30_nonPBR, Whiteclown_N_Hallin, Warzombie_F_Pedroso,
Zombiegirl_W_Kurniawan, Ch45_nonPBR -> Assets_Raw/Characters/Mixamo/ +
Assets/Models/Mixamo/. Mutant avatar fixed via manual mixamorig bone map
(valid/human True). Total Mixamo boss roster: 13.
