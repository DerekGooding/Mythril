# Story and late-game content

The plan for Phase 5: the world story in three acts, and the content that takes the game from about 3.5 hours to 7. Rules it follows are in [design-decisions.md](design-decisions.md) and [progression-design.md](progression-design.md).

**In short:** 48 new one-time quests, 8 new repeatable hunts and gathering jobs, 4 surge quests, 5 new places, 14 new abilities, 6 new spells and 8 new monsters. There are no new cadences. A prototype with these numbers took 7 hours in the simulator, with 10-second pauses. The built game takes 6.6.

## Questions for the owner

The owner approved all five recommendations on 2026-12-27.

| # | Question | Recommendation |
|---|---|---|
| 1 | Is this the story you want? The Great Forge was put out on purpose, because every spark in it was taken from the Void. The Sovereign wants them back, and the ending gives them back. | Yes. It explains the wardens, the rift and the empty ruins that are already in the game |
| 2 | What are the three heroes called? "Protagonist", "Wifu" and "Himbo" clash with this story's tone. | Let players name them, starting from neutral names such as Ash, Rowan and Wren. They stay blank slates |
| 3 | Five new places and eight new animated monsters is a lot of art. Keep them all? | Yes, one act at a time. If it has to shrink, cut the Page Moths and Storm Kites first |
| 4 | Should the big fights need all three heroes at once ("party quests"), and should surge quests with limited charges come in too? Both are on the roadmap. | Yes to both. Party quests come with Act 2, and surge quests with each act |
| 5 | Heavy Training and Ascetic Meditation promise "permanent growth" but give nothing. Should they? | No permanent stats. Let them give a stack of spells, and reword them |

## The world

Mythril is metal that can hold a note. Long ago the **Founders** built the Great Forge, and its five notes kept the world in tune: root, stone, tide, storm and heart. People learned to work to that music. Those ways of working are the **cadences**.

Then the Forge went out. Without its notes the world began to fray. Forests went grey, beasts turned wild, and in the far north a **silence** started to spread.

The truth comes out slowly. The Founders put the Forge out themselves. Every mythril spark had been pulled out of the Void, and the Void had noticed. They locked the five notes behind five **wardens**, drowned the bells, tore the page out of the book, and left.

The **Void Sovereign** isn't evil. It is the shape of everything that was taken.

The heroes are three people from the village and nothing more. The story never says what they think or feel, and nobody on screen gives them a past.

### How the story is told

- **When a quest finishes**, one or two sentences appear and are kept in a journal. Nothing interrupts play, and every line can be skipped.
- **Each act** opens and closes with one still picture and up to four short lines.
- **The world shows it.** Colour returns to a place's scene when its last story quest is done.

This needs a `story` text on quests in the content file, and a journal panel.

## Act 1: The quiet forge (minutes 0 to 154)

Built on 2026-12-27, except the return of colour. Four numbers differ from the first plan. Recruit's Refine Scrap and Student's Refine Mixology cost more, because at the planned prices they delayed the first 35 minutes by several minutes. Two quests give more, because their rewards were below the target for their stage. Gather Archive Fragments waits for Act 2, where its fragments are used.

The miners are missing, the forest is sick, and an old book teaches the first cadences. The Treant attacks anyone near the grove, but the murals show it was put there to guard something. The act ends when the party relights the small forge in the ruins. Its light can be seen from everywhere, including from the other side.

**Opening lines:** *"Long ago, the Great Forge kept the world in tune. Then it went out. The forests turned grey, and in the far north a silence began to spread. The village miners went down for one last shift, and have not come back. This morning, something under the village hummed."*

**Closing lines:** *"The forge is lit. In the mountains, a door opens. Far to the north, something turns to look."*

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Map the Whispering Paths | Greenwood Forest | 4 min | **Speed 20** | – | 1,500 Gold, 20 Mana Leaf | Gather Moonberries | Surge: Moon Harvest |
| Burn Back the Blight | Sacred Grove | 5 min | **Magic 25** | 30 Fire I | 90 Herb | Gather Moonberries | Hunt Thornlings |
| The Miners' Last Shift | Forgotten Mines | 5 min | **Strength 25** | – | 2,000 Gold, 20 Iron Ore | Mine Iron Ore | Surge: Slime Outbreak; later the Foundry Gates |
| Read the Cracked Murals | Ancient Ruins | 5 min | **Magic 30** | – | 2,500 Gold | Finding the Hearth | Needed for the Founders' Oath |
| Listen to the Root | Sacred Grove | 6 min | **Magic 35** | – | 1 Root Note, 20 Ancient Bark, 20 Mana Leaf | Defeat Treant Guardian | Root Note |
| Dig Out the Caravan | Sun-drenched Plains | 7 min | **Strength 45** | – | 15 Leather, 3,000 Gold | Hunt Sand-Sharks | Surge: Sandstorm Salvage |
| Follow the Dry Riverbed | Sun-drenched Plains | 7 min | **Speed 45** | – | 20 Blue Coral, 3,000 Gold | Locate the Hidden Oasis | Chart the Drowned Stair |
| Chart the Drowned Stair | Tidal Caverns | 8 min | **Magic 50** | – | 80 Blue Coral, 4,000 Gold, 8 Oasis Scale | Deep Sea Scavenge, Follow the Dry Riverbed | The way to the Drowned Belfry |
| Restore the Reading Room | Ancient Library | 6 min | **Magic 40** | 40 Log, 3,000 Gold | 40 Lost Parchment | Study Ancient Texts | Archive Fragments; hints for the five hidden cadences |

