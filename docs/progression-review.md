# Progression review

Status: approved by the owner on 2026-12-27, including the four new decisions at the end. `docs/design-decisions.md` has the rulings. The tasks are being built in the order given here.

It looks at the game as it is with Act 3 (commit 57755a5): 108 quests, 10 cadences, 58 abilities, 39 recipes, 19 spells.

## Verdict

The frame is right and should stay: the stat formula, one stat opening per stage, the length, and Act 2, which is the best-paced part of the game. Four things hold back the fun and the pace:

1. **The game stops when you look away.** Ten minutes with the phone asleep moved a quest forward by one second. A night with the game closed finished three tasks.
2. **One hero plays the game.** The strongest hero does 65% of all quest time. The other two hunt bats, and one of them has no raised stat until minute 206.
3. **The last two hours tell a story but nothing grows.** The best hero is at the limit of 255 before Act 3 is half done, gold has nothing left to buy from about minute 200, and the last hour is one quest at a time.
4. **The rhythm swings between too much and too little.** Twenty-five new things in the first ten minutes, then one quest in fourteen minutes. Thirty minutes of leather. Ten quests in one moment when the Void Rift opens.

The plan: heroes keep working while you are away; several heroes can wear the same spell and each goes on one adventure at a time; every place gets more to do, built from what the game already has; and the chores and unclear moments go.

## How to read the evidence

- **Measured** means a number from the simulator or the content file. The run used is three heroes with a 10-second pause before each choice: 394.0 minutes (361.8 without pauses), which matches `pacing_baseline.json`.
- **Seen** means I played the published game from this branch in Chromium through Playwright, on a 1366×768 desktop and a 390×844 phone, from a fresh start and from saves the simulator wrote at 18 points of its run.
- **Judgement** is my opinion.

One warning about the simulator: it is one greedy player. Small changes move its whole run by 30 to 50 minutes because the order of its purchases changes (see "Trials"). I treat differences smaller than that as noise.

## Findings

### 1. The game stops when you look away

- **Seen:** A quest stood at 44 of 414 seconds. After ten minutes of device sleep it stood at 45.
- **Seen:** I closed a game at minute 125 and came back eight hours later. The three tasks in progress had finished once: gold went from 15,150 to 18,500, leather rose by 20, one quest was done. No hero had started a second run. Nothing told me what had happened.
- **Measured in the code:** The game loop counts at most one second per tick (`DashboardViewModel.RunGameLoopAsync`). On load, the time away is added only to tasks in progress (`PersistenceService.LoadAsync`); auto-quest doesn't repeat for the time missed. Surge charges are the only thing that refills while the game is closed.
- **Not measured:** how hard a real phone slows a tab in the background. The loop's one-second limit means it can only be this bad or worse.
- **Judgement:** This is the largest gap. The game asks for 6 to 8 hours and the design rule is two-thirds idle, but idle time only counts while the screen is on and the tab is in front. On a phone that isn't possible. Loved idle games do the opposite: the player comes back to "a fat stack of resources to reinvest" (Guan), and Melvor Idle counts up to 12 hours away. The moment of return should be the best moment of a session. Here it is the emptiest.

### 2. One hero plays the game

- **Measured:** A hero is sent on a one-time quest 80 times, and 59 of those times it is the strongest hero, who does 65% of all one-time quest time. Outside the five party fights the count is 54, 10 and 1.
- **Measured:** The second hero first has a stat of 25 at minute 114, the third at minute 206. At minute 90 the heroes' best stats are 76, 10 and 10.
- **Measured:** Of 15 stat slots (five stats, three heroes), at most 3 can be filled by minute 60 and 5 by minute 120, because that is how many spells exist.
- **Why:** A hero may hold any number of cadences, a quest uses one hero's stat, and Logistics gives the same hero up to three slots. So the best play is to give one hero everything and let them run three quests at once.
- **Judgement:** The junction choice is the heart of the design: which hero, which stat, which spell. Today it is solved once, with "everything on one hero". The outfits show a job system, but the rules don't ask for one. Final Fantasy V makes every character's job matter by limiting what each can carry. Mythril has party fights for this, but only five, all after minute 200.

### 3. The last two hours tell a story but nothing grows

- **Measured:** Gold earned in the whole game is about 713,000. The player spends 208,500 and ends with 504,698, so 71% is never used. After about minute 200 nothing costs gold. Three Act 3 quests still pay 30,000, 20,000 and 15,000 gold.
- **Measured:** The best hero reaches 255 in Magic at minute 246, Strength at 270, Vitality at 275 and Speed at 300. Act 3's stat requirements (120 to 220) are met before Act 3 starts.
- **Measured:** Act 2 brings 5.5 new things per ten minutes and 20 abilities. Act 3 brings 2.8 and 4 abilities. Its new spells arrive too late to matter: Magma adds nothing over Earth II for a hero at the limit, and Tempest is weaker than Haste II and Lightning II.
- **Measured:** Six quests of Acts 2 and 3 give only a keepsake for the last quest: Listen to the Storm, the Stone, the Tide and the Heart, the Void Sovereign, and Tune the Great Forge itself.
- **Measured:** In the last hour, 9 one-time quests of 7 to 10 minutes run mostly in single file. Only one quest is open for 49% of those minutes. From Hunt Echo Stags on, the story is close to one line: Walk the Far Shore, two quests, the Aegis, the Sovereign, the forge.
- **Judgement:** The story of Act 3 is the game's strongest, and it plays as a queue. A reward has to change what the player can do next. In Act 3 almost none does.

### 4. The rhythm swings between too much and too little

Measured, with pauses. "Starts" are tasks the simulated player started by hand in ten minutes; on a phone each is two taps.

| Minutes | What is new | Waits | Starts per 10 min | Judgement |
|---|---|---|---|---|
| 0–10 | 13 quests, 7 abilities, 3 cadences, 3 places | none over 2 min | 35 | Crowded but guided. Seen on a phone: 31 taps in the first 2.4 minutes, mostly 30-second "Learn about…" quests one at a time |
| 10–30 | 2 quests, 5 abilities, Arcanist, 2 places | 9.5 min without a one-time quest finishing; 27% of hero time on Scavenge Scrap | 17–24 | The first thin stretch comes straight after the tutorial |
| 30–60 | 9 quests, Magic Pocket I, Speed, Tide-Caller | all under 8 min | 9–16 | Good |
| 60–80 | 4 quests, the Treant Guardian | the Treant takes 8 min while two heroes hunt bats | 16–24 | Act 1's best fight is watched, not played |
| 80–120 | 6 quests at once, then none for 30 min | 30 min with no one-time quest in progress; Harvest Sea-Life is 69% of hero time from 90 to 120 | 5–21 | The flattest stretch. Three abilities cost 140 leather at 5 a run |
| 120–150 | Magic Pocket II, Geologist, Scholar, slots 1 → 3 | fine | 8–67 | Good: stats jump from 76 to 150 |
| 150–160 | 7 quests, 9 abilities, 2 cadences, Crystal Peaks; 5 Mythril Weaver abilities in one minute | none | 76 | Too much to read |
| 160–260 | 23 one-time quests over three places, 3 party fights, Tier II spells | all under 10 min | 45–166 | The best part: a one-time quest is running 91% of the time. But starts climb steeply |
| 260–270 | 10 quests of both kinds in one moment, Void Rift | none | 135 | Too much to read |
| 270–330 | 2 or 3 quests per 10 min, 2 abilities | up to 12 min | 71–165 | Story moves, nothing grows |
| 330–394 | 9 quests, 2 abilities | 13.4 min without a quest finishing; Sovereign and forge back to back | 64–169 | Slow, single-file ending |

Also measured: from minute 59 to 99 no stat of any hero rises. In the simulator, four quests sat ready from minute 86 to 116 while it gathered leather; a person would start them, which is why the plan adds a second player style to the tests.

### 5. Chores grow as the game goes on

