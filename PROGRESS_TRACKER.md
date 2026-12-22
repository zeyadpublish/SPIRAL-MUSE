# Progress Tracker — SPIRAL (working title)

## Phase 0 — Environment & MCP check
- [x] Blender 5.2.5 LTS installed on VM + MCP add-on verified end-to-end
      (mcp-for-blender 2.6.7, localhost:9876 only, safe mode on, telemetry off,
      get_scene_info + execute_blender_code verified; Blender left running)
- [x] Unity CLI 1.4.0 + Editor 6000.7.1f1 installed on VM
- [x] Unity license activated (Sebastian signed in 2026-12-20, Personal,
      Editor terms accepted)
- [x] Unity MCP connection verified live 2026-12-20: Pipeline 1.2.0 in
      batchmode Editor, `unity mcp` tools/list = 308 tools, editor_status
      tools/call returned ready/6000.7.1f1 (see custom.unity-mcp CONNECTOR.md;
      Editor must run via bin/run-unity-editor.sh — /dev/shm workaround)
- [x] Unity project created at project root (3D URP template 17.3.2 merged
      in, productName SPIRAL; template SampleScene NOT copied — zero-primitive)
- [x] Packages installed (resolved 2026-12-20, 0 compiler errors): URP 17.7.0,
      Input System 6.7.0, Cinemachine 6.7.0, Splines 2.9.2, AI Navigation
      2.0.17, Animation Rigging 6.7.0, Timeline 6.7.0, Netcode for
      GameObjects 3.3.1, Unity Transport 6.7.0, Authentication 3.9.1,
      Lobby 1.3.0, Relay 1.2.0, Test Framework 1.9.0, Pipeline 1.2.0
      (no ProBuilder — Sketchfab-only)