## Act 2: Four notes (minutes 154 to 260)

The forge has woken the Founders' machines. The party reopens the Foundry, raises a line of conduits to the summit, and pulls bells out of the sea. In the library they learn that the Forge was put out on purpose, but not why. Three more wardens fall and each leaves a note. With root, stone, tide and storm in the door, the Mythril Construct wakes. Behind it, the rift is already open.

Built on 2026-12-27. The tables show the game as it is. It differs from the first plan in these points:

- **Both wardens take 12 minutes, not 14,** and need a third stat, one for each hero.
- **Catch the Lightning and Set the Four Notes take 8 minutes, not 10,** and use fewer conduits. Raise the Lesser Bells uses less bronze. The new abilities and Synthesis I cost about half the planned gold, and fewer feathers. At the planned prices, the last third of the act had long waits.
- **Gather Archive Fragments also waits for Rekindling the Spark,** so the library work starts with the act.
- **Ring the Evening Bell comes after Raise the Lesser Bells,** not after the first crab hunt.
- **Heavy Training now comes after Raise the Lesser Bells, and Ascetic Meditation after Catch the Lightning.** Both used to come after the Construct. They give free heroes something to do around the fights.
- **The Construct costs 60 of each spell instead of 100,** and also needs Set the Four Notes.

**Opening lines:** *"The forge has woken the Founders' machines. The strange wall in the mine is warm to the touch. Four notes are missing from the world, and each has a warden."*

**Closing lines:** *"The wardens weren't keeping us out. They were keeping it in."*

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Open the Foundry Gates | Forgotten Mines | 8 min | **Strength 70** | 60 Iron Ore | 5,000 Gold, 20 Slag | Rekindling the Spark, The Miners' Last Shift | Old Foundry; Smelting |
| Clear the Flues | Old Foundry | 8 min | **Vitality 70** | – | 25 Slag, 5,000 Gold | Hunt Slag Hounds | Light the First Crucible |
| Light the First Crucible | Old Foundry | 9 min | **Magic 75** | 60 Fire I, 20 Slag | 20 Iron Ingot, 5,000 Gold | Clear the Flues | Repair the Ore Rail |
| Repair the Ore Rail | Old Foundry | 9 min | **Strength 80** | 20 Iron Ingot | 8 Mythril Component, 60 Crystal Shards, 10 Iron Ingot | Light the First Crucible | Raise the Conduit Line |
| Raise the Conduit Line | Crystal Peaks | 9 min | **Strength 85**, Speed 70 | 4 Conduit | 6 Conduit, 8,000 Gold | Repair the Ore Rail, High Altitude Survey | Stormspire |
| Climb the Spire | Stormspire | 8 min | **Speed 85** | – | 15 Storm Feather, 5,000 Gold | Hunt Storm Kites | Catch the Lightning |
| Catch the Lightning | Stormspire | 8 min | **Magic 90** | 60 Lightning I, 2 Conduit | 1 Mythril Spark, 10 Storm Feather, 20 Lightning II | Climb the Spire | Defeat the Storm Warden |
| Defeat the Storm Warden (boss, party) | Stormspire | 12 min | Speed 100, Magic 90, **Vitality 80** | 30 Potion | 20 Storm Feather, 10,000 Gold | Catch the Lightning | Listen to the Storm |
| Listen to the Storm | Stormspire | 7 min | **Magic 95** | – | 1 Storm Note, 60 Lightning II | Defeat the Storm Warden | Storm Note |
| Listen to the Stone | Crystal Peaks | 7 min | **Strength 90** | – | 1 Stone Note, 40 Earth II, 100 Crystal Shards | Defeat the Crystal Warden | Stone Note |
| Rebuild the Index | Ancient Library | 8 min | **Magic 80** | 40 Archive Fragment | 5 Cipher Tome, 5,000 Gold | Hunt Page Moths | The Oath; the way to the Belfry |
| Decipher the Founders' Oath | Ancient Library | 9 min | **Magic 95** | 5 Cipher Tome | 5 Cipher Tome, 8,000 Gold | Rebuild the Index, Read the Cracked Murals | Open the Locked Wing |
| Open the Locked Wing | Ancient Library | 9 min | **Vitality 80** | 5 Cipher Tome, 10 Iron Ingot | 50 Lost Parchment, 4 Cipher Tome, 1 Mythril Spark | Decipher the Founders' Oath | Set the Four Notes |
| Swim to the Belfry | Tidal Caverns | 8 min | **Vitality 85**, Speed 80 | 60 Water I | 30 Blue Coral, 12 Bell Bronze | Chart the Drowned Stair, Rebuild the Index | Drowned Belfry |
| Raise the Lesser Bells | Drowned Belfry | 9 min | **Strength 95** | 10 Bell Bronze, 2 Conduit | 8 Bell Bronze, 8,000 Gold | Hunt Bell Crabs | Defeat the Tide Warden |
| Defeat the Tide Warden (boss, party) | Drowned Belfry | 12 min | Vitality 100, Strength 90, **Speed 80** | 30 Potion | 15 Bell Bronze, 10,000 Gold | Raise the Lesser Bells | Listen to the Tide |
| Listen to the Tide | Drowned Belfry | 7 min | **Speed 95** | – | 1 Tide Note, 40 Water II | Defeat the Tide Warden | Tide Note |
| Ring the Evening Bell | Village | 7 min | **Vitality 85** | 10 Bell Bronze | 30 Potion, 10,000 Gold | Raise the Lesser Bells | Find the Lost Miners |
| Set the Four Notes | Mythril Sanctum | 8 min | **Magic 110** | 4 Conduit | 2 Mythril Spark, 10 Mythril Component, 5,000 Gold | Listen to the Root, Listen to the Storm, Listen to the Stone, Listen to the Tide, Open the Locked Wing | The Mythril Construct |

