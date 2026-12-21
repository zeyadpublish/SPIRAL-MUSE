# Reference study — Zeyad's YouTube link (2026-12-21)
Video: Little Nightmares 3 full gameplay walkthrough, MKIceAndFire, 4:40:17. Sampled ~20 points across full runtime. Take FEEL/grammar, never copy assets, layouts, characters, story.

## Grammar to apply to SPIRAL
- Diorama camera: side-on 3/4, slow follow, extreme wides (kids <5% frame), foreground blur/occlusion, depth runs toward/away, close two-shots only for story beats. Camera never player-controlled.
- Scale identity: tiny kids, oversized furniture/world; distinct silhouettes readable at small size.
- Movement: weighty, slightly clumsy child scamper; whole-body climbing; dangling legs seated; partners separated by a few body-lengths.
- Co-op: asymmetric tools (bow/wrench), lever-while-partner-elsewhere, boost/climb assist, split paths rejoining, separation/reunion pacing, quiet shared rides. Environmental puzzles only.
- Enemies: no combat; hide/freeze/sneak/flee; threat = scale + foreground blur + stillness.
- Stealth: darkness + furniture cover; light pools = readability of safe/unsafe.
- Lighting: one dominant hue per area, fog everywhere, single practical lights, vignette, desaturated world vs character accents.
- UI: none except minimal contextual hand prompt.
- Audio: near-silence, ambience, child vocal calls, sparse music.
- Story: wordless environmental; quiet companionship beats; intimate ending two-shot.

## SPIRAL story (original)
Two miniature children wake inside a drowned oversized world built around one endless spiral. Each chapter is a place that remembers a fear: necropolis of watching statues, candy factory that feeds on children, floating carnival, institute that erases names, foundry of hollows, mirror lighthouse where the chaser wears their faces. Spiral Statues = truth fragments: the world is a loop built to keep them small and afraid; way out is down the spiral, together — neither can finish alone mechanically or narratively. Ending: escape by refusing to leave each other, breaking the loop.

## CANON STORY (Zeyad, 2026-12-21) — supersedes draft above
Mira (Archer) and Ren (Tinkerer), same flooded street. Ren disappeared first; Mira follows his small chalk handprints, finds him alive inside the Spiral — a chain of places that keep lost children busy until they forget their names. They never speak; story told through movement together: holding hands in quiet rooms, boosting, leaving small signs. Mirrors carry them between places. Between chapters they wake in Ren's old bedroom; his drawings change, slowly showing what the Spiral does to taken children.
1 Sunken Necropolis: giant doll walks drowned tombs, shuts children in glass cases like exhibits.
2 Candy Factory: many-armed overseer sorts children by how useful their hands are.
3 Floating Carnevale: ringmaster + dummy perform; audience is children who can no longer leave their seats.
4 Abandoned Institute: elongated hypnotist studies children who still remember home, smooths memory away.
5 Foundry of Hollows: furnace warden melts glass cases, recasts children as hollow workers.
6 Mirror Lighthouse: light that calls children into the Spiral, kept by the Reflected Shadow.
Ending: shadow offers Ren his name back if Mira stays as next keeper. She refuses. Together they break the mirror casting the shadow; light goes dark; cased/seated children wake. Ren remembers his name, not the street. Post-credits: spiral drawing gone from bedroom wall; two chalk handprints remain on the sill, one each.
Design implications: chalk handprints = guidance/collectible language; hand-holding in quiet rooms; bedroom hub between chapters with changing drawings; glass cases/seats = recurring motifs; name-forgetting theme in Institute/finale.

## Deep study pass 2 (67 samples, Ch1 every ~55s)
- PUSH: large pushables (chest/spool) NO handle — flat palms on panel/rim, lean-in, braced leg, head down, slow grind fraction of walk speed, partner free. Pushable = mobile cover.
- PULL: handled (hatch ring, drawer handle, plank end, rope loop) — lean back, brace, body weight; ONLY backward locomotion is pulling while facing object.
- Prompt: tiny white hand icon on approach only, vanishes when grabbed; no HUD otherwise.
- Static scenery shares silhouettes (handled suitcase static, handle-less chest moves); placement teaches movability. Most props do NOT move.
- LOCOMOTION: always face movement; no backward walk/strafe in 67 samples; smooth small-radius turns; depth plane movement; posture scales with speed; slope lean; balance arms on narrow footing.
- WALLS: soft slide/channel, no bump recoil; furniture channels; crouch gaps/under-object stealth; cover = collision/occlusion.
- GRAB: two-handed body-weight levers, cranks, low door handles; carrying occupies hands/posture; hand-holding NOT observed (ours is original addition, keep).