- [x] All 19 Assets/Models/Core/*.fbx imported clean (Generic rigs; Archer
      45 bones + idle/walk/run/crouch/prone clips; Tinkerer 100 bones, no clips)
- [x] Folder hierarchy created (Assets_Raw, Assets/{Scripts,Editor,Prefabs,
      Scenes,Models,Materials,Audio,Animations,Textures,Settings})
- [x] GAME_DESIGN_DOC.md written
- [x] PROGRESS_TRACKER.md written

## Phase 1 — Core gameplay vertical slice + PlaytimeAuditor
- [x] Phase 1 Core Sketchfab manifest presented; all 22 models downloaded
      2026-12-20 (Sebastian authorized Muse to sign in + download; all CC
      Attribution incl. dungeon pack; 313 MB in Assets_Raw/Core + Animations)
- [x] Blender batch 1: 16 Core assets inspected/normalized/exported FBX to
      Assets/Models/Core/ (see Assets_Raw/Core/PROCESSING_REPORT.md)
- [x] Archer replaced: Avri plush character (CC BY) chosen after inspecting
      3 candidates — clothed doll-like child, dark outfit, clean 45-bone rig,
      idle/walk/run/crouch/prone clips; exported 0.75 m as CORE_Char_Archer.fbx.
      Mini Chibi Kid = backup, Stylized Boy = enemy base (missing textures)
- [x] Starter Sketchfab testbed assembled 2026-12-20: Assets/Scenes/Testbed.unity
      (Dungeon Corridor X2 module x1.5 = 30.5x3.4x8.1 m, Archer+Tinkerer,
      lantern/crate/bottle/cart/lever/valve/statue/mirror props, fog+lights,
      invisible collider wrappers, camera rail spline; in build settings;
      first Unity screenshot Assets_Raw/Core/_previews/Unity_Testbed.png.
      Texture gap FIXED Phase 1b 2026-12-20: Unity ExtractTextures writes
      extensionless Image_N for Blender FBX; instead Blender headless exported
      per-material <Mat>_basecolor.png to Assets/Textures/<id>/ (41 textures,
      <=2048), assigned to extracted materials in Assets/Materials/<id>/ with
      metallic=0. All textured models assigned (dungeon 5/5, Tinkerer 17/20,
      props/tools all); Archer/Umbrella flat-color, BoyAlt textures missing)
- [x] Spline diorama camera 2026-12-20: Assets/Scripts/Camera/SplineDioramaCamera.cs
      (midpoint projected on rail spline, SmoothDamp, look-ahead, separation zoom)
- [x] Weighted child controller 2026-12-20: Assets/Scripts/Player/WeightedChildController.cs
      (accel/decel inertia, walk/run/crouch/jump+coyote, ledge grab/climb stub,
      push/pull speed stub, Input System + keyboard/gamepad fallback, test hook;
      throw still TODO). Archer AnimatorController from her Sketchfab clips
      (idle/walk/run blend by Speed + Crouch state); Tinkerer static (no clips yet)
- [x] Bow & arrow + rope cutting (Archer) 2026-12-20 Phase 1c:
      BowTool/ArrowProjectile/RopeTarget; aim slows move x0.35, gravity-arc
      Sketchfab arrow cut rope trigger, hanging crate dropped 0.82 m (Play Mode PASS)
- [x] Heavy wrench + breakables/valves (Tinkerer) 2026-12-20 Phase 1c:
      WrenchTool/BreakableProp/ValveInteractable; crate broken to debris,
      valve turned 360deg, gate cart slid 2.20 m (Play Mode PASS).
      Tinkerer still no clips — tool logic only
- [x] Umbrella glider, flashlight, callout/distraction, co-op boost
      2026-12-20 Phase 1c: glide fall 2.56 s vs 0.54 s free fall +0.48 m drift;
      flashlight spotlight+battery drain; callout heard by listener + statue
      light pulse; boost onto 1.02 m crate-stack ledge (all Play Mode PASS,
      7/7 in Assets_Raw/Core/_previews/tools_result.txt)
- [x] Horror mood pass 2026-12-20 Phase 1c: south-wall triangle cutaway of
      merged dungeon meshes (Assets/Models/Core/Cutaway/), lower cinematic
      camera (offset 0.44, rail y0.9), URP volume (desat -32, contrast 16,
      vignette 0.38, cool WB), denser fog, lantern warm pool, carpet tinted
      deep oxblood; screenshots Unity_Testbed_Mood.png + Unity_Tools.png;
      Zero-Primitive PASS. Archer restructured parent rig + ArcherModel
      child (clip root cm-scale); prop colliders local-sized (FBX 100x roots)
- [x] Networked 2P co-op Phase 1e 2026-12-20: CoopNetworkManager
      (host=Archer/client=Tinkerer role spawn via connection approval,
      player prefabs NetworkObject+NetworkTransform owner-authority,
      NetworkPlayerSync tool RPCs bow/wrench/callout/boost,
      NetworkCheckpointSync NetworkVariable). Direct-IP localhost host
      Play Mode PASS (spawn, moved 8.63 m, bow RPC, checkpoint sync).
      Two-process clone test attempted: 2nd Editor import hung >15 min
      under 8 GB RAM, killed — cross-process client sync NOT yet verified.
      Relay/Lobby code implemented with graceful fallback; needs Unity
      Services cloud project link by Sebastian (dashboard) to go online
- [x] Solo AI companion 2026-12-20 Phase 1d: Assets/Scripts/AI/CompanionAI.cs
      (follow via WeightedChildController synthetic input, catch-up teleport
      >14 m, puzzle wait point, Callout return, crouch-mirror, boost stub).
      Play Mode: followed sprinting Archer (moved 4.41 m, max dist 2.49 m),
      callout return 11 m -> 1.80 m in 3.2 s (PASS)
- [x] Additive scene streaming Phase 1e 2026-12-20:
      AdditiveSceneStreamer (preload gated activation, unload,
      AdvanceAct) + StreamTrigger; Testbed_Act2 ruins scene streamed
      in (activation 0.07 s after preload, 2 room zones resident) and
      unloaded clean in Play Mode regression
- [x] Checkpoint/save system 2026-12-20 Phase 1d:
      Assets/Scripts/Core/CheckpointSystem.cs + SaveSystem.cs (trigger +
      proximity activation, both-kids respawn, killY death, JSON save
      chapter/act/checkpoint/secrets in persistentDataPath, restore).
      Play Mode: checkpoint activated, respawn 0.45/1.07 m from point,
      save/load roundtrip + restore PASS
- [x] Mixamo retargeting 2026-12-20 Phase 1d: 16 Mixamo clips Humanoid;
      Archer (Avri) avatar valid/human, AnimatorController ArcherMixamo
      (locomotion blend, crouch, jump/fall, climb/push/pull/carry,
      BowShoot/Melee/Throw/Hit/Die). CC Tinkerer rig COLLAPSES under
      Humanoid and Blender-baked Generic in Unity (extreme node scales;
      bake correct in Blender, FBX export breaks bind matrices) ->
      Tinkerer body switched to KidAlt backup (clean rig, avatar
      valid/human, humanScale 0.173); CC model + baked FBX + bake script
      kept (Assets_Raw/Animations/Mixamo/). KidAlt cap retexture DONE Phase 1e (dark desaturated horror materials, 7 slots).
      Screenshots Unity_Retarget_Run.png + Unity_Retarget_Bow.png
- [x] Mixamo boss inspection 2026-12-20 Phase 1d: 7 bosses imported
      Humanoid, textures extracted+assigned (emission zeroed), scaled
      1.5-3.3 m vs 0.75 m kids, Unity_BossLineup.png. Parasite 3.1 m/69
      bones, Skeletonzombie 2.6/73, Mutant 3.3/37 (avatar human=False,
      needs manual map), Ch25 2.1/52, Pumpkinhulk 3.3/66, Demon 3.0/632,
      Goblin 1.5/138. Boss AI not built yet
- [x] Assets/Editor/PlaytimeAuditor.cs (incl. Zero-Primitive Check) 2026-12-20:
      SPIRAL/Playtime Auditor window + Audit Build Scenes; marker components
      in Assets/Scripts/Core/ (one class per file); 0 compiler errors;
      Testbed audit FAIL vs chapter quotas as expected, Zero-Primitive PASS
- [x] Phase 1e bosses+menu+sign-off 2026-12-20: remaining 6 Mixamo
      bosses imported Humanoid (Ch04/Ch30/Whiteclown/Warzombie/
      Zombiegirl/Ch45, all avatar human=True), Mutant manual mixamorig
      map fixed (valid/human True) — roster 13. MainMenu scene (SPIRAL
      title, Continue/New Game/Co-op/Solo/Settings/Quit, chapter select
      locked states, co-op lobby direct-IP + online code, pause menu),
      Unity_MainMenu.png. Regression PASS (locomotion 4.96 m, bow,
      flashlight, callout heard=1, checkpoint respawn, streaming),
      Unity_Phase1_Signoff.png, Zero-Primitive PASS, 0 compile errors.
      PHASE 1 COMPLETE
- [x] Play Mode smoke test 2026-12-20 PASS: Archer ran 6.35 m in 3 s via test
      input, animator Speed hit 2.30, camera followed 3.11 m (railT 0.39->0.50);
      0 compiler errors; screenshots Unity_Testbed_Textured.png + Unity_PlayMode.png.
      NOTE: rendering needs batchmode Editor with DISPLAY=:99 Xvfb running
      (GUI Editor hangs under Xvfb; plain batchmode renders blank grey)

## Phase 2 — Protagonists & shared props (Sketchfab handoff)
- [ ] Asset manifest presented / downloads confirmed
- [ ] Blender processing + rigging / Unity animation + IK wiring

## Phases 3–6 — Chapters 1–4 (1 Act / 8 rooms per milestone)
- [ ] Ch1 Act1–Act4 (32+ zones, auditor PASS)
- [ ] Ch2 Act1–Act4 (32+ zones, auditor PASS)
- [ ] Ch3 Act1–Act4 (32+ zones, auditor PASS)
- [ ] Ch4 Act1–Act4 (32+ zones, auditor PASS)

## Phases 7–8 — Bonus Spiral Chapters 5–6
- [ ] Ch5 Act1–Act4 (32+ zones, auditor PASS)
- [ ] Ch6 Act1–Act4 (32+ zones, auditor PASS)

## Phase 9 — Polish & build
- [x] Menu V2 (animated title/fog/dust, chapter cards, co-op, settings, synthesized UI audio, in-game prompts/death/chapter card) — credits/epilogue remain
- [ ] Profiling, occlusion culling, lighting bake, audio pass
- [ ] Full-campaign PlaytimeAuditor PASS (>=480 min, >=192 zones)
- [ ] Standalone build verified

## Playtime audit log
| Date | Scope | Zones | Rail (m) | Puzzles | Stealth | Chases | Boss | Secrets | Est. min | Result |
|------|-------|-------|----------|---------|---------|--------|------|---------|----------|--------|
| 2026-12-20 | Phase 0 env/MCP | - | - | - | - | - | - | - | - | PASS: Unity project+packages+MCP live, 19/19 FBX import, 0 CS errors |
| 2026-12-20 | Testbed scene | 1 | 28.5 | 1 | 0 | 0 | 0 | 1 | 4.7 | FAIL vs chapter quotas (expected, testbed); Zero-Primitive PASS |
| 2026-12-20 | Phase 1c tools+mood | 1 | 28.5 | 1 | 0 | 0 | 0 | 1 | 4.7 | FAIL vs chapter quotas (expected); Zero-Primitive PASS; Play Mode tools 7/7 PASS |
| 2026-12-20 | Phase 1d retarget+AI+save | 1 | 28.5 | 1 | 0 | 0 | 0 | 1 | 4.7 | FAIL vs chapter quotas (expected); Zero-Primitive PASS; Play Mode retarget/AI/checkpoint/save all PASS |
| 2026-12-20 | Phase 1e netcode+streaming+menu | 1 | 28.5 | 1 | 0 | 0 | 0 | 1 | 4.7 | FAIL vs chapter quotas (expected); Zero-Primitive PASS; regression+host netcode PASS; PHASE 1 COMPLETE |

| 2026-12-20 | UI overhaul V2 | 1 | 28.5 | 1 | 0 | 0 | 0 | 1 | 4.7 | Zero-Primitive PASS; menu/chapter/settings/death/chapter-card screenshots + 6s menu video; hover slide + music verified Play Mode |

## Sketchfab asset log
See SKETCHFAB_MANIFEST.md for the living manifest (100% Sketchfab-only policy).
| Asset ID | Title | License | Raw path | Processed FBX | Status |
|----------|-------|---------|----------|---------------|--------|

## Realism Fix milestone (2026-12-20, Zeyad feedback)
Zeyad reviewed SPIRAL_Try_Phase1.mp4 and rejected it: "no colliders the
animations so bad and reverseal thats not real i need real physics
colliders and close that room with walls but the walls are same texture
the umbrella is going froward nothing real".

Fixes (RealismFixBuilder + PushableBody + WallOcclusionFader):
- Real colliders/physics: non-convex MeshColliders on split
  South/North/End walls, floor, trim, statues; fitted colliders +
  Rigidbodies on crate (8 kg, 1 pusher), cart (18 kg, 2 pushers),
  debris crate, bottles; Stone/Wood/Metal PhysicsMaterials; invisible
  backstop boxes moved OUTSIDE visual walls (anti-tunnel only).
  Push forces applied in FixedUpdate at contact point (torque/tumble).
- Animation direction: facing follows input (not residual velocity),
  turn 380 deg/s, animator playback scaled to ground speed, Pushing
  bool, push detection spherecast skips own collider.
- Closed room: south-wall cutaway undone, walls split from original
  Sketchfab mesh with per-wall varied materials (north brick, south
  ruins stone, ends dungeon stone, ruins trim, cobble floor, oxblood
  carpet), pillars/statues/lanterns/ceiling beams/tapestries dressing,
  interior camera clamp (z<=2.78, y<=1.75) + south-wall occlusion fade.
- Umbrella: canopy horizontal overhead (open bounds 0.76x0.41x0.76),
  drag terminal velocity 1.2 m/s, no self-propelled forward drift,
  momentum+steering only, sway/tilt, hidden when not held.
- Arrow: Rigidbody projectile, gravity, sticks into wood (parents to
  crate), clatters off stone.

Measured (realism_result.txt, SPIRAL_Try_Phase1_v2.mp4 60.08 s,
960x540, h264, 12 fps capture upscaled from 640x360):
facing east/west dot=1.00; wall stop maxZ=2.83 vs inner wall 3.00 PASS;
crate push dx=4.56 m rotDelta=148.6 deg PASS; bow facingDot=0.97,
arrow hit=Crate_Body stuck=True PASS; umbrella descent 3.92 s from
2.75 m, minVy=-1.20 PASS; cart lone pusher dx=0.00 m/5 s, two-child
dx=3.83 m/8 s PASS. Tools regression 7/7 PASS (umbrella driftedX=0.00).
Phase1d AI/checkpoint/save PASS except respawn distance marginal
(tinkerer 1.28 m vs 1.2 m threshold, AI walks off after respawn).
Auditor: Zero-Primitive PASS; chapter quotas FAIL as expected (testbed).
Known gaps: cart wheels are one merged mesh (no independent rotation);
umbrella handle is head/root-anchored with hand reference, not full IK;
Tinkerer cap still oversized (skinned mesh, transform scale ignored);
rope visual still missing; crate tumbles a lot when pushed (148 deg).

## Chapter 1 Act 1 — Sunken Necropolis: Arrival (2026-12-21)
Scene Assets/Scenes/Ch1_Act1.unity (additive-ready, in build settings),
built by Ch1Act1Builder from Testbed players/camera/tools/AI/checkpoints.
8 rooms: Flooded Street Entry (chalk handprints + spiral sign), Tomb
Corridor, Glass-Case Gallery (cased child silhouettes), Boost Ledge
(co-op puzzle), Bow Rope Puzzle, Doll Stealth (3.3 m doll silhouette
patrol, StealthArenaZone), Valve Co-op (gate), Mirror Exit + Spiral
Statue secret. Assets: itch.io KayKit Halloween Bits (CC0) + PSX Dungeon
(CC BY, Goblinatron) in Assets/Models/Itch/Ch1, Sketchfab core props,
Mixamo Zombiegirl as doll. Cold teal mood, fog, practical lights,
MeshColliders on architecture/props, 5 checkpoints.
Auditor (act scope): 8 rooms, 224.0 m rail, 3 puzzles, 1 stealth,
0 chases, 0 boss, 1 secret, est 17.1 min, Zero-Primitive PASS
(chapter quotas FAIL as expected for 1 of 4 acts).
Play Mode test+video (Ch1Act1Recorder, ch1_act1_result.txt): traversal
all 8 rooms, bowShoot=True ropeCut=True, valveTurn/Open=True
gateTravel=3.20, grounded end. Video Ch1_Act1.mp4 56.1 s 960x540
h264 12 fps capture. Screenshots ch1_act1/Ch1_Act1_Room1-8.png.
Known gaps: handprint decals small/low-contrast; doll T-pose in edit
captures (animator poses in Play Mode); no beetle enemy yet; boost
puzzle wired but not exercised in recording; rooms share shell rhythm
(varied walls/props per room, Act 2+ should vary silhouettes more);
video ends before mirror threshold.

## Animation loop + room quality fix (2026-12-21, Zeyad feedback)
Walk looked like walk-and-return: Mixamo clips were NOT in-place —
hips travelled walk 1.85 m, run 2.64 m, sneak 3.71 m, push 1.05 m
per cycle, snapping back each loop. Fixed in Blender headless:
removed linear root drift from hips forward axis (bob/sway kept),
exported FBX over Assets/Animations/Mixamo/{Walking,Running,
Sneaking_Forward,Pushing,Pull_Heavy_Object,Climbing_Ladder}
(originals in Assets_Raw/Animations/Mixamo/orig_backup).
Loop discontinuity after: walk 0.024 m, run 0.034, sneak 0.048,
push 0.014, pull 0.004 (was 1.85/2.64/3.71/1.05/0.28).
Unity: loopBlend=1 on locomotion/idle clips; WeightedChildController
animator speed now matches measured natural stride speeds at child
scale (walk 0.80, run 1.66, sneak 0.98, push 0.30 m/s).
Proof: Anim_Loop_Proof.mp4 28.1 s 960x540 h264 close-up
walk/run/turn/sneak; anim_loop_result.txt maxHipsHorizontalOffset
0.030 m, grounded end. Planted-foot metric crude (1.06 m/s incl.
swing-low samples) — visual loop is continuous, no snap-back.
Room dressing (AnimRoomFix.cs, idempotent DressingFix root):
killed acid-green light (0.55,0.95,0.18) -> warm amber; teal tints
-> desaturated stone/bone/ash; fog cold only in air; ambient Flat
(sky ambient was washing floor pale blue); reflection intensity
0.15; dense props all 8 rooms (coffins, shrines, candles, bones,
barrels, chests, debris, skull posts, chains, hanging lanterns,
wall trim, floor dirt, candle glow pools) from owned itch/Sketchfab.
Before/after: ch1_act1/before_Room{1,3,6}.png, after_Room{1,3,6}.png.
Auditor: Zero-Primitive PASS (chapter quotas FAIL expected, Act 1).
Gaps: doll T-pose in edit captures; floor texture still dark
green-black in shadow; foot-slide metric needs better contact test.

## Realism Fix 2 (Zeyad v2 review, 2026-12-21)
Feedback: "still no colliders in this record for the walls also walk is
going back must be only forward also make a handle for pushable things
not everything can push as the little nightmares video".
- Wall colliders: audit raycasts + fitted invisible box colliders exactly
  at visual inner faces (north/south inner z=+-2.92, ends, floor top y=0);
  mesh colliders remain. CC radius 0.17.
- Forward-only locomotion: turn-first (500 deg/s), velocity rotates with
  body turn, reverse component killed, speed scales with facing alignment,
  animator speed = forward component only. No backward/moonwalk.
- Push handles: visible Sketchfab lever grab bars on Crate (1) + Cart (2);
  PushHandle component; hold E/gamepad West to grab (hand prompt via
  InGameUI), push/pull only while grabbed along axis, release detaches;
  bumping anything moves nothing; DebrisCrate/Bottles static kinematic;
  push speed capped 0.6 m/s.
- Proof SPIRAL_Try_Phase1_v3.mp4 (56.08s, 960x540, h264, close camera):
  wall sprint+slide maxZ=2.74 PASS; forward-only minFacingVelocityDot=0.95
  PASS; bump non-pushable 0.000m; bump ungrabbed crate 0.057m PASS;
  grab-push crate dx=0.99m PASS; pull+release OK; cart lone handle 0.00m,
  two handles dx=3.11m PASS; bow arrow stuck; umbrella minVy=-1.20 PASS.
  realism2_result.txt. Auditor Zero-Primitive PASS.
- Gaps: hands not IK-locked to bar (anchor glue + Pushing clip); handle
  bar is lever mesh kitbash; crate can yaw while pushed.

## UI v3 — LN3 vibes grammar (2026-12-21, Zeyad feedback)
Original staging, no copy: UI is a place (dim teal diorama, warm lantern,
row of 6 tall Sketchfab mirrors), no cards/boxes/borders/filled buttons,
narrow centered column, selection = brightness/scale only (selected
alpha 1.00 scale 1.07, siblings dim 0.45), sub-screen titles with thin
hand-drawn rule, chapter select = mirrors (unlocked glowing, locked
dark sheet-draped), settings centered hairline sliders + chevron quality
+ hairline scrollbar, accessibility (text size/colour/background opacity,
PlayerPrefs), chalk-handprint cursor, quiet synthesized sounds under
ambience (wood tick / thunk / music box, back = silence), fades through
black, tiny bottom-right glyph prompts, pause restyled, in-game boxes
stripped. PauseMenu split to own file (was unserializable 2nd class).
Verified Play Mode (ui_v3_result.txt): music playing, back clip null,
mirrors=6 unlocked=1 draped=5, accessibility applied, 72 menu frames,
pause + in-game UI present, PlaytimeAuditor Zero-Primitive PASS
(chapter quotas FAIL expected, testbed). Screenshots Unity_Menu_V3 /
ChapterSelect_V3 / Settings_V3 / Pause_V3 + SPIRAL_Menu_V3.mp4 (6s).
Gaps: backdrop still brighter than ideal LN murk; drape is dark cloth
mirror-silhouette, not simulated cloth; audio levels unverifiable on VM;
settings hairlines long; pause shade subtle.

## Chapter 1 Act 2 — Sunken Necropolis: Mechanisms (2026-12-21)
Scene Assets/Scenes/Ch1_Act2.unity (build settings), Ch1Act2Builder.
Rooms 9-16: Zipline Descent, Weighted Cart Causeway (two-handle,
requiredPushers=2), Split-Path Levers (beetle stealth), Beetle Warren
(stealth), Glass-Case Vault (tall, stacked cases, secret), Flooded
Stairwell Chase (doll patrol, ChaseSequenceController), Counterweight
Lift (pull handle + bow rope), Mirror Threshold. Varied shell heights
3.6-6.8 m / widths 3.8-5.6 m, chalk handprints 0.9 m brightened.
Beetles: no beetle model in allowed packs — Mixamo Parasite scaled
0.55 m + ribcage shell, DollPatrol (gap: needs real beetle asset).
Auditor act scope: 8 rooms, 256.0 m rail (cumulative Act1+2 = 480 m),
4 puzzles, 2 stealth, 1 chase, 1 secret, est 29.9 min,
Zero-Primitive PASS. Cumulative Ch1 so far: 16 rooms, 7 puzzles,
3 stealth, 1 chase, 2 secrets.
Play Mode video Ch1_Act2.mp4 56.1 s 960x540 h264 (ch1_act2_result.txt):
traversal all rooms maxX=204.9 grounded, bowShoot=True but
ropeCut=False (aim offset, fix in Act 3/polish), valveTurn/Open=True
gateTravel=3.40. Screenshots ch1_act2/Ch1_Act2_Room1-8.png.
Gaps: room captures washed-out floor/fog, narrow-room capture cam
inside south wall; zipline/cart-grab/chase not exercised in recording;
beetle stand-in model; rope cut failed in test.

## Chapter 1 Act 3 — Sunken Necropolis: Gauntlet (2026-12-21)
Scene Assets/Scenes/Ch1_Act3.unity (build settings), Ch1Act3Builder.
Rooms 17-24: Zipline Pit (real ZiplineRide gravity ride), Cart Gauntlet
(two-handle, requiredPushers=2), Beetle Split (stealth), Beetle Crypts
(stealth), Case Chapel (secret), Doll Chase Causeway (chase), Rope
Counterweight (bow rope cut), Mirror Gate. Dense dressing, no green
(warm amber practicals, stone/bone/ash, dirt-slab floor), handprints 1.35m.
Beetle: searched itch.io free 3D beetle — only pixel sprites / paid-tier
gem beetle found, no suitable free 3D model; Mixamo Parasite+ribcage
stand-in remains (gap).
Auditor act scope: 8 rooms, 512.0 m rail, 2 puzzles, 2 stealth, 1 chase,
1 secret, est 28.8 min, Zero-Primitive PASS. Cumulative Ch1: 24 rooms,
rail 992 m, 9 puzzles, 5 stealth, 2 chases, 3 secrets (Act 4 needs
8 rooms, >=608 m rail, boss >=3 phases, 2 secrets).
Play Mode video Ch1_Act3.mp4 70.1 s 960x540 h264 (ch1_act3_result.txt):
ziplineCompleted=True, cartDx=9.14 both grabbing pushers=2,
ropeCut=True, traversal grounded end. Fixes during Act3: PushHandle
follow-body (parent scale), cart convex+freeze Y/Z+raised, arrow spawn
grace + WakeUp, floor-slab sink, south dressing behind camera, bow lane
cleared. Screenshots ch1_act3/Ch1_Act3_Room1-8.png.
Gaps: beetle stand-in; camera steep in narrow rooms; floor slabs sandy
bright; recorder teleports between rooms.

## Chapter 1 Act 4 — BossAndMirror (2026-12-21)
Scene Assets/Scenes/Ch1_Act4.unity (build settings), Ch1Act4Builder +
GiantDollBoss (Assets/Scripts/Enemies/GiantDollBoss.cs).
Rooms 25-32: Gaze Gallery (boss phase 1 stone-gaze spotlight sweep +
capture check, stealth), Case Capture (valve puzzle + secret), Doll
Pursuit, Mirror Shards (beetles), Counterweight (bow rope), Glass
Vault Deep (secret), Boss Arena (phase 2 chase, BossPhaseController
3 phases, chase marker), Mirror Escape (phase 3 doll drawn to mirror).
Auditor act scope: 8 rooms, 640.0 m rail, 1 puzzle, 1 stealth,
1 chase, boss 1 (3 phases), 2 secrets, est 37.0 min, Zero-Primitive PASS.
CHAPTER 1 AUDIT (all 4 acts loaded, ch1_chapter_audit.txt): 32 rooms,
1632.1 m rail, 10 puzzles, 6 stealth, 3 chases, boss 1 (3 phases),
5 secrets, est 112.8 min, Zero-Primitive PASS — OVERALL PASS.
Play Mode video Ch1_Act4.mp4 84.1 s 960x540 h264 7.9 MB
(ch1_act4_result.txt): bossPhase1/2/3 all entered, gazeCaught=False
(crouched), bowShoot=True ropeCut=True, chase dollX=385.8 behind
archerX=387.3, mirror dollX=450.3, grounded end. Screenshots
ch1_act4/Ch1_Act4_Room1-8.png. Recorder teleports between rooms.
Gaps: gaze capture only telegraph-checked (no case-capture sequence
on player), doll T-pose in edit captures, sandy bright floor slabs,
beetle stand-in remains, mirror-end archer stops short of threshold.

## Chapter 2 Act 1 — Candy Factory: Arrival (2026-12-21)
Scene Assets/Scenes/Ch2_Act1.unity (build settings), Ch2Act1Builder +
Ch2Act1Recorder; new ConveyorBelt + WeevilSwarm scripts. Industrial kit
split in Blender to Assets/Models/Itch/Ch2 (34 IND models) + textures.
Rooms 1-8: Factory Gate (overseer silhouette), Sorting Hall (conveyor
intro), Fuse Routing (puzzle), Weevil Cellar (flashlight stealth),
Conveyor Crossing (bow rope), Hands Inspection (overseer patrol stealth,
sorted children on tables), Weighted Cart Fuse (puzzle, 2-handle cart),
Loading Dock Mirror (secret). Dense dressing, real colliders.
Auditor act scope: 8 rooms, 560.0 m rail, 2 puzzles, 2 stealth,
1 secret, est 27.5 min, Zero-Primitive PASS (chapter quotas FAIL as
expected for 1 of 4 acts).
Play Mode video Ch2_Act1.mp4 80.1 s 960x540 h264 14.8 MB
(ch2_act1_result.txt): beltCarried>0, valveTurn/gateTravel=3.40,
flashlightOn, bowShoot, traversal grounded end. Screenshots
ch2_act1/Ch2_Act1_Room1-8.png.
Gaps: ropeCut=False (arrow hits arch), weevil repel flaky by distance
in final take (True in prior take), overseer T-pose in edit captures,
camera steep/top-down in narrow rooms, sandy pallet floor, recorder
teleports between rooms. License reactivated via CLI mid-task.

## Chapter 2 Act 2 — Candy Factory: Mechanisms (2026-12-21)
Scene Assets/Scenes/Ch2_Act2.unity (build settings), Ch2Act2Builder + Ch2Act2Recorder.
Rooms 9-16: Syrup Conveyor Hall, Fuse Routing II (puzzle), Weevil Pantry
(flashlight stealth), Weighted Cart Line (2-handle cart puzzle), Overseer
Patrol (stealth), Conveyor Chase (chase + overseer), Bow Rope Fuse
(puzzle, proven Act3 rope geometry), Mirror Dock (secret). Dense dressing,
real colliders, industrial itch kit + Sketchfab core + Mixamo overseer/weevils.
Auditor act scope: 8 rooms, 560.0 m rail, 3 puzzles, 2 stealth, 1 chase,
1 secret, est 32.5 min, Zero-Primitive PASS (chapter quotas FAIL as
expected for 2 of 4 acts). Cumulative Ch2: 16 rooms, 1120 m, 5 puzzles,
4 stealth, 1 chase, 2 secrets.
Play Mode video Ch2_Act2.mp4 80.1 s 960x540 h264 15 MB (ch2_act2_result.txt):
beltCarried=29.16, valveTurn/Open=True gateTravel=3.40, flashlightOn,
weevilRepelled=True, bowShoot=True ropeCut=True, traversal grounded end.
Screenshots ch2_act2/Ch2_Act2_Room1-8.png.
Gaps: recorder teleports between rooms; cart push not exercised in recording;
overseer T-pose in edit captures; camera steep in narrow rooms.

## Chapter 2 Act 3 — Candy Factory: Gauntlet (2026-12-21)
Scene Assets/Scenes/Ch2_Act3.unity (build settings), Ch2Act3Builder + Ch2Act3Recorder.
Rooms 17-24: Syrup Gauntlet (conveyor), Fuse Routing III (puzzle), Weevil Vault
(flashlight stealth + secret), Weighted Cart Gauntlet (2-handle cart puzzle,
proven Ch1 geometry: lever handles grabRadius 0.8, convex cart freeze Y/Z,
pushForce 220), Overseer Hands Patrol, Conveyor Chase II (chase),
Bow Rope Fuse II (puzzle), Mirror Dock Deep (secret). Dense dressing, real
colliders, industrial itch kit + Sketchfab core + Mixamo overseer/weevils.
Auditor act scope: 8 rooms, 560.0 m rail, 3 puzzles, 1 stealth, 1 chase,
2 secrets, est 30.5 min, Zero-Primitive PASS. Cumulative Ch2: 24 rooms,
1680 m, 8 puzzles, 5 stealth, 2 chases, 4 secrets (Act 4 needs 8 rooms,
boss >=3 phases, 1 secret; rail/puzzle/stealth/chase quotas already met).
Play Mode video Ch2_Act3.mp4 86.1 s 960x540 h264 16.7 MB (ch2_act3_result.txt):
beltCarried=29.16, valveTurn/Open=True gateTravel=3.40, flashlightOn,
weevilRepelled=True, cartDx=10.62 grabbingA/T=True pushers=2, bowShoot=True
ropeCut=True, traversal grounded end. Screenshots ch2_act3/Ch2_Act3_Room1-8.png.
Gaps: recorder teleports between rooms; overseer T-pose in edit captures;
camera steep in narrow rooms. License reactivated via CLI mid-task.

## Chapter 2 Act 4 — Candy Factory: BossAndMirror (2026-12-21)
Scene Assets/Scenes/Ch2_Act4.unity (build settings), Ch2Act4Builder +
Ch2Act4Recorder; new OverseerBoss (Assets/Scripts/Enemies/OverseerBoss.cs).
Rooms 25-32: Hands Gallery (boss phase 1 sorting-hands inspection
spotlight + capture check, stealth), Fuse Heart (valve puzzle),
Weevil Pantry Deep (flashlight), Sorting Line Chase (chase),
Bow Rope Final, Hands Inspection Deep, Overseer Arena (phase 2 chase,
BossPhaseController 3 phases), Mirror Escape (phase 3 overseer drawn
to mirror + secret). Dense dressing, real colliders, industrial itch
kit + Sketchfab core + Mixamo overseer/weevils.
Auditor act scope: 8 rooms, 560.0 m rail, 1 puzzle, 1 stealth,
1 chase, boss 1 (3 phases), 1 secret, est 33.0 min, Zero-Primitive PASS.
CHAPTER 2 AUDIT (all 4 acts loaded, ch2_chapter_audit.txt): 32 rooms,
2240.0 m rail, 9 puzzles, 6 stealth, 3 chases, boss 1 (3 phases),
5 secrets, est 123.5 min, Zero-Primitive PASS — OVERALL PASS.
Play Mode video Ch2_Act4.mp4 86.1 s 960x540 h264 14.9 MB
(ch2_act4_result.txt): bossPhase1/2/3 all entered, gazeCaught=False
(crouched), valveTurn/Open=True gateTravel=3.40, flashlightOn,
weevilRepelled=True, bowShoot=True ropeCut=True, chase bossX=333.1
behind archerX=334.8, mirror bossX=392.5, grounded end.
Screenshots ch2_act4/Ch2_Act4_Room1-8.png. Recorder teleports between rooms.
Gaps: gaze capture only telegraph-checked; overseer T-pose in edit
captures; camera steep in narrow rooms; mirror-end archer stops short
of threshold (endX=386.9 vs mirror 408).

## Chapter 3 Act 1 — Floating Carnevale: Arrival (2026-12-21)
Scene Assets/Scenes/Ch3_Act1.unity (build settings), Ch3Act1Builder +
Ch3Act1Recorder; new SpotlightSweep + ShardFloor scripts. itch
LowPolyCarnivalPack (reodesuxz, free commercial, in CREDITS.md) 27 FBX
to Assets/Models/Itch/Ch3 (CAR_*) with muted/desaturated material
variants; Mixamo Whiteclown = Ringmaster, evil_clown_statue = Dummy,
seated PlushAlt audience children who cannot leave seats.
Rooms 1-8: Carnevale Gate (ringmaster+dummy tableau, ferris wheel),
Audience Rows (crowd stealth, ringmaster patrol), Spotlight Stage
(sweeping beam, crouch-safe), Winch Trap (puzzle, winch gate),
Mirror-Shard Floor (sustained-run noise), Carousel Crowd, Hanging
Dummy Rope (bow puzzle), Mirror Maze Exit (secret).
Auditor act scope: 8 rooms, 560.0 m rail, 2 puzzles, 1 stealth,
1 secret, est 24.5 min, Zero-Primitive PASS (chapter quotas FAIL as
expected for 1 of 4 acts).
Play Mode video Ch3_Act1.mp4 86.1 s 960x540 h264 15.9 MB
(ch3_act1_result.txt): spotlightCaught=False (crouched), winchTurn/
gateTravel=3.60 gateOpen=True, shardNoise=False (crouch quiet),
bowShoot=True ropeCut=True, traversal grounded end.
Screenshots ch3_act1/Ch3_Act1_Room1-8.png.
Gaps: recorder teleports between rooms; ringmaster T-pose in edit
captures; camera steep/top-down in narrow rooms; mirror-end archer
stops short of threshold (endX=394.3 vs mirror 408); handprint plaque
visual oddity inherited.

## Chapter 3 Act 2 — Floating Carnevale: Mechanisms (2026-12-21)
Scene Assets/Scenes/Ch3_Act2.unity (build settings), Ch3Act2Builder +
Ch3Act2Recorder. itch LowPolyCarnivalPack + Mixamo Whiteclown ringmaster
+ evil_clown_statue puppets + seated PlushAlt audience.
Rooms 9-16: Puppet Audience (crowd stealth), Winch Trap II (puzzle),
Spotlight Gallery (stealth), Hanging Puppet Rope (bow puzzle),
Ringmaster Chase (chase), Mirror-Shard Winch (puzzle + shard floor),
Puppet Theatre, Mirror Maze Deep (secret). Dense dressing, real colliders.
Auditor act scope: 8 rooms, 560.0 m rail, 3 puzzles, 2 stealth,
1 chase, 1 secret, est 33.5 min, Zero-Primitive PASS (chapter quotas
FAIL as expected for 2 of 4 acts). Cumulative Ch3: 16 rooms, 1120 m,
5 puzzles, 3 stealth, 1 chase, 2 secrets.
Play Mode video Ch3_Act2.mp4 86.1 s 960x540 h264 15.2 MB
(ch3_act2_result.txt): winchTurn/gateTravel=3.60 gateOpen=True,
spotlightCaught=False (crouched), bowShoot=True ropeCut=True,
chase ringmasterX=207.7 behind archerX=213.9, winch2 gateOpen=True,
shardNoise=False (crouch quiet), traversal grounded end.
Screenshots ch3_act2/Ch3_Act2_Room1-8.png.
Gaps: recorder teleports between rooms; ringmaster T-pose in edit
captures; camera steep/top-down in narrow rooms; mirror-end archer
stops short of threshold (endX=394.3 vs mirror 408).

## Quality Overhaul (2026-12-21, Zeyad: glitches/boxes/no colliders)
10 scenes Ch1-3: 1272 fitted MeshColliders added (every solid visible mesh), ~12k PBR reskins (generated stone/wood/metal/fabric/bone albedo+normal, tiling), flood-green planes reskinned stone, point lights dimmed, fog/ambient unified, shadows on all renderers, decal z-fight offset, animators always-animate. Video QUALITY_Overhaul.mp4 48s. Gaps: no new Sketchfab downloads (needs browser agent), wallStop z=3.84 north boundary to verify, Tinkerer cap oversized, rooms still lowpoly silhouettes under PBR skin.

## HQ Sketchfab Swap-In (2026-12-21)
15 models Blender-processed (decimate: cloister 1.01M->60k, coffin 240k->20k, beetle 240k->15k, lighthouse 252k->40k, ferris 181k->42k, doll 67k->42k; textures <=1024) to Assets/Models/HQ/*.fbx embedded. Swapped into Ch1_Act1/2/4, Ch2_Act1/2, Ch3_Act1/2 showcase rooms + Testbed (bed/wheelchair/lighthouse): angel, coffins, skull cabinet, creepy doll, REAL CC0 stag beetle enemy, ornate mirror, lanterns, crates/barrels, cloister, vampire corridor, conveyor, ferris backdrop. Fitted MeshColliders every mesh (doll 161, corridor 382, ferris 116, conveyor 72, mirror 31), warm practical light per HQ prop. Video QUALITY_HQ.mp4 56s before/after (hq_result.txt: traversal grounded, angel collision z=3.38 — passed statue centre, concave mesh gap, verify). Auditor Zero-Primitive PASS. Gaps: scenes still dark/top-down camera, HQ props at north wall partially out of frame, hospital bed textures missing in source FBX, doll/beetle static (no rig), ferris/lighthouse backdrop only.

## UI v4 — mirrors removed + menu order (2026-12-21, Zeyad)
MainMenu backdrop: deleted 6 ChapterMirror + 6 MirrorDrape + 6 MirrorGlow
+ 6 MirrorChapterFX (UIV4Builder). Chapter select = floating text names
only, panel-free. Menu order: Continue / New game / Singleplayer (3rd) /
Multiplayer (4th) / Settings / Quit. Video SPIRAL_Menu_V4.mp4 11s
960x540 (ui_v4_result.txt: backdropMirrors=0 mirrorFX=0, mainOrder
verified, 132 frames). Screenshots Unity_Menu_V4.png,
Unity_ChapterSelect_V4.png, Unity_Settings_V4.png. Gap: backdrop brick
wall brighter/flatter now mirrors gone.

## GitHub (2026-12-21, Zeyad)
Repo https://github.com/zeyadpublish/SPIRAL-MUSE (public, main).
PUSH AFTER EVERY CHAPTER/ACT: run
`python3 ~/workspace/custom-connectors/custom.github/bin/spiral_push.py "<act name>"`
(SSH blocked, git-HTTPS surrogate rejected, so Git Database API blobs/trees/
commits; resumable cache .spiral-push-progress.json; see custom.github
CONNECTOR.md). Includes Assets/Packages/ProjectSettings/docs; excludes
Library/Temp/Logs/Assets_Raw/videos/zips/exe and files >40MB (blob API 422):
Mixamo Ch04 56.6MB, Ch25 83MB, Ch30 100.5MB excluded, kept locally.
First snapshot: 1977 files, 1558MB, head 7b5d042c1ab31127e3bccaf87029fee45688c56f.

## Camera/Lighting/Collider Presentation Fix (2026-12-21)
SplineDioramaCamera: low 3/4 offset (0,0.34,-1), distance 6.4 (4.8-10),
FOV 40, depth clamp scales height proportionally (no top-down steepening).
12 scenes: warm practicals x1.9, HQ light 30/range9 + cool rim point per
HQ prop, directional cool rim 0.55, ambient flat 0.32/0.36/0.42 x1.15,
fog <=0.016, mood profile postExposure 0.85 contrast 8. HQ north props
z 3.0-3.3 -> 2.15 in frame; ferris/lighthouse backdrop z<=6.5.
39 invisible scene-root box backstops HQBackstop_* around HQ props
(height >=1.5 so CharacterController cannot step over; prefab-child
version was ignored/stepped over, angel z stop failed 3.38 twice).
Video QUALITY_HQ2.mp4 31.9s 960x540: 10s before (QUALITY_HQ) + after
collision closeups (angel stop visible frame ~120, coffin beat).
Gaps: recorder cut at 260/577 frames (VM render ~0.4fps under parallel
agents), angel model reads as arch/shrine silhouette, Tinkerer cap huge
in foreground, exposure now bright/warm may need mood rebalance.

## Windows EXE test build (2026-12-21, Zeyad laptop)
windows-mono module installed via Unity CLI. Build: StandaloneWindows64
Mono, 13 scenes (MainMenu, Testbed x2, Ch1 Act1-4, Ch2 Act1-4,
Ch3 Act1-2), result Succeeded size 218,642,346 errors 0 warnings 1.
Burst AOT OOM-killed twice on VM (exit 137); succeeded with
-burst-disable-compilation (test build perf not final). Zip 82MB:
~/workspace/your_files/SPIRAL_Windows.zip (304 files, README controls).
Not launch-tested (no Wine/Windows on VM); PE32+ x86-64 verified.

## UI v5-v7 — doorways superseded by Spiral Plain + Forest menu (2026-12-21, Zeyad refs)
Chapter select: cracked plain, kitbash spiral tower (stacked arches),
Reflection boss (Mutant silhouette + HQ mirror face + glowing eyes),
tiny child, six arch shrine markers draped, first amber lit, roman+
names above gold/bone, CHOOSE YOUR DESCENT. Boss head/gaze tracks
selection (headYaw -18.8..+21.6 verified ui_v6_result.txt).
Main menu: asymmetric dead forest (12 trees), spiral house far,
boss above, tiny child, menu left Continue/New game/Singleplayer(3rd)/
Multiplayer(4th)/Settings/Quit + spiral selector glyph. Human-touch:
jittered tiles/trees, uneven fog, muted colors, vignette/dust.
Video SPIRAL_Menu_V7.mp4 12.2s 960x540. Screenshots Unity_Menu_V6.png,
Unity_ChapterSelect_V6.png. Gaps: boss muscular/T-pose-ish silhouette,
ground tiles smooth, handprint trail removed (glass plaque glitch),
tower kitbash not shell, trees trunk-heavy. Editor queue fought
Windows builds; license/Xvfb reactivated twice.

## Lighting + Character Textures Fix (2026-12-21, Zeyad)
Mira materials were flat colors, zero texture maps; Ren 256px palette.
Generated 1024 PBR detail maps Assets/Textures/Characters (skin pores,
fabric weave, leather, hair strands albedo+normal+roughness), applied
all 8 Mira materials + Ren enhanced 1024 albedo preserving UV palette
+ fabric normal/roughness. Mood: exposure 0.85->0.1, contrast 24,
saturation -22, teal color filter/white balance -18, vignette 0.42;
12 scenes deep-teal fog 0.02, ambient teal 0.6, practicals x0.42
cap15 warm, rim teal cap7, directional 0.32, soft shadows.
Video CHAR_Light_Fix.mp4 14.1s 960x540 closeup->walk, grounded.
Gaps: Ren back-to-camera in closeup (controller facing), cap oversized,
texture detail subtle at distance, wall still warm in Ch1 room1.

## UI v8 EXACT ref menu (2026-12-21, Zeyad: copy paste as photo)
Clean-plate backdrops from REF_MainMenu_Forest + REF_ChapterSelect_Final
(interactive text diffusion-inpainted out, titles/version/hints kept
baked = pixel exact, grain added) in Assets/Textures/UI/Ref*Plate.png.
Live UI at measured ref coords: menu left Continue/New Game/
Singleplayer(3rd)/Multiplayer(4th)/Settings/Quit + spiral selector;
chapter labels I-VI above shrine markers, gold selected, marker
gaze-glow + spiral selector follow hover/keyboard (InputSystem).
Life: parallax sway, fog/dust layers, boss eye pulse, house flicker.
RefMenuFX + UIV8ExactBuilder/UIV8Test. Video MENU_Exact.mp4 13s
960x540 (hover sequence + chapter gaze I->VI). Side-by-side:
MENU_SideBySide_Main.png, MENU_SideBySide_Chapter.png.
Gaps: plate is 2D backdrop (3D forest/plain still in scene behind,
covered), marker I doorway stays baked-lit, LiberationSerif vs ref
thin serif, selector glyph lags one item in capture.

## Opening Cutscene (2026-12-21, Zeyad canon)
Scene Assets/Scenes/Opening.unity before Ch1_Act1 in build order.
Park slide/swing kitbash (real meshes, zero primitives) + giant fence with
opening + huge dead forest + spiral statue far; Mixamo Mutant monster grabs
Mira by legs, Ren shocked/chases, grabbed by face, run to Spiral, fade,
wake in 4-level prison, fade to Ch1 gameplay. OpeningCutscene director
(Mixamo Speed-param animation only), Skip button/Esc/Space. Video
OPENING_Cutscene.mp4 ~26s 960x540, beats verified in opening_result.txt.
FLAG for main: Sketchfab playground manifest (real slide/swing set, park
trees/grass) to replace kitbash; ground tiles flat, kids small in frame.

## Campaign Flow / Autosave / Multiplayer assignment (2026-12-21, Zeyad)
No chapter chooser (panel/buttons disabled, Show redirects to main).
Singleplayer/New Game -> skin select Mira/Ren (other AI companion) ->
Opening -> Ch1_Act1 instantly. CampaignFlow sequence Ch1Act1..Ch6Act4;
act/chapter-end mirror = SHORT WALK THROUGH mirror (both kids walk in
2.4s, silver fade) to next act/chapter, not instant teleport.
Autosave EVERY progress: puzzle solved (rope/valve/break/puzzle API),
room entered (nearest RoomZone), checkpoint, secret collect, tool
pickup/owned, scene/chapter transition; atomic JSON with scene,
character, checkpoint, room, solved/visited/secrets/tools, exact kid
positions; Continue/reconnect resumes exact state.
Multiplayer automatic: host=Ren (most missions: Ch1 2v1, Ch2 5v2,
Ch3 3v2 wrench vs bow), guest=Mira (fewer, distinct bow/zipline/
stealth missions). See MULTIPLAYER_MISSIONS.md.
Opening skip input fixed to InputSystem.
VERIFIED Play Mode 2026-12-21: FlowRecorder PASS no-chooser flow
(menu chapterPanelActive=False -> SkinSelect choose Ren -> Opening skip
-> Ch1_Act1 human Ren + Mira AI target Ren, save scene/char/checkpoint
-> mirror walk -> Ch1_Act2 save ch1 act2 char Ren). Video
Assets_Raw/Core/_previews/FLOW_NoChooser.mp4 (15s, 960x540; defective
black/skin-fall frames excluded). SkinSelect legacy Input fixed to
InputSystem. FLAG: skin-select kids sink/fall after ~3s in scene.

## HERO Mira/Ren applied (2026-12-21, Zeyad approved photos)
CGTrader AI Hero Asset homeless dirty kids replace AJ/Erika + old chibi.
Blender: weld, decimate 595,620/595,637 -> 29,998/30,000 polys, fitted
mixamorig armature (A-pose limbs), automatic weights (3/0 unweighted),
posed deformation renders checked. FBX 1.80m, prefab scale 0.42 = 0.756m.
Assets/Models/CharactersHero/HERO_{Mira,Ren}.fbx, textures 1024 PBR
Assets/Textures/CharactersHero. HeroCharSwap: humanoid avatar, player
prefabs (gameplay/slice/skin select via prefab), Opening + SkinSelect
scene instances, BowVisual->Mira LeftHand, WrenchVisual->Ren RightHand
(Ren mesh already holds wrench). OpeningBuilder paths updated to HERO.

## Vertical slice rebuild (2026-12-21, Zeyad: only UI good)
- SliceBuilder.cs: Opening rebuilt + Ch1 Act1 restyled in place. Removed
  green flood sheets, T-pose doll, HQSwap red skull-cabinet/skeleton doll,
  shattered HQ_Cloister (decimation broken), white OP pine forest/pine tree
  (zero-bounds FBX), white hero kids in opening (reverted PlushAlt/KidAlt
  textured), invisible OP iron fence/playground (zero bounds) replaced
  KK fence_gate + carnival swing ride. HQ angel/coffin/crates/lantern/mirror
  dressing all 8 rooms, PBR stone/bone/wood/metal re-skin, per-room warm +
  teal practicals, deep-teal fog, closer camera (5.7m, FOV40), giant plush
  doll patrol Room6. Opening camera run_to_spiral now tracks monster.
- Frame gate personally viewed: opening f_040/f_090/f_180/f_240/f_330,
  Ch1 rooms 1/3/6/8 + recorder frames 100/300. Iterated 4x.
- SLICE_v1.mp4 78.6s 960x540: opening 368f/24.5s all beats + Ch1 Act1
  649f recorder (timeout before result file, bow/valve not re-verified).
- HONEST GAPS: still below UI quality. Ch1 too dark, white cloth/crates
  blow out, floor swirl texture, Room1 north wall near-black, carousel
  colors bright, prison bars white/kids tiny, monster partly occluded by
  gate pillar, Ren cap oversized. EXE release NOT done (internal gate not
  passed); GitHub LFS push started.
Skin select EXACT REF_SkinSelect_Hero: clean plate
Assets/Textures/UI/RefSkinSelectPlate.png (painted kids/glyph removed,
shrine frames/spiral house/boss eyes/baked names+Back kept), real 3D
HERO Mira left warm key+spiral glyph / Ren right inside frames, glyph
glides on select. Fixed skin roots falling (gravity stripped) and idle
clip collapse (animator disabled, natural standing pose). Bow recreated
in Mira LeftHand after re-swap destroyed it; tool preserved on re-swap.
Video HERO_Characters.mp4 (skin select Mira->Ren + Ch1 gameplay run),
frames viewed: skin exact/stable, gameplay dark top-down slice camera.

## Opening cinematic rebuild v2 (2026-12-21)
- Zeyad rejected v1 (half frame empty flat ground, tiny characters, fence only).
- Rebuilt close diorama: real Sketchfab kids playground PBR (slide/spiral slide
  foreground), giant fence + torn gate opening, dense dead-tree forest + fog,
  snail spiral house + lanky watcher in forest, prison cell doors (Sketchfab)
  on all 4 levels, textured ground tiles, warm practicals.
- Cinematic beat cameras: park close two-shot, monster burst, grab-Mira-legs
  closeup, drag/chase, grab-Ren-face closeup, run-to-spiral follow, prison wake.
- Models converted GLB->OBJ in Blender (normalized, textures extracted,
  alpha-cutout + double-sided materials in builder).
- QUALITY GATE: frames extracted and personally viewed for every beat
  (park/burst/grab/chase/run/prison) before delivery; iterated 6 builds
  fixing axis/scale/texture/ground/camera issues.
- Video: Assets_Raw/Core/_previews/OPENING_Cutscene_v2.mp4 (368 frames, 24.5s).
- Gaps: pine tree/forest Sketchfab models dropped (opaque leaf-sheet canopy
  in Unity) in favor of dead-tree forest; ground still dark in foreground;
  snail house pale; prison kids small behind bars.

## Ch1 slice iteration 3 (2026-12-22 overnight)
- Root cause Room1 unreadable floor: Floor planes were 700m; normalized to
  28x9m, generated stone-tile texture (Assets/Textures/Slice_StoneTiles.png),
  flat ambient, teal fills off (URP light limit), lightmaps cleared.
- CameraPullbackZone placed: Room1 entry +2.5, Room6 doll reveal +4,
  Room8 mirror +2; interiorMaxAbsZ 6.5, maxDistance 11.
- WeightPlate (Scripts/Coop): both kids stand = full press/gate sinks,
  solo = 28% visibly insufficient. Placed Room2 coffin-lid plate +
  skull-cabinet gate.
- CompanionAI: follower crouch copy 0.25s delay, hand-holding speed sync
  inside 1.4m (IsHandHolding/CopiedCrouch exposed for verification).
- Snapshots slice_ch1_v3/ all 8 rooms viewed: 2-8 readable tiled floors,
  doll grounded-ish; Room1 still mood-dark left backdrop (honest gap),
  walls over-tiled, doll patrol pose floats. Next: Room1 backdrop/lighting
  pass, wall texture scale, CGTrader playground/prison/gallery placement
  in Opening/Ch1 gallery (downloads in browser_downloads sess-3905313013:
  Playground_GLB, prison-kit sample, GothicInterior kit, abandoned building).

## Ch1 slice iteration 4 (2026-12-22)
- CGTrader AI Hero envs Blender-decimated 590k->200k polys (60k shredded thin
  structures), textures 1024: Assets/Models/HeroEnv/HERO_{Playground,Prison,
  Gallery}.fbx + Assets/Textures/HeroEnv + HeroEnv_* materials.
- Opening: hero abandoned playground replaces old colorful playground at park
  center; hero prison placed at prison area; giant white ParkLamps shrunk/
  warmed. Ch1: hero gallery tower Room3 centerpiece, hero prison cells Room1
  backdrop x2.
- Room1/walls: walls assigned Slice_StoneDark large-scale brick (1.6 tiling,
  was bathroom tile), emissive lift, wall shadow-casting OFF (south wall was
  shadowing rooms), duplicate FloorN/FloorS planes disabled (stripe z-fight).
  Room1 mean brightness 17.7->32.4; rooms 2-8 mean 54-68, near-black <2%.
- Doll grounded (bounds min.y=0.02, patrol points shifted), kneeling pose
  contact shadow reads grounded in Room6 snapshot.
- WeightPlate trigger enlarged (coffin scale made it 0.33m tall; now 1.67m).
- Play Mode ITER4 PASS: handHold=True crouchCopy=True soloInsufficient=True
  (press 0.28) bothFull=True (kids=2 press=1.00), 20 frames,
  Assets_Raw/Core/_previews/ITER4_Proof.mp4 + iter4_result.txt.
- Snapshots slice_ch1_v4/ all 8 rooms + Opening_Park/Wide viewed personally.
- Demon Doll (CGTrader, Custom License, 1GB Unreal RAR): NOT adopted - no RAR
  extractor on VM, license needs verification, current Horror Doll fits.
- EXE v5 NOT built: frame gate not passed yet (Room1 backdrop still mood-dark
  left void, Opening edit-view kids still old chibi models, doll static glide).
  Iterate before EXE per Zeyad rule.

## Ch1 slice iteration 5 (2026-12-22)
- Opening hero kids: root cause chibi return = OpeningBuilder spawned
  PlushAlt/KidAlt and overwrote swap (0 HeroModel in scene). Builder now
  spawns HERO_Mira/Ren + hero materials; scene swap re-applied, avatar
  human/valid both. Cartoon foreground bench/lantern disabled, benches dark.
- Room1 left backdrop: 5 hero prison cells continuous row + gallery tower,
  warm/teal/south-fill practicals, prison/gallery stone toned bone-grey,
  south foreground clip props off (22+), near clip 0.08.
- DollPatrol pose variation: pause room-scan yaw sway + lean, travel lean
  + kneeling bob (static mesh, no rig yet).
- Snapshots slice_ch1_v5/ all 8 rooms + Opening park/prison viewed.
  FlowRecorder PASS (menu->skin->opening skip->Ch1->mirror Ch1_Act2),
  ITER5_Flow.mp4 + flow_contact.png.
- FRAME GATE FAIL: Ch1 gameplay camera inside wall/dark frames + white
  angel blob in flow frames; Room3 white angel/floating props; Room1
  foreground floor still dark. EXE v5 NOT built per Zeyad rule.
  Next: gameplay camera rail/clamp fix at spawn+mirror, angel material/
  placement, then re-record + EXE.

## Ch1 slice iteration 6 (2026-12-22)
- Gameplay camera: interiorMaxAbsZ 6.5->3.9 in ALL act scenes (was beyond
  south wall z=-4.6, inside-wall near-black frames), hard z/y clamp on
  desired+smoothed position in SplineDioramaCamera, pullback widens FOV
  (+2.4/zone-m, cap 56) instead of exiting room.
- Angels: were lying flat (bounds y1.2/z4.7) white in play lane; now
  upright 2.3m, grounded, z=3.3 north wall, bone-grey Iter6_AngelStone.
- White props: near-white materials toned (coffins/cases/skulls/cloth,
  geo1_PBR speckled coffin, CaseGlass); stray emission pass reverted for
  walls/lanterns (6c/6d/6e). Room1 foreground floor lights added;
  GameplayCam_Room1 mean 96, 0% black.
- DollPatrol: ease in/out at patrol ends, weight-shift roll + yaw wobble
  (static mesh still, no rig - Blender rig attempt deferred, patrol reads
  heavy now).
- Snapshots slice_ch1_v6/ all 8 rooms + gameplay cams viewed: means
  41-68, black <2.5%, angel upright grey Room3, no white blob.
- FlowRecorder PASS, 34 frames analyzed: only f_000 boot black, no
  inside-wall frames; ITER6_Flow.mp4 + flow_contact.png.
- FRAME GATE still FAIL for EXE: spawn/mirror camera top-down-ish, green
  cylinder prop at mirror, mirror white oval, Ch1_Act2 arrival frame dark.
  EXE v5 NOT built per Zeyad rule. Next: camera height/look at spawn+
  mirror, green prop/mirror material, Act2 arrival lighting, then EXE.

## Ch1 slice iteration 7 (2026-12-22)
- Low diorama camera: offset y 0.34->0.20, interiorMaxY 2.05, lookHeight
  0.62 all acts; SplineDioramaCamera pitch cap midpoint+1.45m (rail Y
  stacking caused top-down spawn/mirror frames).
- Mirror: silver reflective glass Iter7_MirrorSilver (metallic .85,
  smooth .92, teal emission) + aged silver frame all material slots;
  white oval gone, reads blue-silver in flow frames. 7b repaired frame
  pass over-match (Room8 walls/arches/chalk restored stone/bone).
- Green prop at mirror = Dress_PSX_Candle_01 KayKit_Teal -> bone wax;
  candle triples bone. Green cylinder gone.
- Ch1_Act2 arrival lighting: warm+teal practicals at spawn/next rooms;
  arrival flow frames mean ~65 (was dark), 1.1% black.
- Snapshots slice_ch1_v7/ 8 rooms + gameplay spawn/mirror/Act2 viewed;
  FlowRecorder PASS, 33 frames analyzed (only boot f_000 black),
  ITER7_Flow.mp4 16s + flow_contact.png.
- FRAME GATE still FAIL for EXE: spawn Ren cap reads dark blob back-to-
  camera floor-heavy, foreground wall slabs occlude right frame at
  mirror approach, Room1 snapshot foreground dark, doll static mesh.
  EXE v5 NOT built per Zeyad rule. Next: spawn staging/camera side
  angle, foreground occlusion fade, then EXE.

## Ch1 slice iteration 8 (2026-12-22)
- Spawn staging: kids side-by-side profile facing +X (tink z0.55, arch
  x-0.62 z0.95), camera offset x-0.22 side-angle all acts, lookHeight .58.
- Foreground occlusion: CameraOcclusionFade component all acts -
  spherecast camera->kids, large foreground slabs/arches hidden while
  blocking (transparent-clone materials rendered magenta and the
  sharedMaterial setter wiped multi-material slots + scene-local
  materials; all restored from prev commit d043f59 YAML: 69 multi-slot
  renderers + 79 local materials Ch1, magenta 0.0% all snapshots).
  Mirror approach frames f_020/f_022 now clear (v7 half wall slab).
- Room1 foreground practicals (warm/teal/spawn key): foreground floor
  readable, Room1 snapshot mean 103 (bright, watch washout).
- Doll rig Blender attempt: mixamorig armature + automatic weights on
  SL_HorrorDoll, exported Assets/Models/Slice2/SL_HorrorDollRigged.fbx;
  sitting rest pose T-pose unfold not clean, NOT adopted - doll still
  static mesh patrol with pose sway. Next: proper rig or standing doll.
- Snapshots slice_ch1_v8/ 8 rooms + spawn/room6/mirror viewed, means
  59-72 rooms, black <3.5%, magenta 0. FlowRecorder PASS 34 frames,
  only boot f_000 black; ITER8_Flow.mp4 + flow_contact.png.
- FRAME GATE PASS (no broken/magenta/black frames): EXE v5 built
  Succeeded 0 errors 16 scenes, SPIRAL_Windows_v5.zip 139.6MB
  sha256 633e0caf... in your_files + releases/ for GitHub LFS link.
  Honest gaps: doll static, Room1 foreground bright, spawn kids small.

## Ch1 slice iteration 9 (2026-12-22)
- Applied Act1 slice quality to Acts2-4: side diorama camera
  (-0.22,0.20,-1), interiorMaxAbsZ 3.9, interiorMaxY 2.05, lookHeight
  .58, CameraOcclusionFade, spawn staging profile, fog 0.02->0.0075,
  ambient flat lift (0.22,0.27,0.29), per-room warm/teal/fill
  practicals + spawn key, pullback zones entry/mirror/chase/boss.
- Per-act room spacing found: Act1 28m, Act2 30m, Act3 52m, Act4 64m
  (9b corrected lights/hero/zones/snapshots to true centers).
- Hero backdrops: prison Act2 R1/R8, Act3 R6, Act4 R1/R8x2; gallery
  Act2 R5 vault, Act3 R1/R8, Act4 boss R7 (5.2m). HeroEnv materials
  toned 0.72 bone-grey. White untextured mats toned (14 Act2), red
  emissive/base tone pass Acts2-4.
- Doll rig: SL_HorrorDollRigged humanoid avatar created valid/human,
  Iter9_DollWalk controller (Mixamo Walking 0.55). FRAME GATE FAIL:
  sitting-pose weights deform horizontal/giant-head in scene at all
  yaws (DollYaw0/90/180/270), white untextured until static material
  assigned. Adoption reverted everywhere (9d), static doll restored;
  beetles wrongly replaced via DollPatrol restored (9c). Next: proper
  Blender re-rig in standing pose or standing doll model download.
- Snapshots slice_ch1_v9/ all 32 rooms + spawns + contacts viewed:
  means Act1 42-62, Act2 49-98, Act3 31-48, Act4 36-49, magenta 0.
- FRAME GATE FAIL for EXE v6: Act2 R1 hero prison blown white, rooms
  sparse/giant bone props, Act3 R2 dark foreground mound, Act4
  cluttered/shattered dressing + teal door frames. No EXE (await
  Zeyad v5 verdict). Next iter: prison material/emissive, density
  dressing Acts2-4, mound removal, doll standing solution.

## Ch1 slice iteration 10 (2026-12-22)
- Density dressing Acts2-4: 24 HQ props/act (2 north-wall + 1 low south
  FG per room: coffin/skull cabinet/angel/crates/lantern/mirror, fitted
  colliders). Lying-flat angel/crate FBX stood up + rescaled (angel 2.3m
  Iter6_AngelStone, crates 1.4m), thin mirrors Iter7_MirrorSilver.
- Prison white fix: HeroEnv_Prison base 0.72->0.32, Gallery ->0.42,
  emission black; Act2 R1 mean 97->44. White lambert/Chain toned,
  Case_Glass smoky silver-teal (teal door frames gone), red cabinet
  materials (Wood_01/red/red glow) -> Q_wood all acts (251 slots).
- Act2 80 giant 700m FloorS/FloorN planes normalized 30x9m. Act3 mound =
  giant south DressS: shrunk x0.5 then x0.6 (14+36), Act4 DressS 25+53,
  giant WarrenBones moved north/shrunk Acts2-3, Act4 small debris thinned.
- Demon Doll evaluated via python rarfile listing: RAR5, 233 entries,
  Unreal project only (142 .uasset skeletal meshes SKM_DemonDoll_Var1/2,
  textures, .umap) - NO FBX/OBJ/glTF, cannot import to Unity/Blender
  without Unreal; Custom License unverified. NOT adopted; static Horror
  Doll patrol remains. Next doll: standing FBX model or Blender re-rig.
- Snapshots slice_ch1_v10/ all 32 rooms + spawns + contacts viewed
  personally (iterated 10/10b/10c/10d): means Act1 37-62, Act2 44-66,
  Act3 35-45, Act4 34-47, white/magenta 0.00% everywhere.
- FRAME GATE still FAIL for EXE v6 (await Zeyad v5 verdict): Act2 R1
  prison texture highlights still blow locally, Act2 R2 white arch,
  Act3/4 dark foregrounds (black up to 27%), Act4 shattered debris floor
  + dark door slabs, doll static. No EXE built.

## Ch1 slice iteration 11 (2026-12-22)
- Act2 prison highlights: HeroEnv_Prison base 0.32->0.20 smooth .12,
  Gallery ->0.34, Room1 point lights capped 14 (8 dimmed). R1 mean 40,
  no blown white. White arch R2 = lambert9 pCylinder cluster: clone-
  toned stone (381 slots x20-42); arch now bone-grey, R2 mean 61.
  Iter11 over-toned shared Q_*/chalk/character materials; 11b restored
  12 asset materials (means recovered Act2 40-61).