## Act 3: What was taken (minutes 260 to 394)

Past the rift, the land has lost its colour and sound. The miners are here, alive and silent. The party sings them home and holds the breach, then learns from the Fallen what the sparks really are. The four old places are woken again, and the party walks to the Far Shore to give back the first spark. The Sovereign still comes for the rest. The Aegis withstands it, and the core it leaves behind lets the Great Forge burn without taking anything.

**Ending:** *"Five notes, and then a sixth that nobody had heard before. In the village, someone starts to hum."* The game then goes on, with everything still open.

**Opening lines:** *"Past the rift, the land has lost its colour, and then its sound. The village miners came this way. Every spark that ever burned was taken from somebody."*

Built on 2026-12-27, except the return of colour. The tables show the game as it is. It differs from the first plan in these points:

- **Hold the Breach needs Strength 130 as its third stat,** and costs 10 Potions instead of 30.
- **The Void Sovereign needs Vitality 180, Magic 180 and Spirit 150,** one for each hero.
- **The Sentinel's J-Spirit also costs 5 Echo Glass,** so there is something to work toward on the Far Shore.
- **Compound Magic can be learned at the start of the act,** so the heroes keep growing through it.
- **Plant the First Colour costs Shadow II instead of Water II.** Each of the five quests that take the party's strongest spell of a stat then asks for a different stat.
- **Speak the Founders' Names comes after Walk the Far Shore,** beside Return the First Spark instead of behind it. The Aegis needs the First Spark and the Great Anvil.
- **Tune the Great Forge also needs Speak the Founders' Names.** Someone who beat the Sovereign before Act 3 existed has to play the act to reach the ending.

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Listen to the Heart | Mythril Sanctum | 7 min | **Magic 120** | – | 1 Heart Note, 60 Cure II | Defeat the Mythril Construct | Heart Note |
| Cross the Fading Line | Void Rift | 7 min | **Vitality 120** | 80 Cure I | 16 Void Shard | Breach the Rift | Quiet Fields |
| Find the Lost Miners | Quiet Fields | 7 min | **Speed 140** | – | 20 Iron Ingot, 40 Haste II | Hunt Hollows, Ring the Evening Bell | Sing Them Home |
| Sing Them Home | Quiet Fields | 8 min | **Spirit 80** | 100 Cure I, 20 Hollow Ash | 200 Moonberry, 10 Bell Bronze, 6 Mythril Component | Find the Lost Miners | The Fields can be restored |
| Plant the First Colour | Quiet Fields | 7 min | **Vitality 160** | 200 Moonberry, 60 Shadow II | 120 Mana Leaf, 5 Solar Essence | Sing Them Home | Needed to Step Through |
| Anchor the Field Bells | Quiet Fields | 8 min | **Strength 130** | 20 Bell Bronze, 6 Conduit | 10 Storm Feather, 40 Haste II | Sing Them Home | Hold the Breach |
| Relight the Beacons | Quiet Fields | 8 min | **Magic 170** | 60 Fire II | 2 Mythril Spark, 40 Hollow Ash | Sing Them Home | Hold the Breach |
| Hold the Breach (boss, party) | Void Rift | 11 min | Vitality 160, Strength 130, **Spirit 80** | 10 Potion | 20 Void Shard, 20 Shadow I | Seal Lesser Rift Nodes, Relight the Beacons, Anchor the Field Bells | Surge: Rift Anomaly; needed to Step Through |
| Trace the Stolen Sparks | Void Rift | 8 min | **Magic 175** | 2 Mythril Spark, 10 Void Shard | 7 Mythril Spark, 10 Void Essence, 40 Fire II | Harvest Void Essence, Cross the Fading Line | Bargain with the Fallen |
| Bargain with the Fallen | Void Rift | 8 min | **Spirit 120** | 8 Void Essence | 60 Shadow I | Commune with the Fallen, Trace the Stolen Sparks | The four old places can be woken |
| Rebuild the Great Anvil | Old Foundry | 9 min | **Strength 180** | 20 Mythril Component, 30 Iron Ingot | 2 Mythril Spark, 26 Magma | Step Through | Forge the Mythril Aegis |
| Wake the Root | Sacred Grove | 8 min | **Spirit 130** | 60 Cure II | 100 Ancient Bark, 10 Radiance | Bargain with the Fallen | Needed to Step Through |
| Ring the Drowned Bells | Drowned Belfry | 8 min | **Vitality 180** | 60 Water II, 30 Bell Bronze | 130 Blue Coral | Bargain with the Fallen | Needed to Step Through |
| Chain the Storm | Stormspire | 8 min | **Speed 190** | 60 Lightning II, 15 Storm Feather | 10 Storm Feather, 15 Tempest | Bargain with the Fallen | Needed to Step Through |
| Carve the Stone Road | Crystal Peaks | 8 min | **Strength 180** | 60 Earth II, 20 Iron Ingot | 100 Crystal Shards, 25 Magma | Bargain with the Fallen | Needed to Step Through |
| Step Through | Void Rift | 8 min | **Speed 200**, Spirit 130 | 60 Haste II | 20 Void Shard | Wake the Root, Ring the Drowned Bells, Chain the Storm, Carve the Stone Road, Listen to the Heart, Hold the Breach, Plant the First Colour | The Far Shore |
| Walk the Far Shore | The Far Shore | 8 min | **Spirit 160** | – | 15 Echo Glass | Hunt Echo Stags | Return the First Spark, Speak the Founders' Names |
| Return the First Spark | The Far Shore | 9 min | **Magic 180** | 8 Mythril Spark | 5 Void Essence, 20 Tempest | Walk the Far Shore | Forge the Mythril Aegis |
| Speak the Founders' Names | The Far Shore | 9 min | **Spirit 190** | 8 Cipher Tome, 15 Echo Glass | 30 Radiance | Walk the Far Shore | Forge the Mythril Aegis |
| Tune the Great Forge | Ancient Ruins | 2.5 min | **Magic 180** | 1 Sovereign Core, 1 Root Note, 1 Stone Note, 1 Tide Note, 1 Storm Note, 1 Heart Note | 1 First Song | Defeat the Void Sovereign, Speak the Founders' Names | The ending |

