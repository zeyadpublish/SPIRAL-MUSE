# SPIRAL (working title) — Game Design Doc

Original 3D co-op atmospheric horror puzzle-platformer, inspired by the genre
conventions of miniature-protagonist diorama horror (oversized world, silent
storytelling, asymmetric co-op tools). All characters, environments, bosses,
and assets are original creations or properly licensed third-party assets —
no assets, names, or level layouts copied from any existing game.

Engine: Unity 6 LTS, URP. Development on Muse's VM (Ubuntu 24.04, ~8 GB RAM,
no GPU, Xvfb software rendering) via Blender MCP + Unity MCP, with Sketchfab
assets supplied by Sebastian per the human-in-the-loop manifest workflow.

## MANDATORY: 100% Sketchfab-only policy (zero exceptions, updated 2026-12-20)
- EVERYTHING visual and animated comes from FREE, DOWNLOADABLE Sketchfab models:
  maps/environments/modular architecture, both protagonists, every boss/enemy
  (prioritize Rigged + Animated), every animation clip (locomotion, crouch,
  jump, climb, push/pull, carry, bow, wrench, glide, patrol/chase/attack/death),
  and every tool/prop (bow, wrench, umbrella, flashlight, lantern, mirror,
  crate, cart, lever, valve, gear, cage, furniture, bottle, rope, collectible).
- ZERO PRIMITIVES & ZERO SCRATCH MODELING: no Unity cube/plane/capsule graybox
  levels, no meshes modeled from scratch in Blender, no hand-keyframed or
  procedural-bobbing animation. Invisible colliders/trigger volumes are allowed
  ONLY as invisible physics wrappers around real Sketchfab meshes.
- Blender MCP role: import Sebastian's downloaded .glb/.fbx from Assets_Raw/,
  split/kitbash map pieces to spline paths, retarget downloaded animation clips
  onto character/boss rigs, standardize scale (children ~0.75 m, world/bosses
  4x-8x), optimize polycounts/textures, viewport-screenshot verify, export FBX
  (embedded textures + clips) into Assets/Models/.
- Human-in-the-loop: never invent URLs or assume files exist. Present a
  Sketchfab Asset Download Manifest (see SKETCHFAB_MANIFEST.md), then STOP AND
  WAIT for Sebastian to confirm downloads are saved in Assets_Raw/.
- PlaytimeAuditor includes a Zero-Primitive Check: FAIL if any visible gameplay
  MeshRenderer uses a Unity default Cube/Sphere/Capsule/Cylinder/Plane mesh
  instead of an imported Sketchfab FBX.

## Core pillars
- 2.5D/3D diorama side-scrolling camera on spline rails; X/Z navigation, Y verticality.
- Two miniature child protagonists (~0.75 m) in a world scaled 4x–8x.
- 2-player online co-op (Netcode for GameObjects + Relay/Lobby) and solo mode
  with an AI companion (follow, boost, switches, signature tool on callout).
- Asymmetric tools: Archer (bow — ropes, distant switches, pests, stun) and
  Tinkerer (wrench — cracked walls/padlocks, valves/gears, finish stunned foes).
- Shared: flashlight, umbrella glider, callout/whistle, co-op boost, ledge
  grab/climb, crouch-stealth, hiding spots, throwables for sound distraction.
- Weighted physics: inertia, push/pull speed curves, two-player heavy objects,
  rope/chain hinges, noise-emitting debris, ragdoll deaths, fast checkpoints.
- Atmosphere: volumetric fog, light shafts, dust, DOF, giant silhouettes,
  spatial audio cues, no HUD clutter.

## Campaign structure (6 chapters, 80–95 min each, 8h+ total)
Each chapter: 4 additive sub-scenes (Act1 Arrival, Act2 Mechanisms,
Act3 Gauntlet, Act4 BossAndMirror), 32+ unique rooms/zones, 1,600–2,000 m
camera-rail pathing, 8–10 multi-step co-op puzzles, 5–6 stealth arenas,
2–3 chases, 1 three-phase boss, 5 secrets. Enforced by PlaytimeAuditor.

1. Ch1 The Sunken Necropolis — ruins/viaducts; boost, bow/wrench, umbrella,
   sound stealth, counterweight ziplines; giant beetles; stone-gaze doll boss.
2. Ch2 The Candy Factory — assembly lines, furnace shafts, dark cellars;
   flashlight vs swarms, fuse routing, conveyors, weighted carts; weevils,
   workers; multi-armed overseer boss.
3. Ch3 The Floating Carnevale — airship fairground; crowd stealth, spotlights,
   winch traps, mirror-shard floors; living puppets; ringmaster + dummy boss.
4. Ch4 The Abandoned Institute — asylum, hydrotherapy, mirror corridors;
   darkness stealth, mirror light puzzles, split-path switches; blind nurses;
   elongated hypnotist boss.