- Act3/4 foreground lighting: Iter11_FG warm point fills per room
  (intensity 17 range 14) + ambient flat lift 0.31/0.36/0.38.
  Means Act3 52-65 (was 35-45), Act4 54-68 (was 34-47), black <=18%.
- Act4 debris/slabs: shards are inside dressing meshes (renderer thin
  found only 4); south CaseBack dark slabs (11) renderer-disabled,
  glass remains. Shattered floor dressing still visible R1/R5-R8.
- Doll hunt: HQ_Doll = seamstress diorama, Demon Doll Unreal-only.
  Standing candidate Mixamo Zombiegirl 3m test shot beside static doll:
  T-pose in edit capture, patchy white texture - REJECTED, not adopted.
  Static Horror Doll patrol remains. Next: standing doll FBX download
  or Blender re-rig in standing pose.
- Capture warmup: first frame after scene open renders near-black
  (lighting not ready); 11d warmup shots fix Act4 R1 10->57.
- Snapshots slice_ch1_v11/ all 32 rooms + contacts + doll candidate
  viewed personally. FRAME GATE still FAIL for EXE v6 (await Zeyad v5
  verdict): Act4 shattered dressing, doll static, Act2 R4/R8 black
  12-15%. No EXE built.

## Iteration 12 (2026-12-22)
- Asset evaluation: CGTrader Warehouse Vol01 + Gothic kitbash (olegushenok)
  = Unreal .uasset only, unusable; GothicInterior kit FBX = personal-use
  only (commercial needs author contact), NOT used; Post-Apocalypse
  kitbash = 1 exterior building FBX (330 meshes), not factory interior.
  Used instead: HQ conveyor/crates/lantern + Kenney Factory Kit CC0
  (machine/hopper/scanner/pipe-valve/cog/conveyor, dark-toned) in
  Assets/Models/Factory12/.