- **Measured:** The simulated player restarts the same task in the same slot 471 times. Starts by hand go from about 100 in the first hour to 509 in the fourth and 624 in the sixth.
- **In the rules:** Auto-quest repeats only slot 1 (and slot 2 with the Scholar), and only for a hero holding a cadence that has the ability.
- **Seen:** At minute 215 a hero with Arcanist and Mythril Weaver had no repeat switch at all, so every 6-second workshop batch took two taps. The workshop showed 36 recipes in one list.
- **Measured:** Quests that spend equipped spells make stats swing. The best hero's Strength goes 255 → 110 → 210 between minutes 290 and 320, and each drop is refilled by hand in the workshop. Reviews of Final Fantasy VIII name the same two problems: magic kept as stock discourages spending it, and the upkeep is menu work.
- **Measured:** Hunt Bats is the best gold per second from minute 3 to the end. It takes 239 hero-minutes, 12.5% of all hero time, in 1,391 runs. It is where a hero goes when there is nothing else to do.
- **Measured:** 15 of the 34 repeatable quests are run fewer than ten times, 8 of them once or twice (Spirit Walk, Power the Forge, Study Ancient Texts, Archive Sifting, Harvest Geodes, Purify the Grove, Harvest Void Essence, Attune Void Crystals). 8 of the 39 recipes are never used: both Refine Scrap recipes, Fire I from Basic Gems, Cure I from Luminous Algae and from Solar Essence, Lightning I and Ice II from Ice Shards, and gold from Sun-baked Scales. Alchemy III is bought at minute 216, when gold is already worthless.
- **Measured:** Solar Essence is the one material that runs out, the last "starving activity" of roadmap item 7. Six exist in the whole game: one from Locate the Hidden Oasis at about minute 85 and five from Plant the First Colour at about minute 295. Its only use is Refine Life, where one gives 15 Cure I. That is what 35 seconds of Chop Wood gives through Ancient Bark, and all six together don't fill one stack. The simulated player never used the recipe, nor the one from Luminous Algae; it made all its Cure I from Ancient Bark, in 149 batches.
- **Judgement:** Pecorella's rule for idle games is that the newest source should be the most valuable. Here the oldest one is, so each new hunting ground is visited for a quest's shopping list and then left.

### 6. Goals are clear one at a time, but not together

- **Seen, and good:** A quest card says what is missing in red ("Needs 1000 Gold (you have 600), 25 Strength (your best is 10)") and what it opens. Sending a hero is two taps. The party quest card names who covers which stat.
- **Seen:** No screen lists the open goals. Nothing says where a missing item comes from. A running task shows a bar but not the time left.
- **Seen:** At minute 3 the cadence panel lists 18 abilities. Some cost Slag, Storm Feathers or Hollow Ash, which the player meets three to five hours later.

### 7. The game ends without an ending

- **Seen:** Tune the Great Forge finishes, a story card shows for about 15 seconds, and it is gone. Afterwards every quest and ability is done, the heroes stand idle, and the menu shows the play time. There is no end screen and nothing to come back to.

### 8. What the simulator can't see

It reports the length, the longest wait, the share of one-time tasks and endless loops. It doesn't see findings 1, 2, 3 and 5, and it ignores surge quests. It also stands for one kind of player only. "New measures" below proposes checks for each.

## The eight questions in brief

1. **Decisions.** "What do I buy next" is a real choice all game. "Which quest next" often isn't: fewer than two one-time quests are open for 25% of all minutes. "Who carries what" is solved once (finding 2). "Where do idle heroes go" is always Hunt Bats.
2. **Rhythm.** Finding 4. The first 30 minutes go from crowded to thin; the last hour is single file.
3. **Rewards and growth.** Early spells are felt at once (Strength 28 at minute 10 is a clear step). Growth stops for 40 minutes in Act 1 and for the best hero from minute 300. Gold dies at minute 200.
4. **Idle and active play.** Ten minutes, an hour and a night away all give the same: the tasks in progress finish once (finding 1).
5. **Variety.** Seven kinds of task exist, but Act 1 (154 minutes) uses only quests, research, the workshop and travel, plus three surge quests. Party fights start at minute 200. Act 2 has no surge quest, though the ruling of 2026-12-27 says each act brings some.
6. **Clarity.** Finding 6.
7. **After the ending.** Finding 7.
8. **What the simulator misses.** Finding 8.

## What works and must not be lost

- **The stat formula and the workshop steps.** The first spells are felt, and late ones don't erase quests.
- **One stat opens per stage**, and no task uses a stat before it can be raised.
- **Act 2's shape:** three places open side by side, each ends in a fight, and they meet at the Construct. It is the model for the rest.
- **Party fights**, and their card.
- **Quest cards** that say what is missing and what opens.
- **Two taps to send a hero**, on desktop and phone alike.
- **Auto-quest that resumes** when its cost can be paid again.
- **No endless loops**, and the 15-minute limit on waits.
- **The length:** 394 minutes is inside 6 to 8 hours, with room for the changes below.
- **Outfits that show the cadence.** The plan gives them meaning.

## What the owner ruled

On 2026-12-27 the owner approved all eight recommendations of the first version of this review and added two rulings (`docs/design-decisions.md`):

- **Shared magic.** Several heroes can junction the same spell. Each hero can still put a spell on only one of their own stats.
- **Fill out what is there.** Where the game feels stale, or one hero solves everything, the existing acts get more to choose from. No patches of single spots, and no new acts.

The findings above stand as written. From here on the document is revised: shared magic is worked out, the content plan is by place instead of by fix, and the tasks are in new batches.

## Shared magic, worked out

I tried it in a copy of the simulator and the rules, with a simulated player who spreads cadences: the heroes take turns picking the cadence that adds most to what they carry. All runs are with 10-second pauses.

| | Today | Shared magic | and a spreading player | and one adventure per hero | the same, quests first | and Tier II below the limit |
|---|---|---|---|---|---|---|
| Whole game, minutes | 394.0 | 354.4 | 372.5 | 377.2 | 379.6 | 391.4 (403.2 quests first) |
| Quest time by hero | 65 / 24 / 11% | 42 / 41 / 17% | 36 / 33 / 31% | 41 / 33 / 26% | 40 / 32 / 28% | 34 / 33 / 33% |
| Minute by which every hero has a stat of 25 | 206 | 55 | 26 | 26 | 33 | 26 |
| Spells worn at the end, of 19 | 14 | 5 | 5 | 5 | 5 | 7 |
| Hero time in the workshop | 25% | 15% | 18% | 19% | 19% | 23% |
| Hero time on Hunt Bats | 12.5% | 24.5% | 12.6% | 12.2% | 10.4% | 12.3% |
| Gold left at the end | 505,000 | 1,038,000 | 1,045,000 | 1,111,000 | 957,000 | 1,036,000 |
| Longest wait, minutes | 12.4 | 11.8 | 11.5 | 11.1 | 12.7 | 13.9 (15.0) |

### What it does

- **It fixes "one hero plays the game".** With a spreading player the three heroes share quest time almost evenly, and two heroes have Strength 28 at minute 16.
- **It makes one adventure per hero cheap.** That rule cost 33 minutes under the old magic and costs 5 to 17 now.
- **The two player styles meet.** The player who does quests first took 443 minutes under the old rules and takes 380 now, the same as the buyer.
- **The game gets shorter**, and shared magic alone falls under 6 hours. With the approved shorter Act 3 quests as well, the trial ends at 338 minutes. With Tier II below the limit too (decision 1), it ends at 369 minutes, or 360 for the player who does quests first. So the approved rules together land on 6 hours, and the main path has room for the new content.
- **Heroes run out of things to do.** In Act 1 fewer than three one-time quests are open for 72% to 100% of the minutes, and the three heroes spend 224 hero-minutes on Hunt Bats. This is where the new content goes.
- **Fewer chores, more gold.** The party fills 5 stacks instead of 14, so workshop time falls. Gold left over doubles to about a million, so gold needs uses even more.

### With one adventure per hero and the Treant fight

Both rules now work from the start. In the trial the heroes at minute 30 were a Strength hero (Recruit), a second Strength hero (Apprentice) and a Magic hero (Student and Arcanist). Today the third hero has no raised stat until minute 206.

The Treant Guardian keeps Strength 40 and Magic 40 and gets Speed 25 as its third stat. Party fights keep the rule that each hero covers a different stat. Under shared magic they are the moments where the heroes must differ, so the content plan adds two short ones.

### Do the heroes become the same?

**Measured:** not in Act 1. From the middle of Act 2 two of them are alike, and by the end all three would have 255 in everything from five spells.

