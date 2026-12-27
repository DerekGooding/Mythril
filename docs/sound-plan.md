# Sound plan

What Mythril should sound like, which files that takes and how they are made. The rules for the files themselves are in [art-credits.md](art-credits.md).

**Status:** Approved by the owner on 2026-12-27. The tracks of the map and all five kinds of region, the versions by notes recovered, all effects, the ambience and the boss music are built. The Far Shore and the ending are left, and come with Act 3.

## The idea

The story is about five notes that come back to a silent world: Root, Stone, Tide, Storm and Heart. In the music they are D, F#, A, B and a high D. Today's effects use the same five notes.

- **One theme.** Its first bars walk up the five notes. Every track is a version of it.
- **The map gains a part with each note.** Notes can be recovered in any order, so the number counts, not which one.

| Notes recovered | Part added on the map |
|---|---|
| 0 | Harp, soft chords and a few distant bells |
| 1 | Bass |
| 2 | The melody, on a flute |
| 3 | A high second voice on strings |
| 4 | Bells and light percussion |
| 5 | Horn |

- **Each kind of region has two versions,** before and after a note is recovered. Forest wakes with Root, Mine with Stone, Water with Tide, Plains with Storm and Library with Heart.
- **The silent north has almost no music,** and gets its first melody back when the miners are sung home.

## Style

Sixteen-bit: calculated tones with a short echo, like a 16-bit console. The owner chose it on 2026-12-27 over a version with recorded instruments.

Everything is made by the scripts in `tools/sound`, so all of it is our own work. AI models aren't used, because they can't be relied on to keep one theme across all tracks or to add single parts in time with the others.

## Music

All tracks loop, except the ending.

| Track | Where it plays | Length | Versions | Act |
|---|---|---|---|---|
| World | The map | 1:41 | 6 | 1 |
| Forest | Greenwood Forest, Sacred Grove | 1:18 | 2 | 1 |
| Plains | Village, Sun-drenched Plains, Stormspire | 1:20 | 2 | 1 |
| Mine | Forgotten Mines, Crystal Peaks, Old Foundry | 1:20 | 2 | 1 |
| Library | Ancient Library, Ancient Ruins, Mythril Sanctum | 1:22 | 2 | 1 |
| Water | Tidal Caverns, Hidden Oasis, Drowned Belfry | 1:21 | 2 | 1 |
| Boss | The scene of a boss fight while it is being fought | 1:23 | 1 | 2 |
| Silence | Void Rift, Quiet Fields | 1:23 | 2 | 3 |
| Far Shore | The Far Shore | 1:20 | 1 | 3 |
| The First Song | The ending, once, then back to the map | 1:00 | 1 | 3 |

All but Far Shore and the ending are built. A region without a track of its own keeps that of the map, and `places` in the sound manifest gives single locations a track that differs from their region.

## Effects

| Effect | When | Length | State |
|---|---|---|---|
| Axe, strike, gather | A tool or hand arrives | 0.2 to 0.4 s | Built, with three takes each |
| Pickaxe, defeat, complete, unlock, craft, equip, tap | As today | 0.1 to 1.2 s | Built, kept |
| Boss begins | A boss fight starts | 1.4 s | Built |
| Victory | A boss fight is won, three seconds after the boss falls with `defeat` | 1.9 s | Built |
| Party | A hero is there for a party quest and waits for the others. The last one starts the fight, which has its own sound | 0.6 s | Built |
| Story card | A story line appears, very soft | 0.4 s | Built |
| Act opens, act closes | The story card of an act | 2.6 s each | Built |
| Note recovered | A Listen quest ends. One file for each note, so that each is heard at its own pitch | 2.8 s, five files | Built |
| Ready | A surge quest is full again, at most once a minute, or a pinned goal has all it needs | 0.5 s | Built |
| Research done | An ability is learnt | 0.7 s | Built |
| Not possible | The player tries something that can't be done, or a hero has to stop | 0.2 s | Built |
| Stack full | Magic is lost because there is no room for it. At most once a minute for each spell | 0.3 s | Built |
| Ambience | Leaves, wind, dripping, waves, embers, or a low hum, for each kind of region and the silent north | 24 s loops, six files | Built |

All of these are calculated by script. Ambience plays only inside a place and under the effects volume. For five seconds it is a little quieter than the quietest effect, so that the player notices it. Then it sinks to half of that, well below the music.

## Rules against tiring

- Music stays off until the player turns it on.
- Loops last at least 75 seconds, have a calm part, and never get suddenly loud.
- What repeats all day is the quietest. Work sounds have three takes, played in turn, and get softer the longer they go on.
- When several things happen at once, only the rarest is heard. `GameSound` lists them in that order.
- Automatic repeats of a quest make no new sounds beyond today's.
- Nothing plays while the tab is hidden, as today.

## Files and sizes

- **Music and ambience: MP3.** Every current browser plays it, on iPhones too. Ogg Vorbis needs iOS 18.4.
- **Effects: WAV,** because they are short and must start at once. The longer ones, which may start a moment later, are MP3 to save room.
- An MP3 has silence at both ends, so each track carries 0.2 seconds of its own loop before and after. The player loops between two points inside the file.
- Each file is loaded only when it is first needed. A player with music off downloads no music.

| Budget | Limit |
|---|---|
| One music track | 1.3 MB |
| All effects | 700 KB |
| All ambience | 1.2 MB |
| All music on the server | 22 MB in 21 files |
| Music for one player's first hour | About 6 MB, only with music on |

Only one track is kept in memory, because a minute of music takes 20 MB there.

## Order of work

1. Done: the owner chose a direction.
2. Done: loop points, versions by notes recovered, World, Forest and the new work sounds.
3. Done: the other four regions.
4. Done: boss music, and the effects for bosses, parties, notes, stories and surges.
5. Done: ambience, and the music of the Void Rift.
6. Act 3: Silence in the Quiet Fields, Far Shore and the ending.

Every step is measured for loudness, clipping and clean loops, and tested in the browser. Only a person can say whether it sounds good.