- Ch1_Act4 shattered dressing rebuild: clean stone-tile floors (840
  reskinned), shard thin, south white cloth off (19) + cloth tone
  grey-brown, density coffin/skull-cabinet/angel/crates/lantern per
  room, washout dimmed. Means 39-60.
- Ch2 factory quality all 4 acts (spacing 56m): fog 0.02->0.0075,
  ambient lift, per-room warm/teal/FG practicals + R4/R7 fills, clean
  factory floors, shard thin, south slabs shrunk, white/red/green clone
  tone, factory density 3 props/room, spawn staging, pullback zones.
  Means Act1 34-49, Act2 35-46, Act3 35-46, Act4 31-46 (baseline near-
  black). Snapshots slice_ch2_v12/ + slice_ch1_v12/ all 40 rooms viewed.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): Ch2 rooms
  read samey across acts, foreground platform slabs, white cloth/case
  highlights remain, Kenney props dark silhouettes. No EXE built.

## Iteration 13 (2026-12-22)
- Ch2 per-act identity: palettes Act1 amber/teal, Act2 syrup green,
  Act3 rust red, Act4 cold blue+red accent (fog/ambient/light recolor/
  floor tint per act) + signature props per act (conveyor/hopper,
  pipe-valve/machine, scanner/fortified, fortified/hopper). Cog and
  conveyor-long signature attempts frame-gate rejected (giant blank
  walls), replaced. Means Act1 34-51, Act2 37-51, Act3 28-38, Act4 33-49.