"Time" is how long a quest takes at the stat in bold. Stronger heroes finish sooner.

## Side places

Built on 2026-12-27 from [progression-review.md](progression-review.md), so that the heroes have work side by side. Apart from the Treant Guardian, nothing on the way to the ending needs any of it. The six quests that begin with "Tune the" cost a Tuning Fork each and give the whole party a bonus for good. The game has six forks: from Trail the Goblins North, Open the Lamp Room, Wake the Great Bellows, Master the Void, Mend the Stopped Windmills and Read the Glass Tide.

It differs from the plan in these points:

- **The Great Anvil, the Windmills and the Glass Tide open with Step Through,** so that three heroes have work in the last hour.
- **Chart the Drowned Stair needs Magic 50,** not Vitality 45 and Speed 50. Only one hero had both, and did most of Act 1's last stage alone. Channel Oasis Waters no longer needs Vitality 60 either, for the same reason.
- **The Mythril Aegis no longer waits for Speak the Founders' Names,** so both can be done side by side. Tune the Great Forge still needs the names, so nobody can end the game without them.
- **Read the Glass Tide needs Magic 180, not 200,** which would take a compound spell.
- **Trace the Stolen Sparks also gives Fire II, and Find the Lost Miners and Anchor the Field Bells give Haste II,** for the quests that come after them.

### Act 1

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Mend the Well Rope | Village | 2 min | **Strength 20** | 20 Web | 800 Gold, 10 Herb | Hunt Spiders, the first J-Str | – |
| Scatter the Goblin Camp | Greenwood Forest | 3 min | **Strength 20** | 5 Potion | 500 Gold, 3 Fire Shard | Hunt Goblins, the first J-Str | Trail the Goblins North, Return the Stolen Tools |
| Return the Stolen Tools | Village | 1 min | – | – | 5 Potion, 200 Gold | Scatter the Goblin Camp | – |
| Trail the Goblins North | Greenwood Forest | 5 min | **Speed 25** | – | 1 Tuning Fork, 2,500 Gold | Scatter the Goblin Camp | Raid the Goblin Stores, Tune the Smith's Hammer, Tune the Hunters' Horn, Tune the Mill Wheel |
| Shore Up the East Drift | Forgotten Mines | 3 min | **Strength 20** | 30 Log | 15 Iron Ore, 300 Gold | Learn about the Mines, the first J-Str | Follow the Tally Marks |
| Follow the Tally Marks | Forgotten Mines | 5 min | **Strength 30** | 10 Potion | 2,000 Gold, 10 Basic Gem | Shore Up the East Drift | Clear the Deep Nests, Open the Lamp Room |
| Open the Lamp Room | Forgotten Mines | 7 min | **Vitality 50** | 40 Iron Ore | 1 Tuning Fork, 30 Fire Shard | Follow the Tally Marks | Reopen the East Drift |
| Sort the Loose Pages | Ancient Library | 4 min | **Magic 30** | 15 Lost Parchment | 1,500 Gold, 10 Basic Gem | Archive Sifting | Read the Margin Notes |
| Read the Margin Notes | Ancient Library | 6 min | **Magic 55** | 30 Lost Parchment | 8 Fire Shard, 8 Ice Shard, 1,500 Gold | Sort the Loose Pages | – |
| Defeat Treant Guardian (party) | Sacred Grove | 9 min | Strength 40, Magic 40, **Speed 25** | 12 Potion | 30 Ancient Bark, 60 Moonberry | Gather Moonberries | Listen to the Root, Hunt Sand-Sharks, Purify the Grove, Graft the Root |
| Purify the Grove | Sacred Grove | 6 min | **Magic 50** | 40 Cure I | 120 Moonberry, 40 Ancient Bark | Defeat Treant Guardian | Tend the Grove |
| Read the Caravan's Ledger | Sun-drenched Plains | 5 min | **Magic 45** | – | 15 Leather, 2,000 Gold | Dig Out the Caravan | Walk the Ledger's Route |
| Walk the Ledger's Route | Sun-drenched Plains | 7 min | **Speed 55** | 10 Potion | 15 Leather, 8 Sun-baked Scale | Read the Caravan's Ledger | Open the Sluice Gate |
| Open the Sluice Gate (party) | Tidal Caverns | 5 min | Strength 50, Speed 50, **Vitality 45** | 10 Potion | 35 Leather, 35 Blue Coral | Walk the Ledger's Route | Net the Tide Pools |
| Wade the Shining Shallows | Hidden Oasis | 6 min | **Vitality 45** | – | 15 Luminous Algae, 8 Oasis Scale | Locate the Hidden Oasis | – |
| Tune the Smith's Hammer | Village | 2 min | – | 1 Tuning Fork, 30 Iron Ore | 25% more from mining quests, for every hero | Trail the Goblins North | – |
| Tune the Hunters' Horn | Village | 2 min | – | 1 Tuning Fork, 30 Web | Hunt quests finish 10% sooner, for every hero | Trail the Goblins North | – |
| Tune the Mill Wheel | Village | 2 min | – | 1 Tuning Fork, 40 Log | Four workshop batches in the time of three, for every hero | Trail the Goblins North | – |