| Minute | Hero 1 | Hero 2 | Hero 3 |
|---|---|---|---|
| 30 | Recruit: Strength 28 | Apprentice: Strength 28 | Student, Arcanist: Magic 34 |
| 60 | Recruit, Arcanist: Strength 46, Magic 58 | Apprentice: Strength 46 | Student: Speed 40 |
| 120 | Student, Tide-Caller: Vitality 76, Magic 76, Speed 76 | Apprentice, Arcanist: Magic 90 | Recruit, Sentinel: Vitality 94 (all three: Strength 46) |
| 200 | Strength 130, Vitality 150, Magic 90, Speed 150 | the same | the same |
| 260 | 255 in three stats, Speed 190 | the same, and Spirit 190 | the same as hero 2 |

Three things keep them different:

1. **Cadences stay with one hero.** That covers who can raise which stat, and also slots, auto-quest, recipes, travel and auras.
2. **The order in which the J- abilities come.** For most of Acts 1 and 2 a stat has one or two heroes who can raise it. In the trial, the first, second and third source of each stat were learned at these minutes: Strength 9, 16, 82. Magic 22, 84, 158. Speed 52, 147, 194. Vitality 88, 102, 145. Spirit 71, 155, 330. Content should keep these gaps, except for Strength, where the owner wants two heroes early.
3. **One spell, one stat for each hero.** This only matters if the best spells are good at two stats. See "What late spells are for".

### Spending a spell now weakens several heroes

**Measured:** stats fall by 40 or more in 25 minutes of the trial, down from 39 today, because there are fewer stacks to pay from. But six times all three heroes fall at once. At minute 273, Plant the First Colour takes 60 Water II and everybody's Vitality drops by 143.

**In the rules today:** only the hero who pays is protected. Their quest keeps its time and its requirement (`ResourceManager.SpendsSpellsOf`). Another hero who wears the same spell keeps their running quest for the moment, but it is cancelled the next time their equipment is checked.

What I recommend:

- **A payment never cancels or slows a quest that is already running, for any hero.** A repeating quest stops with a message when it can't start again, as today.
- **The quest card names everyone the payment weakens**, with their stat before and after.
- **Party fights are safe as they are.** The party pays when the fight starts, and the fight's time and requirements are set before that. The Mythril Construct costs 60 each of Fire I, Ice I, Earth I and Water I; in the trial the party wore Tier II by then, so nobody was weakened.
- **Old tiers are for paying.** A quest's spell cost should name the tier below the one the party wears at that stage. Acts 1 and 2 already do. Act 3's five payments in Tier II spells take worn stacks. I would keep them, because giving back is what Act 3 is about and one refill now restores all three heroes, but never two in a row on the same stat.

### What late spells are for

**Measured:** at the end of the trial the party wears Earth II, Water II, Lightning II, Haste II and Radiance. The other 14 spells are ingredients, payments or nothing. All three heroes are at the limit when Act 2 ends, so Act 3 has no growth at all.

What I recommend, and tried:

- **Tier II spells stop at 210.** A full stack of Earth II gives Strength 210 instead of 255, and the others follow.
- **The three compound spells are the only way to 255, and each is the best at two stats.** Magma: Strength and Vitality. Tempest: Speed and Magic. Radiance: Spirit and Magic. A hero can put each on one stat only, so a hero reaches 255 in three stats at most, and the player decides which.
- **Compound Magic comes at the start of Act 3**, so this growth runs through the act.

In the trial the game took 391 minutes (403 for quests first), and 369 (360) with the shorter Act 3 quests. All three heroes stood at 210 through Act 3, and at the end one wore Magma on Strength and another wore it on Vitality. Late spells then have three uses: the old tier pays and feeds the next, Tier II carries the party through Act 2, and the compound spells are the last choice of the game.

This changes spell strength in existing saves, so it is a decision for the owner.

### Other things the rule touches

- Dragging a spell to a second hero no longer takes it from the first. The preview of what the first hero loses goes.
- Saves keep their junctions. Nothing is taken.
- The Encore fights should ask for what shared magic doesn't give for free: three heroes who each chose a different pair of 255s.

## The proposal

### A. Heroes keep working while you are away (approved)

When the game clock missed time (tab in the background, phone asleep, game closed), the game plays that time on return, under the normal rules. Running tasks finish. Repeating work goes on for up to one hour per absence. A hero who finishes a one-time quest waits for the player. A card on return says what happened.

**Risk:** an hour of three heroes on Hunt Bats is about 54,000 gold at base speed, so gold needs the uses in C. **It worked if** ten minutes asleep moves a quest ten minutes, in a browser test.

### B. Three heroes, three jobs (approved, with shared magic)

A hero can be on one adventure at a time. Several heroes can wear the same spell. The Treant Guardian is the first party fight. The simulated player spreads cadences. Details and numbers are in "Shared magic, worked out".

**It worked if** the busiest hero does at most 45% of the quest time (65% today, 41% in the trial) and every hero has a stat of 25 by minute 30.

### C. Fill out what is there (replaces "rewards" and "rhythm")

The first version of this plan moved a few quests and lowered a few prices. The owner asked for more to choose from instead. So every place gets one or more of these, built from what the game already has:

- **A side line:** two or three quests on a different stat than the place's main line, so another hero has work there. It is optional and ends in something that lasts.
- **A better job:** a new repeatable quest that pays the same gold as Hunt Bats and also goods the next quests need, so idle heroes move on with the story.
- **A party job:** a short party quest of 4 or 5 minutes that is not a boss.
- **A reason to return:** a quest in an Act 1 place that opens in Act 2.
- **A choice:** Tuning Forks. The ends of six side lines each give one. In the village a fork buys one of six improvements for the whole party. Two forks come in each act, so the player chooses what comes first and has all six by the end.
- **A use for what is unused today:** the dead quests, recipes and late spells of finding 5.

The list is in "What each place gets". It is all optional: no quest on the main path needs any of it. Nothing in it opens before the first junction, so the first ten minutes stay as they are.

**The player notices:** three heroes with three different things to do from minute 10, a reason to go back to old places, and rewards that change what comes next.
**Cost:** large, but in small pieces: 18 one-time quests, 2 party jobs, 6 village offers, 6 repeatable quests and 4 surge quests, with almost no new art.
**Risks:** more rewards make the main path faster, and more quests make the simulated player slower. Neither is measured yet, because the content doesn't exist. Each batch is checked against 6 to 8 hours as it lands.
**It worked if** three or more one-time quests are open for at least 60% of the minutes in every stage after the first (Act 1 has 0% to 28% in the trial), no repeatable quest takes more than 8% of hero time, and at most 25% of all gold is unspent.

### D. Fewer chores, clearer goals (approved)

- **The workshop keeps going:** a recipe repeats in any slot, for any hero, until its input runs out or the stack is full.
- **A goals list** in the journal, **"where do I get this"** on a missing item (part of roadmap item 12), and **time left** on running tasks.
- **Unknown abilities show as "???"** until the player has seen what they cost.
- **An end screen**, and later three optional Encore fights that give no power.

**It worked if** restarts of the same task fall under 50 (471 today) and a new player sees at most 8 readable abilities at minute 3 (18 today).

### What I rejected

- **A limit on cadences per hero.** It takes equipped cadences from existing saves, and ten cadences are too few for it to be interesting.
- **A shop that sells materials for gold.** It turns every material into gold and the whole game into Hunt Bats.
- **More boss fights.** During a party fight nothing else can be done, so the new party quests are short jobs, not bosses.
- **A bonus for staying on the same repeating task.** A new system that rewards not touching the game.
- **Forks that can be spent only once, with the other offers lost.** A choice that punishes is worse than a choice of order in a game without resets.
- **New monsters or places for the side lines.** Every new quest uses a place, monster and action that exist.
- **Unlimited time away, daily rewards and timers.** They suit endless games.
- **Anything against the fixed rules:** resets, permanent stats, equipment, a fourth hero.

## What each place gets

How to read the tables:

- **Stat and time:** the stat a hero needs, and how long the quest takes at that stat. Party jobs name three stats, one for each hero.
- **Numbers are starting points.** The builder fits costs and rewards into the stage targets with the simulator.
- **Art and sound:** "none" means the quest reuses a prop, monster and action that exist. The props named are in `wwwroot/assets/world/manifest.json`.
- Stage 2 quests open when the first J-Str is learned. The content format lets a quest wait for another quest only, so it needs a small addition (task 7).

### The village and the Tuning Forks

**Now:** the tutorial quests, Recover the Ancient Tome, and Ring the Evening Bell in Act 2. After minute 4 nobody has a reason to be here.