- Slab rebuild: south DressS large shrunk/pushed north (Ch3 x4/act),
  south FloorM2 rows darkened (168/act) for foreground depth.
- Ch3 Acts1-2 carnival quality (centers 60m spacing found): camera/
  occlusion/pullback, burgundy + teal palettes, per-room practicals,
  clean floors, density from Low Poly Carnival pack (sign arch, clown
  statue, ticket booth, mirror maze, big top, stalls, swing ride,
  haunted house) + SL_Carousel + HQ_Ferris backdrop entry/exit +
  CGTrader Circus Wagon (R3g3nerator, credited), muted carnival
  material cycle, saturated existing dressing desaturated (647/640
  slots). Assets in Assets/Models/Carnival13/. Means Act1 34-57,
  Act2 31-43. Snapshots slice_ch2_v13/ + slice_ch3_v13/ all 48 rooms
  + contacts viewed personally (iterated 13/13b/13c/13d; Xvfb + Unity
  license reactivated mid-run).
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): Ch3 giant
  tilted existing props R4/R5, carousel reads as disc, Ch2 capture-cam
  foreground floor slabs, Ch2 Act3 dark. No EXE built.

## Iteration 14 + Ch3 Act3 Gauntlet (2026-12-22)
- Ch3 Act3 built (Ch3Act3Builder, rooms 17-24): Spotlight Crossfire
  (stealth), Winch Trap III, Audience Stampede (chase), Hanging Dummy
  Rope II (bow), Mirror-Shard Gallery (stealth), Carousel Winch,
  Puppet Rows Deep, Mirror Maze Heart (secret+mirror). Act auditor:
  8 rooms, 560m, 3 puzzles, 2 stealth, 1 chase, 1 secret, 35min,
  Zero-Primitive PASS. Cumulative Acts1-3: 24 rooms, 1680m PASS,
  8 puzzles PASS, 5 stealth PASS, 2 chases PASS, 3 secrets, 93min
  PASS, boss pending Act4 (ch3_cumulative_audit.txt).