### Act 2

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Reopen the East Drift | Forgotten Mines | 7 min | **Strength 90** | 10 Iron Ingot | 100 Iron Ore, 20 Slag | Open the Lamp Room, Rekindling the Spark | Mine the Deep Seam |
| Hang the Storm Lanterns | Greenwood Forest | 6 min | **Speed 85** | 10 Storm Feather, 20 Log | 160 Moonberry, 60 Mana Leaf | Climb the Spire | – |
| Graft the Root | Sacred Grove | 6 min | **Vitality 90** | 40 Water I | 60 Ancient Bark, 90 Herb | Defeat Treant Guardian, Rekindling the Spark | – |
| Wake the Great Bellows (party) | Old Foundry | 5 min | Strength 85, **Vitality 80**, Magic 80 | 20 Slag | 1 Tuning Fork, 22 Iron Ingot | Light the First Crucible | Surge: Slag Tap |
| Master the Void | Mythril Sanctum | 8 min | **Spirit 100** | – | 1 Tuning Fork, 40 Shadow I | Spirit Walk | – |
| Tune the Road Stones | Village | 2 min | – | 1 Tuning Fork, 3 Conduit, 10,000 Gold | Travel is 25% faster, for every hero | Raise the Conduit Line | – |
| Tune the Gatherers' Baskets | Village | 2 min | – | 1 Tuning Fork, 10 Storm Feather, 10,000 Gold | 25% more from gathering quests, for every hero | Climb the Spire | – |
| Tune the Scribes' Lamps | Village | 2 min | – | 1 Tuning Fork, 2 Cipher Tome, 10,000 Gold | Study quests finish 20% sooner, for every hero | Rebuild the Index | – |

### Act 3

| Quest | Place | Time | Stats | Costs | Gives | After | Opens |
|---|---|---|---|---|---|---|---|
| Mend the Stopped Windmills | Quiet Fields | 6 min | **Strength 150** | 20 Iron Ingot, 3 Conduit | 1 Tuning Fork, 40 Hollow Ash | Step Through | Surge: Grey Harvest |
| Read the Glass Tide | The Far Shore | 6 min | **Magic 180** | 10 Echo Glass | 1 Tuning Fork, 27 Tempest | Step Through | – |

"Time" and the bold stat mean the same as above. A party's time is that of its slowest hero.

## Repeatable quests

| Quest | Place | Time | Stats | Gives |
|---|---|---|---|---|
| Hunt Thornlings | Sacred Grove | 60 s | **Strength 25** | 3 Ancient Bark, 10 Herb |
| Gather Archive Fragments | Ancient Library | 75 s | **Magic 45** | 5 Archive Fragment |
| Hunt Slag Hounds | Old Foundry | 75 s | **Strength 60** | 4 Slag, 300 Gold |
| Hunt Storm Kites | Stormspire | 75 s | **Speed 80** | 2 Storm Feather, 3 Ice Shard |
| Hunt Page Moths | Ancient Library | 75 s | **Speed 65** | 3 Archive Fragment, 3 Lost Parchment |
| Hunt Bell Crabs | Drowned Belfry | 80 s | **Vitality 80** | 2 Bell Bronze, 5 Blue Coral |
| Hunt Hollows | Quiet Fields | 80 s | **Spirit 40** | 3 Hollow Ash, 600 Gold |
| Hunt Echo Stags | The Far Shore | 90 s | **Speed 150** | 2 Echo Glass, 2 Void Shard |
| Clear the Deep Nests | Forgotten Mines | 45 s | **Strength 30** | 6 Web, 1 Ice Shard, 350 Gold |
| Raid the Goblin Stores | Greenwood Forest | 50 s | **Strength 35** | 2 Fire Shard, 2 Ice Shard, 200 Gold |
| Tend the Grove | Sacred Grove | 60 s | **Magic 40** | 15 Moonberry, 4 Ancient Bark, 5 Mana Leaf |
| Net the Tide Pools | Tidal Caverns | 60 s | **Vitality 45** | 8 Leather, 5 Blue Coral |
| Mine the Deep Seam | Forgotten Mines | 70 s | **Strength 80** | 25 Iron Ore, 2 Slag |
| Spirit Walk | Mythril Sanctum | 90 s | **Magic 60** | 8 Shadow I |
| Gather the Shore Sparks | The Far Shore | 80 s | **Spirit 150** | 1 Echo Glass, 1 Void Essence |

### Surge quests

Each holds three charges. One comes back every 10 minutes. They are always a bonus: nothing needs them, and the simulated times leave them out.

