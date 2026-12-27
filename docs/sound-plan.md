# Sound plan

What Mythril should sound like, which files that takes and how they are made. The rules for the files themselves are in [art-credits.md](art-credits.md).

**Status:** Ten effects and the player for music are built. The music waits for the owner to choose a direction from the samples. Nothing here has been approved yet.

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
| 4 | Bells (and light percussion in the 16-bit direction) |
| 5 | Horn |

- **Each kind of region has two versions,** before and after a note is recovered. Forest wakes with Root, Mine with Stone, Water with Tide, Plains with Storm and Library with Heart.
- **The silent north has almost no music,** and gets its first melody back when the miners are sung home.

## Two directions

| | A: Sixteen-bit | B: Chamber |
|---|---|---|
| Sound | Calculated tones with a short echo, like a 16-bit console | Recorded harp, flute, clarinet, strings, horn and bells in a hall |
| Pace | 76 beats a minute on the map, with steady light percussion | 66 beats a minute, no percussion |
| Size of the map track | 1.2 MB | 1.6 MB, or 1.4 MB at the bit rate of A |
| Made by | Our script alone | Our script, playing single recorded notes from VSCO 2 Community Edition |
| Licence | Our own work | Our own composition. The recordings are CC0 1.0, so they may ship. Their makers ask for credit: Versilian Studios and Ivy Audio |

**Recommendation: A.** It matches the pixel art, has no outside source and makes smaller files.

Music from an AI model isn't planned. ACE-Step 1.5 states an MIT licence for its weights, but it can't be relied on to keep one theme across all tracks or to add single parts in time with the others. MusicGen may not ship.

## Music

All tracks loop, except the ending.

| Track | Where it plays | Length | Versions | Act |
|---|---|---|---|---|
| World | The map | 1:41 | 6 | 1 |
| Forest | Greenwood Forest, Sacred Grove | 1:18 | 2 | 1 |
| Plains | Village, Sun-drenched Plains, Stormspire | 1:20 | 2 | 1 |
| Mine | Forgotten Mines, Crystal Peaks, Old Foundry | 1:20 | 2 | 1 |
| Library | Ancient Library, Ancient Ruins, Mythril Sanctum | 1:20 | 2 | 1 |
| Water | Tidal Caverns, Hidden Oasis, Drowned Belfry | 1:20 | 2 | 1 |
| Boss | The scene of a boss fight while it is being fought | 1:10 | 1 | 2 |
| Silence | Void Rift, Quiet Fields | 1:20 | 2 | 3 |
| Far Shore | The Far Shore | 1:20 | 1 | 3 |
| The First Song | The ending, once, then back to the map | 1:00 | 1 | 3 |

Lengths follow direction A, and only World and Forest exist. The game already picks a track by region. Boss, Silence, Far Shore and the ending need a small addition: a track chosen by place or by running quest.

## Effects

| Effect | When | Length | State |
|---|---|---|---|
| Axe, strike, gather | A tool or hand arrives | 0.2 to 0.4 s | Built. New versions with three takes each are among the samples |
| Pickaxe, defeat, complete, unlock, craft, equip, tap | As today | 0.1 to 1.2 s | Built, kept |
| Boss begins | A boss fight starts | 1.2 s | Missing |
| Boss falls | A boss is defeated, instead of `defeat` | 1.5 s | Missing |
| Party gathers | The last hero joins a party quest that was waiting | 0.6 s | Missing |
| Story card | A story line appears, very soft | 0.4 s | Missing |
| Act opens, act closes | The still picture of an act | 2 s each | Missing |
| Note recovered | A Listen quest ends. One file for each note, so that each is heard at its own pitch | 2.5 s, five files | Missing |
| Surge ready | A surge quest is full again. At most once a minute | 0.5 s | Missing |
| Research done | An ability is learnt. Uses `craft` or `unlock` today | 0.5 s | Missing |
| Not possible | The player tries something that can't be done | 0.15 s | Missing |
| Stack full | A spell reaches its limit. Once, then not again until there is room | 0.3 s | Missing |
| Ambience | Leaves, wind, dripping, waves, embers, or a low hum, for each kind of region and the silent north | 20 s loops, six files | Missing |

All of these are calculated by script. Ambience plays only inside a place, under the effects volume, and very quietly.

## Rules against tiring

- Music stays off until the player turns it on.
- Loops last at least 75 seconds, have a calm part, and never get suddenly loud.
- What repeats all day is the quietest. Work sounds have three takes, played in turn, and get softer the longer they go on.
- Automatic repeats of a quest make no new sounds beyond today's.
- Nothing plays while the tab is hidden, as today.

## Files and sizes

- **Music and ambience: MP3.** Every current browser plays it, on iPhones too. Ogg Vorbis needs iOS 18.4.
- **Effects: WAV,** because they are short and must start at once.
- An MP3 has silence at both ends, so each track carries 0.2 seconds of its own loop before and after. The player loops between two points inside the file.
- Each file is loaded only when it is first needed. A player with music off downloads no music.

| Budget | Limit |
|---|---|
| One music track | 1.3 MB. Direction B needs 1.6 MB |
| All effects | 700 KB. The test allows 300 KB today, and 288 KB are used |
| All ambience | 1.2 MB |
| All music on the server | 22 MB in 21 files |
| Music for one player's first hour | About 6 MB, only with music on |

Only one track is kept in memory, because a minute of music takes 20 MB there.

## Order of work

1. The owner listens to the samples and chooses a direction.
2. Loop points, versions by notes recovered, World and the five regions, and the new work sounds.
3. Act 2: boss music, and the effects for bosses, parties, notes, stories and surges.
4. Ambience.
5. Act 3: Silence, Far Shore and the ending.

Every step is measured for loudness, clipping and clean loops, and tested in the browser. Only a person can say whether it sounds good.
