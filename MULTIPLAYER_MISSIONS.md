# Multiplayer mission assignment (Zeyad)

Automatic: **host = most missions = Ren (Tinkerer)**, **guest = Mira (Archer)**.

| Chapter | Mira bow missions | Ren wrench missions | Shared |
|---|---:|---:|---:|
| 1 | 1 | 2 | 7 |
| 2 | 2 | 5 | 2 |
| 3 | 2 | 3 | 0 |

Audit method: Puzzle_* markers in built scenes classified bow/rope/hanging=Mira, valve/fuse/winch/lever=Ren, cart/boost/counterweight/zipline=shared.

Guest (Mira) fewer but very good different missions, guaranteed per chapter design: bow rope cuts (Ch1-3), hanging dummy/puppet rope shots, zipline/umbrella descents, flashlight vs weevil swarms, spotlight/crowd stealth, mirror-shard quiet crawl, boost ledges, secret chalk-handprint routes. Future chapters quota: Mira >=2 signature bow/stealth missions per chapter, Ren >=3 wrench missions, shared >=3; never guest-idle while host solves.

Reconnect: host save owns progress; guest rejoins as Mira at saved checkpoint/scene (CampaignFlow + autosave every progress).