| Quest | Place | Opened by | Time | Stats | Gives per charge |
|---|---|---|---|---|---|
| Moon Harvest | Greenwood Forest | Map the Whispering Paths | 60 s | **Speed 20** | 60 Moonberry, 15 Mana Leaf |
| Slime Outbreak | Forgotten Mines | The Miners' Last Shift | 60 s | **Strength 25** | 25 Slime |
| Sandstorm Salvage | Sun-drenched Plains | Dig Out the Caravan | 60 s | **Strength 45** | 3 Sun-baked Scale, 10 Leather |
| Rift Anomaly | Void Rift | Hold the Breach | 60 s | **Speed 150** | 8 Void Shard, 10 Shadow I |
| Slag Tap | Old Foundry | Wake the Great Bellows | 60 s | **Strength 70** | 20 Slag, 2 Iron Ingot |
| Kite Swarm | Stormspire | Climb the Spire | 60 s | **Speed 85** | 8 Storm Feather, 10 Ice Shard |
| Low Tide | Drowned Belfry | Raise the Lesser Bells | 60 s | **Vitality 85** | 6 Bell Bronze, 20 Blue Coral |
| Grey Harvest | Quiet Fields | Mend the Stopped Windmills | 60 s | **Spirit 100** | 10 Hollow Ash, 4 Void Shard |

Auto-quest doesn't repeat them, so the player decides where the charges go.

### Party quests

The Treant Guardian, the Storm Warden, the Tide Warden, the Mythril Construct, Hold the Breach and the Void Sovereign take all three heroes at once, one slot each. Each hero covers a different required stat, so three balanced heroes beat one strong one. Players who already won these fights keep the win.

- The player gives the quest to each hero in turn. A hero goes there and waits, which takes one of their task slots.
- The game works out who covers which stat, and the slowest of the three decides how long the fight takes.
- The fight starts when all three are there, every stat is covered and the cost is in stock. The party pays at that moment.
- A waiting hero can leave alone. Once the fight has started, stopping one hero stops all of them and gives the cost back.
- The Construct needs Strength, Vitality and Magic, no longer Speed, because there is one stat for each hero.

## Abilities and recipes

Every existing cadence gets at least one new ability. Every stat can now be raised through at least three cadences, so three heroes can each raise all five.

| Cadence | New ability | Act | Researched with | Cost |
|---|---|---|---|---|
| Recruit | Refine Scrap | 1 | Strength | 40 Web, 20 Slime, 1,000 Gold |
| Student | Refine Mixology | 1 | Strength | 60 Herb, 40 Log, 20 Moonberry |
| Tide-Caller | Refine Life | 1 | Vitality | 20 Luminous Algae, 3,000 Gold |
| Geologist | Smelting | 2 | Strength | 10 Slag, 2,000 Gold |
| Recruit | Smelting | 2 | Strength | 20 Slag, 3,000 Gold |
| Mythril Weaver | Mythril Work | 2 | Magic | 10 Iron Ingot, 30 Crystal Shards |
| Scholar | Cipher Reading | 2 | Magic | 30 Archive Fragment |
| Scholar | J-Magic | 2 | Magic | 4 Cipher Tome, 4,000 Gold |
| Slayer | J-Speed | 2 | Speed | 12 Storm Feather, 4,000 Gold |
| Apprentice | Alchemy III | 2 | Speed | 10 Storm Feather, 10 Bell Bronze |
| The Sentinel | J-Spirit | 3 | Vitality | 15 Hollow Ash, 15,000 Gold, 5 Echo Glass |
| Student | Shardcraft | 3 | Magic | 6 Cipher Tome, 60 Fire Shard, 60 Ice Shard, 10 Hollow Ash |
| Mythril Weaver | Synthesis II | 3 | Magic | 2 Mythril Spark, 40,000 Gold, 10 Hollow Ash |
| Arcanist | Compound Magic | 3 | Magic | 10 Cipher Tome, 3 Void Essence, 40 Hollow Ash |

**Synthesis I** now costs 1 Mythril Spark, 5,000 Gold, 3 Cipher Tome, 5 Storm Feather, which moves the Tier II spells into the middle of Act 2. Before this, they made most of the act trivial.

| Ability | Uses | Makes |
|---|---|---|
| Refine Life | 1 Luminous Algae | 5 Cure I |
| Smelting | 5 Iron Ore | 1 Iron Ingot |
| Mythril Work | 2 Iron Ingot, 5 Crystal Shards | 1 Mythril Component |
| Mythril Work | 1 Mythril Component, 3 Slag | 2 Conduit |
| Cipher Reading | 5 Archive Fragment | 1 Cipher Tome |
| Alchemy III | 1 Storm Feather | 1,500 Gold |
| Alchemy III | 1 Bell Bronze | 1,500 Gold |
| Shardcraft | 2 Fire Shard | 3 Fire II |
| Shardcraft | 2 Ice Shard | 3 Ice II |
| Synthesis II | 5 Cure I, 1 Hollow Ash | 4 Cure II |
| Synthesis II | 5 Haste I, 1 Storm Feather | 4 Haste II |
| Synthesis II | 5 Shadow I, 1 Void Shard | 4 Shadow II |
| Compound Magic | 5 Earth II, 5 Fire II, 1 Void Essence | 5 Magma |
| Compound Magic | 5 Lightning II, 5 Water II, 1 Void Essence | 5 Tempest |
| Compound Magic | 5 Cure II, 5 Shadow II, 1 Void Essence | 5 Radiance |

This gives four chains:

- **Industry:** Iron Ore → Iron Ingot → Mythril Component → Conduit.
- **Library:** Archive Fragment → Cipher Tome. This gives the Ancient Library a purpose.
- **Shards:** Fire Shard and Ice Shard → Fire II and Ice II, as in the owner's playtest notes.
- **Compound magic:** two Tier II spells → one compound spell.

### New spells

Each hero can put a spell on only one of their five stats. The game has 13 spells today. These six give the heroes more to choose from, without raising the 255 limit. Spells of Tier II stop at 210, and only the three compound spells reach 255, each in two stats.