## Full-review pass 3 (2026-12-22) — patterns, grammar only
Source: full 4:40:17 walkthrough sampled every ~12s (~1,400 frames, 88 contact
sheets) + earlier notes. Take FEEL/grammar only — never copy characters,
layouts, rooms, bosses, names, or story beats. SPIRAL stays original (canon
above). Correction to pass 2: hand-holding IS observed in the full review;
it is also Zeyad canon, keep as core verb.

### Co-op body grammar
- HAND-HOLDING SYNC: holding hands = shared speed/phase, run in sync, one
  child leads, other matches; release is a deliberate beat (separation =
  danger, rejoin = relief). Quiet rooms: hand-hold is the story, no UI.
- FOLLOWER CROUCH COPY: AI/second child copies leader posture (crouch,
  tiptoe, freeze) with a short delay — stealth reads as one organism.
  SPIRAL: CompanionAI already crouch-copies; verify delay + freeze copy.
- WEIGHT PUZZLES: combined body weight is a tool — both hang/stand to lower,
  seesaw/catapult, paired pry, paired push of oversized objects (feet slip,
  lean-in), crank-while-partner-rides, boost + pull-up. One child alone =
  visibly insufficient; the second body is the missing mass.
- Tools stay asymmetric and physical (shoot target / crank / glide / light);
  every tool verb changes the room, never damages an enemy.

### Camera grammar
- PULLBACK = SCALE: camera eases far back for entry wides, resident reveals,
  chases; kids shrink to <5% frame against oversized architecture. Closer
  only in cramped rooms / story two-shots. Pullback is punctuation.
- Fixed 2.5D side 3/4 tracking, never player-controlled; chase shake is
  small; foreground occlusion/blur layers depth; gameplay plane stays
  readable mid-depth, dressing in front/behind it.
- Transitions: fade to black, liquid-mirror portals, vehicle/ride bridges,
  title beat between chapters. SPIRAL: short mirror walk (Zeyad) + fade.

### Chapter grammar
- One chapter = one themed place: own palette (one dominant hue), own prop
  family, own giant resident, own light logic. Palette/prop/resident change
  together at the mirror — never reskin the same room.
- Resident = search/patrol/react (sound + light), not combat: hide, freeze,
  sneak, flee; spotlight/eye-beam = threat you read on the floor.
- Environmental storytelling only: drawings, cases/seats, hanging props,
  damage; no dialogue, near-zero UI (rare tiny prompt).

## Applied to vertical-slice iteration (camera + gameplay placement)
Camera (SplineDioramaCamera, slice base 5.7m / min 4.7 / max 7.6, FOV 40):
- NEW CameraPullbackZone (invisible trigger): eases +extraDistance over
  ~1.6s while midpoint inside; overlaps take max. Placement: Opening
  monster-burst + prison wake (+3), Ch1 Room1 entry wide (+2.5), Room6
  doll first-reveal (+4), mirror threshold (+2). Normal puzzles: no zone.
- Never top-down: keep offset ratio (0, 0.34, -1); interior clamp scales
  height with depth. If a frame reads top-down, pullback/placement is wrong,
  not the angle. Kids readable at base distance; <5% only in pullback.
- Foreground layer (blurred silhouettes, fence/bars/frames) in front of
  gameplay plane; resident + architecture behind; practical light pools
  mark safe/unsafe floor. No empty flat ground in frame: foreground +
  midground props + background wall every shot (frame gate).
Gameplay placement (Opening + Ch1 Act1 slice):
- Hand-hold sync in quiet beats (prison wake, Room1 entry, pre-mirror);
  break hands at first threat. Follower crouch/freeze copy in doll stealth.
- Weight beat early: paired push/pry or both-stand lowering before any solo
  tool puzzle, teaching "second body = mass" in Room 2-3.
- Resident reveal staged: sound/light first, pullback, resident crosses
  background plane, kids foreground cover; patrol = sound/light search.
- Chapter identity lock for slice: necropolis palette (bone/ash/teal +
  warm practicals), prop family (glass cases, coffins, statues, candles),
  resident = giant doll. No carnival colors / generic boxes in Ch1.
- Mirror transition: short walk, silver fade, palette/prop/resident swap
  on arrival; autosave on every progress (already implemented).
- Pullback vs interior clamp: enclosed-room depth clamp can cancel pullback;
  reveal rooms must raise interiorMaxAbsZ (or stage reveal at doorway/wide
  end of room) or the zone does nothing. Verify in frame gate, not by code.