**Gets:** two errands, and the six offers that forks pay for.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Mend the Well Rope | one-time, stage 2 | Strength 20, 2 min | 20 Web | 600 Gold, 10 Herb | – | "The rope holds, and the bucket comes up full. For a moment the water rings like a struck glass." | none (the `well` prop) |
| Return the Stolen Tools | one-time, stage 2 | no stat, 1 min | – | 10 Potion, 400 Gold | – | "The tools go back on their pegs. The smith turns the humming pot over twice and says nothing." | none (`villager`) |
| Tune the Smith's Hammer | offer, Act 1 | no stat, 2 min | 1 Tuning Fork, 30 Iron Ore | Every hero brings 25% more from mining quests | – | "The hammer rings true. Ore splits where the smith wants it to." | one sound for all six offers |
| Tune the Hunters' Horn | offer, Act 1 | no stat, 2 min | 1 Tuning Fork, 30 Web | Every hero finishes hunts 10% sooner | – | "The horn carries to the tree line and back. Whatever hears it stops to listen." | – |
| Tune the Mill Wheel | offer, Act 1 | no stat, 2 min | 1 Tuning Fork, 40 Log | Every hero makes four workshop batches in the time of three | – | "The wheel finds its pace and keeps it." | – |
| Tune the Road Stones | offer, Act 2 | no stat, 2 min | 1 Tuning Fork, 3 Conduit, 10,000 Gold | Every hero travels 25% faster | – | "Each stone hums the name of the next. Nobody on the road is lost for long." | – |
| Tune the Gatherers' Baskets | offer, Act 2 | no stat, 2 min | 1 Tuning Fork, 10 Storm Feather, 10,000 Gold | Every hero brings 25% more from gathering quests | – | "The baskets weigh the same full as empty. The gatherers have stopped asking why." | – |
| Tune the Scribes' Lamps | offer, Act 2 | no stat, 2 min | 1 Tuning Fork, 2 Cipher Tome, 10,000 Gold | Every hero finishes library work 20% sooner | – | "The lamps burn without smoke. Someone has started copying the old books again." | – |

**New item:** Tuning Fork, a keepsake, with one icon. "A fork of grey metal that still holds a clear note." The six forks come from Trail the Goblins North and Open the Lamp Room in Act 1, Wake the Great Bellows and Master the Void in Act 2, and Mend the Stopped Windmills and Read the Glass Tide in Act 3.

### Forgotten Mines

**Now:** four hunts and two mining jobs on Strength, Unlock Mining, The Miners' Last Shift, the surge quest Slime Outbreak. Hunt Bats is the game's best gold from minute 3 to the end.

**Gets:** the east drift, a side line that follows the miners' own marks and comes back in Act 2.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Shore Up the East Drift | one-time, stage 2 | Strength 20, 3 min | 30 Log | 20 Iron Ore, 500 Gold | Follow the Tally Marks | "New timber under old rock. Behind the fall, someone scratched a tally of days into the wall. It stops at nine." | none (the `logs` prop) |
| Follow the Tally Marks | one-time, stage 3 | Strength 30, 5 min | 10 Potion | 2,000 Gold, 10 Basic Gem | Clear the Deep Nests | "The marks lead down, not out. The miners weren't lost. They were following something." | none (`lamps`) |
| Clear the Deep Nests | repeatable hunt, stage 3 | Strength 30, 45 s | – | 6 Web, 1 Ice Shard, and the same gold per minute as Hunt Bats | – | – | none (`spider`) |
| Open the Lamp Room | one-time, stage 4 | Vitality 50, 7 min | 40 Iron Ore | 1 Tuning Fork, 15 Fire Shard | Reopen the East Drift, in Act 2 | "Forty lamps, trimmed and full, as if the shift had only stepped out. By the door hangs a fork of grey metal, still humming." | none (`lamps`) |
| Reopen the East Drift | one-time, Act 2 | Strength 90, 7 min | 10 Iron Ingot | 60 Iron Ore, 10 Slag | Mine the Deep Seam | "The drift runs on past the tally marks, into rock no pick has touched. The ore here is warm." | none (`ore`) |
| Mine the Deep Seam | repeatable mining, Act 2 | Strength 80, 70 s | – | 25 Iron Ore, 2 Slag | – | – | none (`ore`) |