| Spell | At 100 | Made with |
|---|---|---|
| Cure II | Vitality 160, Spirit 130 | Synthesis II |
| Haste II | Speed 200 | Synthesis II |
| Shadow II | Spirit 200, Speed 100 | Synthesis II |
| Magma | Strength 245, Vitality 245 | Compound Magic |
| Tempest | Speed 245, Magic 245 | Compound Magic |
| Radiance | Spirit 245, Magic 245 | Compound Magic |

### Abilities that did nothing before

Built on 2026-12-27.

| Ability | Effect |
|---|---|
| Mountain Crush (Geologist) | This hero's repeatable mining quests give 50% more materials, but not more gold |
| Master Slayer (Slayer) | This hero finishes hunts in 25% less time |
| Mass Refine (Mythril Weaver) | This hero makes three workshop batches in the time of two, each at its full cost |

## Where each stage's new thing opens

Minutes are from the built game in the simulator, with 10-second pauses.

| Stage | Minutes | New stat | New places | New idea |
|---|---|---|---|---|
| 1. Village | 0–18 | Strength (10) | Mines, Greenwood Forest | Cadences, spells, auto-quest |
| 2. Forest and mines | 18–60 | Magic (24), Speed (57) | Ancient Ruins, Ancient Library | Recipes that feed each other, surge quests |
| 3. Grove | 60–85 | – | Sacred Grove, Plains | Bosses and wardens |
| 4. Water | 85–154 | Vitality (99), Spirit (142) | Hidden Oasis, Tidal Caverns | Location bonuses, faster travel |
| 5. Peaks and foundry | 154–260 | – | Crystal Peaks, **Old Foundry**, **Drowned Belfry**, **Stormspire**, Mythril Sanctum | More task slots, industry, party quests, Tier II spells |
| 6. The rift | 260–394 | – | Void Rift, **Quiet Fields**, **The Far Shore** | Spells as fuel, compound spells |

## For the art director

### New places

| Place | Reached from | Look |
|---|---|---|
| Old Foundry | Forgotten Mines | A vaulted hall cut into black rock, with rows of cold furnaces, hanging chains and one crucible glowing orange |
| Drowned Belfry | Tidal Caverns | A leaning stone tower inside a flooded cave, with green bronze bells hanging half in the water and shafts of pale light |
| Stormspire | Crystal Peaks | A thin copper-capped tower above a purple cloud sea, ringed by floating steps, with lightning always in the background |
| Quiet Fields | Void Rift | Rolling farmland drawn only in greys, with stopped windmills and one hill where green is coming back |
| The Far Shore | Void Rift | A black beach under a torn violet sky, with dim blue sparks washing in like shells |

### New monsters

All are ordinary, animated monsters for hunting quests.

| Monster | Place | Look |
|---|---|---|
| Thornling | Sacred Grove | A knee-high bundle of grey briars that walks on its roots and has one red bud for an eye |
| Slag Hound | Old Foundry | A low, heavy dog of cooled black slag with orange light in its cracks |
| Page Moth | Ancient Library | A pale moth the size of a cat, its wings made of written pages |
| Bell Crab | Drowned Belfry | A broad blue crab that wears a cracked bronze bell as its shell |
| Storm Kite | Stormspire | A flat, ray-shaped flyer with a long ribbon tail and sparks along its edges |
| Hollow | Quiet Fields | A person-shaped chalk outline with nothing inside, swaying as it walks |
| Shade | Void Rift | A dripping ink-black shape with long arms and two violet eyes, for the existing quest Seal Lesser Rift Nodes |
| Echo Stag | The Far Shore | A slender glass stag followed by two faint copies of itself |

Slag Hound and Echo Stag can share a four-legged skeleton, and Page Moth and Storm Kite a flying one. The Storm Warden and Tide Warden are bosses, so they are still pictures: a winged copper statue wrapped in lightning, and a stone giant with a waterfall for a beard.

## What the prototype shows

| | Today | Prototype |
|---|---|---|
| Whole game, 10-second pauses | 213 min | 420 min (7.0 hours) |
| No pauses / 5 / 15 seconds | – | 374 / 413 / 462 min |
| Longest wait, 10-second pauses | 14 min | 14 min |
| Time on one-time tasks | 14% | 22% |
| Unlimited loops | none | none |

With all three acts built, the simulator shows, in minutes:

| | No pauses | 5 s | 10 s | 15 s |
|---|---|---|---|---|
| Act 1 ends | 141 | 146 | 154 | 157 |
| Act 2 ends | 238 | 247 | 260 | 274 |
| Hold the Breach is won | 300 | 316 | 330 | 359 |
| Whole game | 362 | 377 | 394 | 422 |
| Longest wait | 12 | 12 | 12 | 13 |
| Time on one-time tasks | 28% | 28% | 27% | 25% |

Two things are still open:

- **Costs and rewards of Acts 2 and 3 are below the design's targets.** Act 2 costs are 4 hero-minutes on average, not 15 to 40. Four times the costs brings them to 14, but Act 2 then lasts 52 minutes longer, there are waits of 19 minutes, and one-time tasks fall to 23%.
- **Pacing in Act 1 changes.** Nine new quests bring the end of the current early game from about minute 112 to about 158. Tune this against the owner's own playthrough.

## Building it

1. **Rules first:** party quests, surge quests, and story text with a journal. Each needs changes to the game rules and the simulator.
2. **One act per release,** each with its quests, places, art and music, and a new pacing baseline.
3. **Existing saves:** nothing new may depend on the reward of an old one-time quest, because players who finished it won't get that reward. This is why the notes come from new "Listen to" quests and not from the wardens.

## Quest texts