5. Ch5 (Spiral) The Foundry of Hollows — smelting pits, cages, gears;
   pulley counterweights, steam valves, gear platforming, sound baiting;
   ash crawlers, wind-up dolls; sound-hunting furnace warden boss.
6. Ch6 (Spiral) The Mirror Lighthouse — fused fractured rooms, dark/light
   mirror shifting, all-tools gauntlets; reflected shadow final boss;
   true ending + secret epilogue via Spiral Statues.

## Architecture
- Additive scene streaming manager + trigger volumes; occlusion culling.
- Player controller: CharacterController-based, weighted accel/decel curves,
  push/pull state, ledge detection, crouch, throw aim; networked via
  NetworkBehaviour with owner authority + server validation for puzzles.
- AI companion: state machine (Follow, Wait, Boost, OperateSwitch, UseTool,
  Hide, Revive/Respawn) on NavMesh + spline-rail awareness.
- Camera: Cinemachine spline dolly, lookahead, boss framing volumes, shake.
- Puzzles: CoopPuzzleController base (multi-step, both-tool requirements);
  StealthArenaZone, ChaseSequenceController, BossPhaseController (3 phases),
  SecretCollectible — all registered for PlaytimeAuditor.
- Checkpoint/save: per-player respawn points, chapter/secret persistence.
- Audio: FMOD-style mixer groups via Unity Audio (music/SFX/ambience),
  noise propagation system for stealth/boss hearing.

## Required Unity packages (Phase 0/1)
- Universal Render Pipeline (URP) + Shader Graph
- Input System, Cinemachine, Splines, AI Navigation, Animation Rigging, Timeline
- Netcode for GameObjects, Unity Transport
- Unity Services: Authentication, Lobby, Relay (needs Unity Services project)
- Test Framework (no ProBuilder/graybox — Sketchfab-only policy)

## Asset workflow (Sketchfab human-in-the-loop)
Manifest per Act (SKETCHFAB_MANIFEST.md) -> Sebastian downloads to Assets_Raw/ChapterX/ -> Blender MCP
cleanup (scale, pivots, decimation, textures, rig/animate) -> FBX export to
Assets/Models/ChapterX/ -> Unity MCP prefab/scene assembly -> PlaytimeAuditor
+ screenshot + Play Mode check -> approval before next Act.
Licenses: CC0/CC-BY only, attribution recorded in CREDITS.md (to create).

## Known constraints
- VM has no GPU: URP volumetric effects and Play Mode renders run on software
  rendering (slow, low resolution). Final visual/perf validation needs a
  GPU machine build test.
- Online co-op Relay/Lobby requires a Unity Services project linked to
  Sebastian's Unity account.
- 192 rooms / 8 hours is a multi-month production scope; milestone gates
  (1 Act = 8 rooms) keep quality and quotas enforceable.

> Policy amendment 2026-12-20 (Sebastian): Mixamo is also allowed for animations (free). Models remain Sketchfab-only. Mixamo downloads need an Adobe account sign-in.

## Canon story (Zeyad, 2026-12-21)
Mira (Archer) & Ren (Tinkerer). Full text in REFERENCE_STUDY.md. Chalk handprints guidance, hand-holding quiet rooms, mirrors as chapter transport, Ren's bedroom hub with changing drawings, glass-case/seat motifs, name-forgetting theme, ending: Mira refuses keeper bargain, mirror broken, light dark, children wake, Ren remembers name not street, two chalk handprints post-credits.

## Opening cutscene (Zeyad 2026-12-21)
Children playing in a park by slides/swings beside a huge forest surrounded by a giant wide fence. Through an opening in the fence a monster bursts out, grabs Mira by the legs, drags her and runs. Ren sees it, shocked, runs after her. The monster looks at him, grabs him too by the face, takes both and runs toward the Spiral region. This is a short story cutscene at game start, not gameplay; then gameplay begins. Children wake imprisoned inside a prison with many levels; story begins there.

## Missing model rule (Zeyad 2026-12-21)
If a needed 3D model (not maps) is not found free on Sketchfab/itch.io/Mixamo, Muse gives Zeyad a Gemini/Nano Banana prompt for a clean model reference photo (front/side/back, neutral pose, plain background), Zeyad generates photo and makes the model himself. Do not substitute boxy placeholders.

## Campaign flow (Zeyad 2026-12-21)
No chapter chooser; chapters not selectable. Singleplayer/New Game -> choose Mira or Ren (other AI companion) -> opening cutscene -> Chapter 1 instantly. Act/chapter-end mirror instantly to next act/chapter. Every chapter long, different story continuing canon. Checkpoints autosave scene/character/progress; Continue/reconnect resumes same checkpoint.