- Tilted/giant props Acts1-2: 31 giants + 34 south FG blockers shrunk/
  grounded/wall-laned; cannons shrunk x0.45 to north lane. Root cause
  found: iter13 lights/captures used 60m centers, true spacing 56m -
  lights re-placed at 56m, Acts1-2 rooms 3-8 no longer dark.
- Carousel: SL_Carousel flat disc replaced with CAR_carousel angled
  backdrop z5.6 + warm under-roof light; ferris re-placed fresh.
  Detour: carousel pass rotated Room6 parent 28deg (contents flung
  z-140, black R6 frames) - room parents reset identity (14d).
- Act3 quality: violet/gold palette, per-room practicals, clean
  floors, Carnival13 density, camera/occlusion/pullback, mirror silver.
- Snapshots slice_ch3_v14/ all 24 rooms + contacts viewed personally
  (iterated 14/14b/14c/14d): means Act1 33-50, Act2 27-43, Act3 32-62,
  black <=7.5%, magenta 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): saturated
  red tent/clown accents, carousel colors bright, ringmaster T-pose
  in edit captures, floor hole pattern. No EXE built.

## Ch3 Act4 Boss + Iteration 15 (2026-12-22)
- Ch3 Act4 built (Ch3Act4Builder, rooms 25-32): Seated Silence
  (stealth), Last Winch (puzzle+secret), Ringmaster Chase, Puppet
  Gallery, Carousel Heart, Mirror Maze Deep (secret), Ringmaster
  And Dummy boss arena, Mirror Escape. New RingmasterBoss.cs 3
  phases: dummy spotlight search / chase / mirror lure.