| Quest | Text |
|---|---|
| Map the Whispering Paths | The paths move when nobody hums. Draw them anyway. |
| Burn Back the Blight | Grey thorns are choking the grove. Fire still works on them. |
| Hunt Thornlings | Cut down what the blight sends out at night. |
| The Miners' Last Shift | Their lamps are still lit. The tunnel ends at a wall nobody in the village built. |
| Read the Cracked Murals | Five giants stand in a ring around a fire. All of them face inward. |
| Listen to the Root | The Treant is quiet now. Under its bark, one low note is still sounding. |
| Dig Out the Caravan | A whole caravan of bronze bells, buried on its way out of the ruins. |
| Follow the Dry Riverbed | The river didn't dry up. It was led away, on purpose, to the caverns. |
| Chart the Drowned Stair | Steps cut for feet, a long way below the waterline. |
| Restore the Reading Room | Mend the shelves and the books begin to make sense again. |
| Gather Archive Fragments | Collect the torn pages before the moths do. |
| Open the Foundry Gates | The strange wall in the mine is a door. It opens from this side only. |
| Hunt Slag Hounds | They sleep in the cold furnaces and wake up hungry. |
| Clear the Flues | A hundred years of soot, and something nesting in it. |
| Light the First Crucible | One furnace, one fire, and the first new metal in a century. |
| Repair the Ore Rail | Lay the track again and the mountain can be worked from both sides. |
| Raise the Conduit Line | Carry the forge's power up to the summit, one pylon at a time. |
| Hunt Storm Kites | They ride the wind above the tower and steal anything that shines. |
| Climb the Spire | The stairs were built for something with longer legs. |
| Catch the Lightning | Hold a conduit up high, and don't let go. |
| Defeat the Storm Warden | It has kept the sky shut since the forge went out. |
| Listen to the Storm | When the wind drops, the tower sings. |
| Listen to the Stone | Put an ear to the broken crystal. The mountain is humming. |
| Hunt Page Moths | They eat the words first, then the paper. |
| Rebuild the Index | Without an index, a library is only a pile. |
| Decipher the Founders' Oath | "We put out the fire, and we will not say why." Then a page is missing. |
| Open the Locked Wing | The missing page is in here. So are the names of everyone who signed it. |
| Swim to the Belfry | The river was led here to drown a tower full of bells. |
| Hunt Bell Crabs | Each one wears a broken bell and rings when it's angry. |
| Raise the Lesser Bells | Haul the small bells up into the air and hear them again. |
| Defeat the Tide Warden | It holds the water over the bells so that nobody can ring them. |
| Listen to the Tide | The caverns breathe in and out, always on the same note. |
| Ring the Evening Bell | Goblins come to the village gate at dusk. They aren't raiding. They're hiding. |
| Set the Four Notes | Root, stone, tide and storm. Set them in the door, and the last warden wakes. |
| Listen to the Heart | The Construct guarded one thing: the last note the Great Forge ever played. |
| Cross the Fading Line | Beyond this line, nothing has a colour or makes a sound. |
| Hunt Hollows | Outlines of things that used to live here. |
| Find the Lost Miners | They're all here, standing in rows, as grey as the grass. |
| Sing Them Home | Every miner knows the old shift song. Start it, and wait for them to join in. |
| Plant the First Colour | One green stem in a grey field. Shade it, and guard it. |
| Anchor the Field Bells | As long as the bells ring, the grey stops here. |
| Relight the Beacons | Three fires on three hills, so that people can find the way back. |
| Hold the Breach | Everything on the other side comes at once. Stand together. |
| Trace the Stolen Sparks | Every mythril spark was taken from somewhere. Follow one home. |
| Bargain with the Fallen | The Founders will help, if you finish what they were afraid to. |
| Rebuild the Great Anvil | Big enough for a shield that can turn the silence aside. |
| Wake the Root | Give the grove its note back, and it will hold the forest. |
| Ring the Drowned Bells | All of them, at once, under the sea. |
| Chain the Storm | Tie the storm to the tower, so that it guards the sky and doesn't shut it. |
| Carve the Stone Road | A road from the summit to the edge of the world. |
| Step Through | The rift is a door. It always was. |
| Hunt Echo Stags | Their footsteps arrive before they do. |
| Walk the Far Shore | A beach of cold sparks, under a sky with holes in it. |
| Return the First Spark | The Founders took this one first. Put it back. |
| Speak the Founders' Names | Read the list aloud, so that they can stop standing guard. |
| Tune the Great Forge | Five notes and one core. Light it again, and this time it takes nothing. |

Texts to replace in today's content:

| Quest | New text |
|---|---|
| Prologue | Nobody alive has ever heard the hum. This morning, three people in the village did. |
| Help Around the Village (was Tutorial Section) | Carry water, mend fences, stack wood. Once is enough to be trusted with more. After that, do it for the gems. |
| Learn About Cadences | Everyone works to a rhythm. Find out where yours comes from. |
| Learn about the Mines | The miners went down for one last shift. Ask who saw them. |
| Recover the Ancient Tome | A book of old working songs, somewhere under the ruins. |
| Defeat Treant Guardian | It guards the grove from everyone, even from help. |
| Scavenge Scrap | Pick through what the miners left behind. |
| Rekindling the Spark | One spark, one hearth. Light it and see who notices. |
| Defeat the Mythril Construct | The last warden stands in front of the last note. |
| Commune with the Fallen | The Founders are still here. They have been waiting to be asked. |
| Defeat the Void Sovereign | It has come for what was taken. Stand behind the shield, and stand your ground. |