Web and Slime get uses as costs (the well rope, the Hunters' Horn), so Refine Scrap becomes the way to sell what is left over.

### Greenwood Forest and the Sacred Grove

**Now:** Forest: Hunt Goblins, Chop Wood, Forage for Reagents, Gather Moonberries, Map the Whispering Paths, the surge quest Moon Harvest. Grove: Burn Back the Blight, Hunt Thornlings, the Treant Guardian, Listen to the Root, and Purify the Grove, which the simulated player runs once. Neither has anything in Act 2.

**Gets:** the goblin camp, a healed grove that is worth tending, and one return quest each in Act 2.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Scatter the Goblin Camp | one-time, stage 2 | Strength 20, 3 min | 5 Potion | 800 Gold, 5 Fire Shard | Return the Stolen Tools, Trail the Goblins North | "The goblins run. They leave village tools, a child's shoe, and a pot that hums when it is empty." | none (`goblin`) |
| Trail the Goblins North | one-time, stage 3 | Speed 25, 5 min | – | 1 Tuning Fork, 1,500 Gold | Raid the Goblin Stores | "The trail ends at a ring of standing stones. A fork of grey metal is wedged in the tallest, and the goblins have been feeding it scraps." | none (`waystone`) |
| Raid the Goblin Stores | repeatable hunt, stage 3 | Strength 35, 50 s | – | 2 Fire Shard, 2 Ice Shard, 200 Gold | – | – | none (`goblin`) |
| Defeat Treant Guardian | party fight, stage 3 | Strength 40, Magic 40, Speed 25; 8 to 12 min | 12 Potion | as now | as now | as now | none |
| Purify the Grove | becomes one-time, stage 4 | Magic 50, 6 min | 40 Cure I | 60 Moonberry, 20 Ancient Bark | Tend the Grove | "The grey goes out of the nearest trees. It doesn't go far, but it goes." | none (`sapling`) |
| Tend the Grove | repeatable, stage 4 | Magic 40, 60 s | – | 15 Moonberry, 4 Ancient Bark, 5 Mana Leaf | – | – | none (`sapling`) |
| Hang the Storm Lanterns | one-time, Act 2, in the Forest | Speed 85, 6 min | 10 Storm Feather, 20 Log | 100 Moonberry, 40 Mana Leaf | – | "The lanterns turn with the wind, and the whispering paths hold still long enough to walk." | one small prop: a lantern on a pole |
| Graft the Root | one-time, Act 2, in the Grove | Vitality 90, 6 min | 40 Water I | 40 Ancient Bark, 60 Herb | – | "A green shoot on a grey stump. It leans, very slightly, toward the ruins." | none (`root`) |

Raid the Goblin Stores is the steady source of shards that Refine Lightning has lacked since the owner's playtest.

### Ancient Ruins and the Ancient Library

**Now:** the Magic hero's line: Ancient Inscriptions, Finding the Hearth, Read the Cracked Murals, Archive Sifting, Restore the Reading Room, and in Act 2 the index, the oath and the locked wing. Study Ancient Texts gives 100 Gold and is run once. The five hidden cadences appear without any hint.

**Gets:** the loose pages, which hint at the hidden cadences (roadmap item 8), and paid work for the Magic hero.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Sort the Loose Pages | one-time, stage 3 | Magic 30, 4 min | 15 Lost Parchment | 1,500 Gold, 10 Basic Gem | Read the Margin Notes | "Three pages belong to no book. One shows a figure outrunning a wave, one a figure standing in a rockfall, one a figure lifting a stone as big as a house." | none (`books`) |
| Read the Margin Notes | one-time, stage 4 | Magic 55, 6 min | 30 Lost Parchment | 10 Fire Shard, 10 Ice Shard, 2,000 Gold | – | "'Sixty to be called. A hundred to be taught. Both hands to hunt.' Nobody has written what it means." | none (`lectern`) |
| Study Ancient Texts | repeatable, changed | as now | – | 2 Lost Parchment, and the same gold per minute as Hunt Bats | – | – | none |

The pages give Archive Sifting something to feed. The margin notes are the numbers behind the hidden cadences: 60 in one stat for three of them, Magic 100 for the Scholar, Strength and Speed 100 for the Slayer.

### Sun-drenched Plains, Hidden Oasis and Tidal Caverns

**Now:** Plains: Hunt Sand-Sharks, Dig Out the Caravan, Locate the Hidden Oasis, Follow the Dry Riverbed, the surge quest Sandstorm Salvage. Oasis: Gather Luminous Algae, Hunt Oasis Guardians, Channel Oasis Waters. Caverns: Harvest Sea-Life, Deep Sea Scavenge, Chart the Drowned Stair. This is the leather stretch: three abilities cost 140 Leather, and Harvest Sea-Life gives 5 a run.

**Gets:** the caravan's ledger, which crosses all three places and ends in the first party job. Its quests and the new job give the leather that the stretch lacks.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Read the Caravan's Ledger | one-time, stage 4, Plains | Magic 45, 5 min | – | 15 Leather, 2,000 Gold | Walk the Ledger's Route | "Forty bells bought, none delivered. The last entry is a route, drawn in a hurry." | none (`crates`) |
| Walk the Ledger's Route | one-time, stage 4, Plains | Speed 55, 7 min | 10 Potion | 20 Leather, 10 Sun-baked Scale | Open the Sluice Gate | "The route ends at the sea caves. The carters weren't lost either. They were delivering." | none (`cairn`) |
| Wade the Shining Shallows | one-time, stage 4, Oasis | Vitality 45, 6 min | – | 20 Luminous Algae, 10 Oasis Scale | – | "The water glows where it is stirred. Something large moves off without hurry." | none (`algae`) |
| Open the Sluice Gate | party job, stage 4, Caverns | Strength 50, Speed 50, Vitality 45; 4 min | 10 Potion | 30 Leather, 30 Blue Coral | Net the Tide Pools | "One at the wheel, one on the line, one under the water. The gate lifts, and the pools behind it have not been fished in a lifetime." | one prop: a sluice wheel. One sound for party jobs |
| Net the Tide Pools | repeatable, stage 4, Caverns | Vitality 45, 60 s | – | 8 Leather, 5 Blue Coral | – | – | none (`tidepool`) |

### Act 2: Old Foundry, Stormspire, Drowned Belfry, Crystal Peaks, Mythril Sanctum

**Now:** the best-paced part of the game: 23 one-time quests and three party fights. It has no surge quest, though the ruling says each act brings some. Harvest Geodes gives an eighth of what Shatter the Crystals gives. Spirit has one slow source.

**Gets:** a surge quest in each new place, a party job, and a Spirit line in the Sanctum.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Wake the Great Bellows | party job, Foundry | Strength 85, Vitality 80, Magic 80; 5 min | 20 Slag | 1 Tuning Fork, 10 Iron Ingot | Slag Tap | "Three pairs of hands on a bellows built for thirty. It wheezes, catches, and the whole hall breathes out." | one prop: a bellows |
| Slag Tap | surge, Foundry | Strength 70, 60 s | – | 20 Slag, 2 Iron Ingot a charge | – | – | none (`crucible`) |
| Kite Swarm | surge, Stormspire | Speed 85, 60 s | – | 8 Storm Feather, 10 Ice Shard a charge | – | – | none (`stormkite`) |
| Low Tide | surge, Belfry | Vitality 85, 60 s | – | 6 Bell Bronze, 20 Blue Coral a charge | – | – | none (`bellcrab`) |
| Spirit Walk | repeatable, moved to the Sanctum's opening | Magic 60, as long as now | – | 8 Shadow I instead of 3 | Master the Void | – | none |
| Master the Void | one-time, moved to Act 2 | Spirit 100, 8 min | – | 1 Tuning Fork, 20 Shadow I | – | as now | none |
| Harvest Geodes | merged into Shatter the Crystals | – | – | – | – | – | – |

### Act 3: Void Rift, Quiet Fields, The Far Shore

**Now:** 25 one-time quests, but ten open at once and the last hour is one line. Three quests pay 65,000 Gold that buys nothing. Harvest Void Essence and Attune Void Crystals are run once.

**Gets:** shorter quests (the approved targets), the Rift's old quests one after another instead of all at once, a side line in each new place, and compound magic from the start.

| Quest | Kind | Stat and time | Costs | Gives | Opens | Story | Art and sound |
|---|---|---|---|---|---|---|---|
| Mend the Stopped Windmills | one-time, Quiet Fields | Strength 150, 6 min | 20 Iron Ingot, 3 Conduit | 1 Tuning Fork, 40 Hollow Ash | Grey Harvest | "The sails turn with no wind. Where their shadows pass, the grass is green for the length of a breath." | one prop: a small windmill |
| Grey Harvest | surge, Quiet Fields | Spirit 100, 60 s | – | 10 Hollow Ash, 4 Void Shard a charge | – | – | none (`hollow`) |
| Gather the Shore Sparks | repeatable, Far Shore | Spirit 150, 80 s | – | 1 Echo Glass, 1 Void Essence | – | – | none (`shoresparks`) |
| Read the Glass Tide | one-time, Far Shore | Magic 200, 6 min | 10 Echo Glass | 1 Tuning Fork, 20 Tempest | – | "Each wave leaves a line of script and takes it back. It is the page that was torn out." | none (`shoresparks`) |

Changes to what is there:

- **Compound Magic** is learned at the start of Act 3 and costs Hollow Ash instead of Echo Glass. Each batch also costs 1 Void Essence, which gives Harvest Void Essence steady work.
- **Sing Them Home, Anchor the Field Bells and Find the Lost Miners** give goods for the next quests instead of 65,000 Gold.
- **The last hour** opens Walk the Far Shore, Rebuild the Great Anvil and the two side quests together, so three heroes have work until the Aegis. Tune the Great Forge becomes an epilogue of 2 to 3 minutes.
- **Listen to the Storm, the Stone, the Tide and the Heart and the Void Sovereign** each give a stack of spells beside their keepsake.

### Uses for what is unused today

| Unused today | Use |
|---|---|
| Refine Scrap (Web, Slime) | Web and Slime are now costs; Refine Scrap sells the rest |
| Study Ancient Texts, Archive Sifting | The Magic hero's paid work; parchment for the loose pages |
| Purify the Grove | A one-time quest that opens Tend the Grove |
| Harvest Geodes | Merged into Shatter the Crystals |
| Spirit Walk, Master the Void | Act 2's Spirit line, with a fork at its end |
| Power the Forge | Unchanged. Under shared magic Fire I is an unworn stack, so it costs nobody a stat |
| Harvest Void Essence, Attune Void Crystals | Compound batches cost Void Essence; Shadow II costs Void Shards as now |
| Alchemy III | Gold has uses again: the Act 2 offers cost 30,000 Gold together, and Act 2 and 3 abilities are priced in gold |
| Cure I from Luminous Algae, Solar Essence | Algae from Wade the Shining Shallows; Solar Essence gives 50 Cure I (approved) |
| Magma, Tempest, Radiance and the other late spells | The only way past 210, and a choice of stat for each hero |
| Fire I from Basic Gems, Lightning I and Ice II from Ice Shards, gold from Sun-baked Scales | Left as second ways to the same thing; up to three unused recipes are allowed |

### All of it at a glance

| | Act 1 | Act 2 | Act 3 | Total |
|---|---|---|---|---|
| New one-time quests | 13 | 3 | 2 | 18 |
| Party jobs | 1 | 1 | – | 2 |
| Village offers | 3 | 3 | – | 6 |
| New repeatable quests | 4 | 1 | 1 | 6 |
| New surge quests | – | 3 | 1 | 4 |
| New art | a fork icon, a sluice wheel | a lantern, a bellows | a windmill | 5 small pieces |
| New sound | one for offers, one for party jobs | – | – | 2 |

Purify the Grove is counted as new because it changes from repeatable to one-time; Master the Void is moved, not new.

**What is optional:** all of it. The main path is the same chain of quests as today.

## New targets for every stage

The owner approved these on 2026-12-27. They replace the table in `docs/progression-design.md`. Stages follow the acts: stages 1 to 4 are Act 1 (stage 4 now runs to Rekindling the Spark), stage 5 is Act 2, stage 6 is Act 3. Every quest belongs to a stage; today 21 belong to none, among them Rekindling the Spark and Forge the Mythril Aegis.

### For each quest

Times are at the stats the quest requires. Costs and rewards are in hero-minutes.

| Stage | One-time quest | Boss | Repeatable run | Cost limit | Reward of a one-time quest |
|---|---|---|---|---|---|
| 1 | 5–45 s | – | 20–40 s | 4 | 1–2 |
| 2 | 1–4 min | – | 30–60 s | 10 | 2–4 |
| 3 | 3–8 min | 8–12 min, a party fight | 45–75 s | 20 | 3–8 |
| 4 | 5–10 min | 10–15 min | 45–75 s | 20 | 5–12 |
| 5 | 5–9 min | 10–12 min | 60–90 s | 15 | 3–10 |
| 6 | 5–9 min | 10–12 min | 60–90 s | 15 | 3–10 |

What changes, and why:

- **Stage 6, quest times:** 5 to 9 minutes instead of 10 to 15. Act 3's quests sit at 10 to 13 minutes at their required stats, so their base times come down by about a third. Today that is hidden, because the best hero does them far above the requirement, in 7.6 minutes on average. With shared magic and one adventure per hero, three heroes do them side by side, and with Tier II below the limit they do them near the requirement. In the trial the shorter times took 22 to 43 minutes off the game, so this change goes out together with the spell tiers (tasks 11 and 12).
- **Stage 5, quest times:** 5 to 9 minutes instead of 7 to 12. Act 2's quests already sit at 8 to 9 minutes, so nothing has to change; the range now says so.
- **Bosses in stages 5 and 6:** 12 minutes at most, instead of 15. They are party fights, which take all three heroes, so nothing else happens while one runs. Only the Void Sovereign, at 15 minutes, is over.
- **Costs:** 15 hero-minutes in stages 5 and 6, as the ruling of 2026-12-27 asks. The game has 13.3 and 10.6 at most. Stage 4 comes down from 30 to 20; it has 18.6 at most.
- **Rewards:** 3 to 10 in stages 5 and 6. The game has up to 8.3 and 6.8, except Heavy Training at 17.6, which comes down or is excused by name. A reward of nothing is allowed only when the quest opens a place, a cadence or a recipe at once.
- **The last quest** is an epilogue of 2 to 3 minutes and is outside the stage 6 range.
- **Stage 3's boss**, the Treant Guardian, becomes a party fight.
- Everything else in stages 1 to 4 keeps its numbers. They work.

### For each stage

Measured on the simulated run with pauses. "Now" is today's value. Waits, starts and the busiest hero's share are upper limits; quests, open quests and the weakest hero's stat are lower limits.

| Stage | Minutes | One-time quests | Longest time without one finishing | One-time quests open, typical | Starts by hand per 10 min | Busiest hero's share of quest time | Weakest hero's best stat at the end |
|---|---|---|---|---|---|---|---|
| 1 Village | 0–10 | 5 (now 5) | 4 min (now 6.5) | 2 (now 2) | 30 (now 29) | – | 10 |
| 2 Forest and mines | 10–25 | 4 or more (now 1) | 5 min (now 9.5) | 2 (now 2) | 25 (now 21) | – | 10 |
| 3 Library and grove | 25–80 | 10 or more (now 9) | 8 min (now 10.7) | 3 (now 2) | 25 (now 14) | 50% (now 81%) | 25 (now 10) |
| 4 Plains to the Sanctum | 80–155 | 12 or more (now 7) | 10 min (now 35.6) | 3 (now 4) | 30 (now 17) | 45% (now 53%) | 45 (now 10) |
| 5 Act 2 | 155–265 | 23 (now 23) | 10 min (now 10.0) | 3 (now 3) | 40 (now 83) | 45% (now 69%) | 100 (now 114) |
| 6 Act 3 | 265–400 or so | 25 (now 25) | 10 min (now 13.4) | 3 (now 2) | 40 (now 100) | 45% (now 61%) | 150 (now 210) |

The speed limits for the fastest hero stay: 2×, 2×, 3×, 5×, 6× and 8×.

### New measures for the whole game

"Trial" is the simulated run with shared magic, a spreading player and one adventure per hero, before any new content.

| Measure | Today | Trial | Target |
|---|---|---|---|
| Ten minutes asleep moves a quest by | 1 second | – | 10 minutes |
| Busiest hero's share of one-time quest time | 65% | 41% | 45% at most |
| Minute by which every hero has a stat of 25 | 206 | 26 | 30 |
| Minutes with three or more one-time quests open, in each stage after the first | – | 0%, 10%, 28%, 57%, 28% | 60% or more |
| Minutes with fewer than two one-time quests open | 25% (49% in the last hour) | 32% (82%) | 15% at most (20%) |
| Longest stretch in which no hero's stat rises | 40 min | – | 20 min |
| Gold unspent at the end | 71% | 84% | 25% at most |
| Largest share of hero time on one repeatable quest | 12.5% (Hunt Bats) | 12.2% | 8% at most |
| Repeatable quests run fewer than ten times; recipes never used | 15 of 34; 8 of 39 | – | 0; 3 at most |
| Restarts by hand of the same task | 471 | 862 | 50 at most |
| Spells worn at the end, of 19 | 14 | 5 | 8 or more |
| Most new things in one minute, after stage 1 | 5 (minute 154) | – | 4 |
| Most quests opening in ten minutes, after stage 1 | 10 (minute 260) | – | 6 |
| Length for both player styles | 394 and 443 min | 377 and 380 (369 and 360 with tasks 11 and 12) | 6 to 8 hours, no wait over 15 |

The existing checks stay: 6 to 8 hours, no wait over 15 minutes, one-time tasks 25% to 40% of hero time, no endless loop, no stat used before it opens.

## Tasks

Roles: **SE** systems engineer, **WQ** world and QA engineer, **AD** art director, **SM** sound manager. Each batch can be released by itself, and so can each task in it, in the order given. A content task that moves the pacing baseline says so in its commit. "Decision" refers to the list at the end.

### Batch 1: measures (now, on `feature/pace-measures`)

No change to the game. My trial code and scripts for all three are in `.local/progression` and have been handed to the systems engineer.

**1. Pace measures in the balance report.** SE.
Files: `Mythril.Headless/Simulation/PartyRun.cs`, `PartySimulator*.cs`, `BalanceReport.cs`, `Mythril.Tests/PacingBaseline.cs`, `pacing_baseline.json`, a new `Mythril.Tests/PaceMeasureTests.cs`.
Done when: the report prints the measures of the tables above and their values match the "today" columns; each is stored in the baseline; a test fails when one gets worse.
Needs: nothing.

**2. A second simulated player, "quests first".** SE.
It starts any ready one-time quest before it buys anything.
Files: `PartySimulator.cs`, `PartySimulator_Work.cs`, `Mythril.Tests/PartySimulatorTests.cs`.
Done when: both styles finish the game and the report shows both. The second style's length (443 minutes) and longest wait (23) are recorded, not yet limited.
Needs: 1.

**3. A simulated player who spreads cadences.** SE.
The heroes take turns picking the cadence that adds most to what they carry. When a quest needs two stats and no hero can raise both, the plan falls back to one all-round hero. A quest's stat gate is planned for the hero who can pass it soonest, not always the first.
Files: `PartySimulator_Equipment.cs`, `PartySimulator_Party.cs`, `PartySimulator_Work.cs`.
Done when: both ways of equipping finish today's game; the report shows each hero's share of quest time; the baseline keeps today's way until shared magic lands.
Needs: 1.

### Batch 2: rules

**4. Shared magic.** SE, with WQ for the junction screen.
Files: `Mythril.Data/GameStateStore_Reducer.cs` (`JunctionMagicAction`), `JunctionManager.cs` (`GetSpellOwner`, `GetPredictedLoss`, `JunctionMagic`), the components that show a predicted loss, `PartySimulator_Equipment.cs`, `PartySimulator_Party.cs`, `Mythril.Tests/ExclusiveSpellTests.cs`, `JunctionOverhaulTests.cs`, `JunctionPreviewTests.cs`, `pacing_baseline.json`.
Done when: two heroes can wear the same spell; a hero can't have one spell on two stats; junctions in old saves stay; with the spreading player both styles end in 6 to 8 hours (372 and 362 minutes in my trial); the busiest hero's share is 45% or less.
Needs: 3. The ruling is made.

**5. A payment protects every hero.** SE, with WQ for the card.
Files: `Mythril.Data/ResourceManager_Quests.cs` (`StartQuest`, `SpendsSpellsOf`), `ResourceManager_Party.cs`, `ResourceManager_Logistics.cs` (`ReevaluateActiveQuests`), `Mythril.Blazor/World/QuestDetails.razor`, `WorldScreen_Text.razor.cs`, `Mythril.Tests/SpellSpendingTests.cs`.
Done when: one hero pays with a spell that another wears, and the other hero's running quest keeps its time and finishes, also after their junctions are next checked; a repeating quest that can't start again stops with a message; the card names each hero the payment weakens, with the stat before and after.
Needs: 4.

**6. One adventure per hero.** SE, with WQ for the text.
Files: `Mythril.Data/ResourceManager_Quests.cs`, `ResourceManager_Logistics.cs`, `Mythril.Blazor/World/QuestDetails.razor`, `WorldScreen_Text.razor.cs`, `PartySimulator_Work.cs`, `pacing_baseline.json`.
Done when: a hero on a one-time quest or party quest can't start another, and the card says why; the same hero can start repeating work in a free slot; a save with two adventures running on one hero loads and both finish; both styles end in 6 to 8 hours (377 and 380 in my trial).
Needs: 4.

**7. What the new content needs from the format.** SE.
A quest can wait for an ability. A finished quest can carry an effect for the whole party (mining and gathering bonus, hunt and study speed, workshop speed, travel). Gathering and library quests get a `kind`.
Files: `Mythril.Data/ContentLoader.cs`, `ContentGraphModels.cs`, `QuestUnlocks.cs`, `TaskBonusService.cs`, `TravelService.cs`, `docs/content-format.md`, `Mythril.Tests/ContentGraphTests.cs`, `TaskBonusTests.cs`.
Done when: tests with sandbox content show a quest hidden until an ability is learned, and each party-wide effect working for all three heroes; today's content plays as before.
Needs: decision 2 for the party-wide effects.

**8. Play the time that was missed.** SE.
Files: a new `Mythril.Data/AwayProgress.cs`, `Mythril.Blazor/ViewModels/DashboardViewModel.cs` (the loop's one-second limit), `Mythril.Blazor/Services/PersistenceService.cs` (`LoadAsync`), new `Mythril.Tests/AwayProgressTests.cs` and `Mythril.E2E/AwayTests.cs`.
Done when: a hero repeating a 30-second quest for ten missed minutes gets 20 runs of rewards; stack limits and costs hold; a one-time quest finishes once and its hero waits; repeating work stops after one hour; missed time is played in steps from event to event, not tick by tick; a browser test sleeps ten minutes and finds the quest ten minutes further; old saves load.
Needs: nothing.

**9. The "while you were away" card.** WQ, with AD for its look and SM for its sound.
Files: a new `Mythril.Blazor/World/AwayCard.razor`, `WorldScreen.razor`, `WorldScreen.razor.cs`. It should match the map's own notifications.
Done when: after a minute or more away the card shows the time worked, tasks finished and goods gathered, and closes with one tap; it has a `data-testid`; a browser test covers it.
Needs: 8.

**10. The workshop keeps going.** SE, with WQ for the hero panel.
Files: `Mythril.Data/ResourceManager_Logistics.cs`, `ResourceManager_Quests.cs`, `Mythril.Blazor/World/HeroPanel.razor`, `HeroPanel.razor.cs`.
Done when: a recipe started in any slot by a hero without AutoQuest repeats until its input is gone or the stack is full, waits, and starts again when it can; the player can stop it; restarts by hand in the simulator are 50 or fewer.
Needs: nothing.

### Batch 3: targets and spells

**11. The approved targets.** SE.
Files: `Mythril.Tests/ProgressionTargetTests.cs`, `docs/progression-design.md` (its table is replaced by the two in this document), `content_graph.json` (Act 3 base times, the Void Sovereign, Tune the Great Forge, the 21 quests without a stage).
Done when: all quests are in a stage; Act 3 quests take 5 to 9 minutes at their required stats, party fights 12 at most, the last quest 2 to 3; the cost and reward checks cover stages 5 and 6; both styles end in 6 to 8 hours.
Needs: 6. Released together with 12: in the trial the shorter quests alone end the game at 338 minutes, under 6 hours.

**12. Spell tiers.** SE, with WQ for the note to players.
Files: `content_graph.json` (the eight Tier II spells, Magma, Tempest, Radiance, Compound Magic and its three recipes), `Mythril.Tests/OldSaveTests.cs`, the pace note that `Mythril.E2E/PaceNoteTests.cs` covers.
Done when: no Tier II spell takes a stat past 210; each compound spell gives 255 in two stats; Compound Magic can be learned at the start of Act 3 and each batch costs 1 Void Essence; no Act 3 requirement before it is above 210; a player with an older save sees a short note once; in the simulated run the three heroes differ at the end.
Needs: 4, decision 1.

**13. Solar Essence as a treasure.** SE.
Files: `content_graph.json` (the Refine Life recipe), `Mythril.Headless/Simulation/Economy.cs` (`FindActivitiesThatRunDry`), `BalanceReport.cs`, `Mythril.Tests/PartySimulatorTests.cs`, `docs/game_design_roadmap.md` (item 7).
Done when: one Solar Essence gives 50 Cure I; the report lists it as a treasure and no longer says that Refine Life runs dry, and still does for any material a repeatable task needs and can't get.
Needs: nothing.

### Batch 4: content, one place at a time

For every task here: SE writes the quests and numbers in `content_graph.json` and fits them to the stage targets; WQ writes the `story` lines, the scene entries in `wwwroot/assets/world/manifest.json` and a browser test; AD and SM deliver what the tables in "What each place gets" list. Every task is done when its quests exist as listed, the content tests pass, nothing new opens before the first junction, no main quest needs the new ones, and both player styles end in 6 to 8 hours. The extra checks are named with each task. All need 4, 6 and 7.

**14. The village and the Tuning Forks.** Also AD (fork icon), SM (offer sound).
The item, the two errands and the six offers.
Done when, as well: an offer bought with a fork changes what every hero brings or how fast they work, and a test shows it; the two Act 1 forks can pay for any two of the three Act 1 offers.
Needs: decision 2. The forks themselves arrive with tasks 15, 16, 19 and 20.

**15. Forgotten Mines.**
The east drift line, Clear the Deep Nests, and in Act 2 Reopen the East Drift and Mine the Deep Seam.
Done when, as well: Hunt Bats takes 8% of hero time or less; in stage 2 a one-time quest finishes at least every 5 minutes.

**16. Greenwood Forest and the Sacred Grove.**
The goblin camp line, Raid the Goblin Stores, the Treant Guardian as a party fight, Purify the Grove and Tend the Grove, and in Act 2 Hang the Storm Lanterns and Graft the Root. Also AD (a lantern).
Done when, as well: the simulated party beats the Treant between minutes 65 and 85 with three heroes on three stats; a save that already beat it keeps the win; Refine Lightning is used ten times or more.

**17. Ancient Ruins and the Ancient Library.**
The loose pages, the margin notes, and Study Ancient Texts as paid work.
Done when, as well: Study Ancient Texts and Archive Sifting are each run ten times or more.

**18. Sun-drenched Plains, Hidden Oasis and Tidal Caverns.**
The ledger line, Wade the Shining Shallows, the party job Open the Sluice Gate, Net the Tide Pools. Also AD (a sluice wheel), SM (party job sound).
Done when, as well: in stage 4 a one-time quest finishes at least every 10 minutes (35.6 today) and no repeatable quest takes more than 35% of any half hour (69% today); a browser test plays the party job.

**19. The Act 2 places.**
Wake the Great Bellows, the three surge quests, Spirit Walk and Master the Void in Act 2, Harvest Geodes merged. Also AD (a bellows).
Done when, as well: every act has a surge quest and nothing needs one; no minute after stage 1 brings more than 4 new things.

**20. The Act 3 places.**
Mend the Stopped Windmills, Grey Harvest, Gather the Shore Sparks, Read the Glass Tide; goods instead of gold for three quests; spells beside the keepsakes; the Rift's old quests one after another; the last hour with three lines side by side. Also AD (a windmill).
Done when, as well: no ten minutes open more than 6 quests; in the last 60 minutes fewer than two quests are open for at most 20% of the time; no wait is over 10 minutes; the story order in `docs/story-and-content.md` still holds.
Needs, as well: 11, 12.

**21. A price list for gold.** SE.
After the places are in: gold prices for Act 2 and Act 3 abilities and the Act 2 offers, set once, so that gold stays worth earning. The new jobs add no gold income beyond what Hunt Bats pays.
Files: `content_graph.json`, `pacing_baseline.json`.
Done when: both player styles end with 25% of their gold or less unspent; Alchemy III is used; no wait over 15 minutes.
Needs: 14 to 20.

### Batch 5: clearer goals and the ending

**22. A goals list, "where do I get this" and time left.** WQ, with AD for icons.
Files: `Mythril.Blazor/World/JournalPanel.razor`, `QuestDetails.razor`, `HeroPanel.razor`, `WorldScreen_Text.razor.cs`, a new lookup in `Mythril.Data` for what gives an item.
Done when: the journal lists every open one-time quest with its place and what is missing; tapping a missing item names a quest or recipe that gives it and where; a running task shows its time left; all have a `data-testid` and a browser test on desktop and phone.
Needs: nothing.

**23. Unknown abilities show as "???".** WQ.
Files: `Mythril.Blazor/Components/AbilityUnlockCard.razor`, `CadenceDragExpander.razor`, `Mythril.Data/ResourceManager_Discovery.cs`.
Done when: an ability whose price includes an undiscovered item shows as "???"; a fresh game at minute 3 shows 8 readable abilities or fewer; a test covers it.
Needs: nothing.

**24. The end screen.** WQ, with AD for the picture and SM for the music.
Files: `Mythril.Blazor/ViewModels/StoryTeller.cs`, a new `Mythril.Blazor/World/EndCard.razor`, `MenuPanel.razor`.
Done when: after Tune the Great Forge a screen stays until closed and shows play time, the three heroes in their outfits with their stats, and the quests done; it can be opened again from the menu; a browser test covers it.
Needs: nothing.

**25. Sounds that carry the pace.** SM.
One short sound each for: a one-time quest finished, something new opened, the away card, the ending.
Done when: each plays once per event, never on every tick, and follows the mute setting.
Needs: 9 and 24 for their two sounds.

**26. Encore fights.** SE for rules and numbers, WQ, AD and SM for the rest.
Files: `content_graph.json`, `Mythril.Tests/ProgressionTargetTests.cs` (the length is measured to Tune the Great Forge as before).
Done when: three optional party fights open after the ending; each needs 255 in a different pair of stats on each hero, which the simulated party doesn't have when it finishes the story; they give no power and nothing needs them.
Needs: 12, 24.

## Trials

Throwaway changes to a copy of the simulator, the rules and the content. None is committed. All with 10-second pauses unless noted.

### Before the rulings

| Trial | Whole game | What it showed |
|---|---|---|
| Today | 394.0 min (361.8 without pauses) | Longest wait 12.4 min |
| One adventure per hero | 426.7 min (394 without pauses) | 8% longer. The simulated player still gave one hero everything, so the busiest hero still did 60% |
| A player who starts ready quests before buying | 443.1 min (380.1 without pauses) | Act 1 ends earlier, at minute 140 instead of 154, but Magic Pocket II comes at 148 instead of 124 and Synthesis I at 238 instead of 207. Longest wait 23.0 min |
| Both together | 477.1 min | Still under 8 hours, with no room left |
| Leather prices cut to 20, 15 and 30 | 424.8 min | Longer, not shorter: the order of purchases changed. This is the noise |
| Potions sell for 250 gold instead of 800, later Alchemy recipes scaled to match | 405.0 min | Gold at the end rose to between 570,000 and 690,000, and Hunt Bats to 20–24% of hero time. Spare gold comes from heroes with nothing to do, not from the price of potions |
| The same, with lower late gold prices | 406.5 min | Longest wait 15.9 min |

### Shared magic

The table is in "Shared magic, worked out". How the trial was made:

- **The rule:** in a copy of `Mythril.Data`, a junction no longer removes the same spell from other heroes, only from the same hero's other stats.
- **The player:** the simulator's copy lets every hero choose from all spells, lets a party plan use one spell for several heroes, plans a stat gate for the hero who can pass it soonest, and spreads cadences by turns.
- **Tier II below the limit:** Tier II spells give 170 to 200 at a full stack, and the three compound spells 245 in two stats each.
- **Shorter Act 3 quests:** the base times of Act 3's 18 one-time quests cut by 32%, the Void Sovereign to 60 minutes of base time, Hold the Breach to 36 and Tune the Great Forge to 17.5.

| Trial, all with shared magic, a spreading player and one adventure per hero | Whole game | Longest wait |
|---|---|---|
| Shorter Act 3 quests | 337.8 min | 8.3 min |
| Shorter Act 3 quests and Tier II below the limit | 369.0 min | 10.8 min |
| The same, quests first | 359.7 min | 9.7 min |

Not tried: time away, the Treant Guardian as a party fight, Solar Essence at 50 Cure I, and all of the new content. A spreading player without shared magic did not finish in the time I gave it, so that column is missing.

What I take from all of them: one run of one player can't judge a change of less than about 40 minutes, so the tests need two player styles. Shared magic does more for "one hero plays the game" than any other change, and it leaves the heroes short of things to do, which is the case for the new content. Spare gold comes from spare heroes.

## Decisions for the owner

The eight decisions of the first version are approved and recorded in `docs/design-decisions.md`. These are new.

| # | Question | Recommendation | What changes for the player |
|---|---|---|---|
| 1 | With shared magic, five spells take all three heroes to 255 in everything by the end of Act 2. Should Tier II spells stop at 210, with the three compound spells as the only way to 255, each the best at two stats? | Yes | Act 3 has growth again, and at the end each hero is at 255 in the three stats the player chose. Heroes in older saves drop from 255 to 210 until they make compound spells; a note explains it once. Without it, the approved rules end the simulated game at about 338 minutes, under 6 hours |
| 2 | Should finished quests be able to improve the whole party for good, as the six Tuning Fork offers do (more from mining, faster hunts and so on)? These aren't stats, but they are permanent | Yes | Side lines end in a choice that lasts. The player has all six by the end; the choice is which come first |
| 3 | Act 3 asks five times for 60 of a Tier II spell that the whole party now wears. Keep these as sacrifices, or move them to spells nobody wears? | Keep them, show on the card who is weakened, and never ask for the same stat twice in a row | Five times in Act 3 the whole party gets weaker for a while, on purpose, and one refill restores all three |
| 4 | Is the size right? 18 one-time quests, 2 party jobs, 6 village offers, 6 repeatable and 4 surge quests, all optional, with five small pieces of new art | Yes, one place at a time | Three heroes have three things to do through Acts 1 and 2, and old places are worth going back to |

## What I am least sure of

- **The length with the new content.** The rules alone give 360 to 369 minutes when all that I could try are in, and 338 if Tier II spells keep their strength. The content is optional, but its rewards speed the main path up and its quests slow the simulated player down. Only building it place by place and measuring each time will tell.
- **Whether three heroes still feel different late.** Cadences, the order of the J- abilities and the compound spells should do it. The trial shows different heroes at the end, but only in the last 40 minutes.
- **Gold.** Shared magic doubles what is left over. I rely on new work for idle heroes and on one price list at the end, and I have not tried either.
- **The simulator's noise.** One run moves by 30 to 50 minutes when the order of purchases changes.
- **Real phones.** I tested sleep with a fake clock in desktop Chromium, not on a device.
- **What a person does.** The simulated players buy or quest by a fixed rule. A person who leaves heroes idle gets less gold and a longer game.

## Sources

- Eric Guan, "Idle Game Design Principles": https://ericguan.substack.com/p/idle-game-design-principles
- Anthony Pecorella, "The Math of Idle Games, Part I": https://gamedeveloper.com/design/the-math-of-idle-games-part-i
- Melvor Idle, patch notes for v0.16.2 (time away counted up to 12 hours): https://wiki.melvoridle.com/w/V0.16.2
- Final Fantasy V, the job system: https://en.wikipedia.org/wiki/Final_Fantasy_V and https://finalfantasy.fandom.com/wiki/Job_system and https://www.rpgsite.net/feature/11941-final-fantasy-v-job-guide-best-jobs-to-master-unlocks-and-skills
- Final Fantasy VIII, criticism of junctions: https://www.rpgfan.com/review/final-fantasy-viii/ and https://medium.com/super-jump/a-reappraisal-of-final-fantasy-viii-ecd0257c2d1e