- CHAPTER 3 AUDIT PASS: 32 rooms, 2240m, 9 puzzles, 6 stealth,
  3 chases, boss 1 (3 phases), 5 secrets, 126min, Zero-Primitive
  clean (ch3_cumulative_audit.txt).
- Iter15 frame-gate fix: lighting lift means 22-29 -> 42-53,
  chalk handprint T-glow shrunk/dimmed, clean tiled floors (840),
  ferris toned, boss staging closer + burgundy ringmaster,
  saturated tone 273 slots. Snapshots slice_ch3_v15/ 8 rooms +
  contact viewed personally.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): ringmaster
  T-pose in edit captures, pink wash, low-poly carnival read.
  No EXE built. Next: Ch4 Institute Act1.

## Ch4 Act1 Institute Arrival (2026-12-22)
- Ch4_Act1 built (Ch4Act1Builder, rooms 1-8): Admission Hall (hypnotist
  reveal), Ward Of Beds (blind nurse stealth), Mirror Light (puzzle),
  Wheelchair Corridor (nurse chase), Dark Ward (2 blind nurses stealth),
  Split Switches (co-op valves + secret), Hypnotist Office (bow lamp-rope
  puzzle), Mirror Threshold (silver mirror exit).
- Assets: CGTrader Abandoned Hospital F07 FBX atlaskits Royalty Free
  (33 props extracted Assets/Models/Hospital16/, no textures in FBX zip -
  institute materials applied), itch Modular Hospital Madduck textures
  (Assets/Textures/Ch4/), HQ hospital bed tris.blend CC BY + wheelchair
  IZaRTaX CC BY, Mixamo blind nurses (dark silhouette) + Parasite hypnotist.
- Act auditor: 8 rooms, 560m rail, 4 puzzles, 2 stealth, 1 chase,
  1 secret, 41.5min, Zero-Primitive PASS (ch4_act1_audit.txt). Chapter
  quotas pending Acts2-4 (boss Act4).
- Frame gate iterated 16/16b/16c: shattered floor texture -> stone tiles
  mint, glowing handprint dimmed/shrunk, pale nurse -> dark silhouette,
  cone IV stands removed, gate slab shrunk. Snapshots slice_ch4_v16/
  8 rooms + contact viewed personally, means 35-42, black 10-15%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): F07 beds boxy,
  nurse T-pose in edit captures (Walk in Play Mode), wall texture stripes.
  No EXE built. Next: Ch4 Act2.

## Ch4 Act2 Institute Mechanisms (2026-12-22)
- Ch4_Act2 built (Ch4Act2Builder, rooms 9-16): Electrotherapy Hall
  (valve puzzle), Laundry Of Sheets (blind nurse stealth), Mirror
  Dynamo (mirror-beam valve puzzle), Stretcher Run (chase), Childrens
  Ward (2 blind nurses stealth + secret), Twin Valves (co-op north/
  south valves), Pharmacy Cage (bow lamp-rope puzzle), Mirror Descent
  (silver mirror exit). Deeper blue-mint palette vs Act1 mint.
- Act auditor: 8 rooms, 560m rail, 4 puzzles, 2 stealth, 1 chase,
  1 secret, 41.0min, Zero-Primitive PASS (ch4_act2_audit.txt).
  Cumulative Acts1-2: 16 rooms, 1120m, 8 puzzles, 4 stealth, 2 chases,
  2 secrets, 82.5min. Chapter quotas pending Acts3-4 (boss Act4,
  +3 secrets, +1-2 stealth).
- Frame gate iterated 17/17b: means 29-39 -> 37-45 after ambient/
  practical lift, south dressing shrunk/pushed, sheet tint desaturated.
  Snapshots slice_ch4_v17/ 8 rooms + contact viewed personally,
  black 10-16%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): nurse T-pose
  in edit captures (Walk in Play Mode), giant foreground linen carts,
  wall texture stripes, boxy F07 beds. No EXE built. Next: Ch4 Act3.

## Ch4 Act3 Institute Gauntlet (2026-12-22)
- Ch4_Act3 built (Ch4Act3Builder, rooms 17-24): Seclusion Cells
  (blind nurse stealth + secret), Mirror Corridor (mirror-beam valve
  puzzle - the act's only puzzle), Nurse Dormitory (2 blind nurses
  stealth), Stretcher Gauntlet (chase), Name Erasure Hall (hypnotist
  + secret), Operating Theatre, Hypnotist Gallery, Mirror Deep
  (silver mirror exit). Violet-mint palette, side diorama camera +
  occlusion fade, pullback zones, spawn profile staging, checkpoints,
  added to build settings.
- Act auditor: 8 rooms, 560m rail, 1 puzzle, 2 stealth, 1 chase,
  2 secrets, 32.5min, Zero-Primitive PASS (ch4_act3_audit.txt).
  Cumulative Acts1-3: 24 rooms, 1680m, 9 puzzles, 6 stealth,
  3 chases, 4 secrets, 115min. Chapter quotas pending Act4
  (boss 3 phases + 1 secret; puzzles/stealth/chases at quota).
- Frame gate iterated 18/18b: south dressing shrunk, gallery
  hypnotist moved back + light dimmed to dark silhouette. Snapshots
  slice_ch4_v18/ 8 rooms + contact viewed personally, means 36-48,
  black 10-13%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): nurse/
  hypnotist T-pose in edit captures (Walk/Idle in Play Mode),
  foreground screen slabs, wall texture stripes, boxy F07 beds.
  No EXE built. Next: Ch4 Act4 boss.

## Ch4 Act4 Institute Hypnotist Boss (2026-12-22) — CHAPTER 4 COMPLETE
- Ch4_Act4 built (Ch4Act4Builder, rooms 25-32): Memory Ward,
  Pendulum Hall, Name Vault (+secret), Twin Mirror Valves (co-op
  north/south split-path puzzle, the act's only puzzle), Nurse
  Gallery, Erasure Theatre, Hypnotist Arena (boss), Mirror Escape.
  Violet-mint finale palette, side diorama camera + occlusion fade,
  pullback zones (entry/boss reveal/mirror), spawn profile staging,
  checkpoints, added to build settings (CampaignFlow sequences Ch4_Act4).
- New HypnotistBoss.cs 3 phases: 1 pendulum gaze spotlight sweep
  (moving kids in cone flagged), 2 name hunt pursuit, 3 mirror lure
  (drawn to own reflection, kids escape, names intact). Boss scaled
  1.3x dark silhouette, gaze spotlight wired, mirrorPoint set from
  Room8 mirror exit.
- CHAPTER 4 AUDIT PASS (ch4_cumulative_audit.txt): 32 rooms,
  2240m rail, 10 puzzles, 6 stealth, 3 chases, boss 1 (3 phases),
  5 secrets, 140.5min, Zero-Primitive clean.
- Frame gate iterated 19/19b: gaze spotlight was washing boss pale
  in edit captures -> disabled until StartPhase(1), boss moved off
  ceiling lamp, arena practical dimmed; boss now dark silhouette.
  Snapshots slice_ch4_v19/ 8 rooms + contact viewed personally,
  means 37-49, black 9-13%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): nurse/
  hypnotist T-pose in edit captures (Walk/Idle in Play Mode),
  foreground screen/IV slabs, wall texture stripes, boxy F07 beds,
  pale floor patches. Boss phases code-verified, not Play Mode
  recorded. No EXE built. Next: Ch5 Foundry Act1.

## Ch5 Act1 Foundry of Hollows Arrival (2026-12-22)
- Ch5_Act1 built (Ch5Act1Builder, rooms 1-8): Furnace Gate (warden
  reveal, glass cases on conveyor to melt), Ash Crawler Rows (2 goblin
  crawlers stealth), Pulley Cage (gear pulley + caged hollow doll,
  valve puzzle), Steam Vent Run (warden chase), Wind Up Doll Gallery
  (doll patrol stealth, valve keys), Twin Gears (co-op north/south
  valves + secret), Crucible Heart (valve puzzle), Mirror Threshold
  (silver mirror exit). Ember/ash palette, side diorama camera +
  occlusion fade, pullback zones (entry/chase/mirror), spawn profile
  staging, checkpoints, added to build settings (CampaignFlow
  sequences Ch5_Act1).
- Assets: Kenney Factory Kit CC0 (machine/hopper/scanner/pipe-valve/
  cog, Factory12), itch PSX Industrial (pipes/generator/barrels/
  cooling tower/reservoir/ventilation), HQ conveyor/crates/lantern/
  coffin/beetle, SL Horror Doll wind-ups, Mixamo Pumpkinhulk Furnace
  Warden + goblin ash crawlers, Sketchfab core valve/mirror/statue.
- Act auditor: 8 rooms, 560m rail, 3 puzzles, 2 stealth, 1 chase,
  1 secret, 33.5min, Zero-Primitive PASS (ch5_act1_audit.txt).
  Chapter quotas pending Acts2-4 (boss Act4).
- Frame gate iterated 20/20b/20c: south miniwall shrunk (brick slab
  foreground), cog gears normalized by max dimension (Room6 mean
  5.7 -> 22.7, giant dark disc gone), white dolls/bags/conveyor
  toned, glass coffin gold blob -> ash stone, ambient/practical lift.
  Snapshots slice_ch5_v20/ 8 rooms + contact viewed personally,
  means 22.7-29.7, black 14-24%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): rooms dark
  vs Ch4, shattered floor pattern, Room3 gate orange slab, warden/
  crawler T-pose in edit captures (Walk in Play Mode), dolls small.
  No EXE built. Next: Ch5 Act2.

## Ch5 Act2 Foundry Mechanisms (2026-12-22)
- Ch5_Act2 built (Ch5Act2Builder, rooms 9-16): Slag Channel,
  Hollow Worker Rows (stealth), Counterweight Lift (valve puzzle),
  Molten Conveyor Run (chase), Recasting Gallery (stealth),
  Twin Furnace Valves (co-op + secret), Warden Bellows (valve
  puzzle), Mirror Descent. Brighter ember lighting vs Act1:
  practicals 90/42/32 (was 50/20/16), ambient 0.42/0.30/0.22,
  directional 1.35, lighter shared material tints (also lifts Act1).
- Act auditor: 8 rooms, 560m, 3 puzzles, 2 stealth, 1 chase,
  1 secret, 33.5min, Zero-Primitive PASS (ch5_act2_audit.txt).
  Cumulative Acts1-2: 16 rooms, 1120m, 6 puzzles, 4 stealth,
  2 chases, 2 secrets, 67min. Quotas pending Acts3-4 (boss Act4).
- Snapshots slice_ch5_v21/ 8 rooms + contact viewed personally,
  means 31.0-37.5 (Act1 was 22.7-29.7), black 15-25%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): Room3
  orange gate slab, shattered floor pattern, pale tombstone props,
  warden/crawler T-pose edit captures. No EXE. Next: Ch5 Act3.

## Ch5 Act3 Foundry Gauntlet (2026-12-22)
- Ch5_Act3 built (Ch5Act3Builder, rooms 17-24): Ashen Descent
  (warden far, cases to melt), Crawler Warren (3 ash crawlers
  stealth + secret), Pulley Gauntlet (caged hollow doll, valve
  puzzle), Steam Chase Deep (warden chase), Wind Up Rows Deep
  (3 wind-up patrols stealth + secret), Twin Crucible Valves
  (co-op north/south valves), Bellows Heart (warden patrol),
  Mirror Deep (silver mirror exit). Own Foundry3_* materials
  (previous acts untouched), side diorama camera + occlusion
  fade, pullback zones (entry/chase/mirror), spawn profile
  staging, checkpoints (act=3), added to build settings
  (CampaignFlow sequences Ch5_Act3).
- Act auditor: 8 rooms, 560m, 2 puzzles, 2 stealth, 1 chase,
  2 secrets, 31.0min, Zero-Primitive PASS (ch5_act3_audit.txt).
  Cumulative Acts1-3: 24 rooms, 1680m, 8 puzzles, 6 stealth,
  3 chases, 4 secrets, 98min. Quotas pending Act4 (boss 3
  phases + 1 secret + 1 puzzle; stealth/chases at max).
- Frame gate iterated 22/22b/22c personally: IND_Fence gate/cage
  orange slabs -> KK_fence_gate/KK_fence real bars, Room1 giant
  foreground coffin moved/shrunk south, pulley rig moved east
  off capture camera, practical/ambient lift. Snapshots
  slice_ch5_v22/ 8 rooms + contact viewed personally, means
  31.4-38.2, black 15.6-24.5%, white/magenta 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict):
  shattered floor pattern, pale tombstone glass cases,
  warden/crawler/doll T-pose edit captures (Walk in Play Mode),
  rooms dark vs Ch4. No EXE built. Next: Ch5 Act4 boss.

## Ch5 Act4 Furnace Warden Boss (2026-12-22)
- Ch5_Act4 built (Ch5Act4Builder, rooms 25-32): Molten Descent
  (warden far, cases to melt), Silent Rows (+secret), Last Pulley
  (the act's one puzzle), Bellows Gallery (wind-up patrols),
  Hollow Choir (recast workers), Crucible Heart, Furnace Arena
  (boss), Mirror Escape. Ember finale palette, side diorama camera
  + occlusion fade, pullback zones (entry/boss reveal/mirror),
  spawn profile staging, checkpoints (act=4), added to build
  settings (CampaignFlow sequences Ch5_Act4).
- New FurnaceWardenBoss.cs 3 phases SOUND-HUNTING: 1 Listen
  (running loud/walking faint/crouched silent, loudest child in
  hearing range flagged, head turns to noise), 2 Sound Hunt
  (lumbers to loudest moving child, silent ignored), 3 Furnace
  Lure (returns to furnace/mirror, kids escape). Boss 1.25x dark
  silhouette, furnacePoint + mirrorPoint wired.
- CHAPTER 5 AUDIT PASS (ch5_cumulative_audit.txt): 32 rooms,
  2240m rail, 9 puzzles, 6 stealth, 3 chases, boss 1 (3 phases),
  5 secrets, 123.5min, Zero-Primitive clean.
- Frame gate iterated 23/23b personally: arena furnace ember slab
  -> rust reservoir smaller; snapshots slice_ch5_v23/ 8 rooms +
  contact viewed, means 31.2-36.4, black 16-23%, white 0.
- FRAME GATE still FAIL for EXE (await Zeyad v5 verdict): shattered
  floor pattern, pale tombstone cases, warden/doll T-pose edit
  captures (Walk/Idle in Play Mode), rooms dark vs Ch4. Boss
  phases code-verified, not Play Mode recorded. No EXE built.
  Next: Ch6 Mirror Lighthouse Act1.
