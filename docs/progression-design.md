# Progression redesign

Status: approved by the owner on 2026-12-26. All three steps are built. The game waits for the owner's playthrough.

## What is built

The formula, the research and workshop steps, both timing rules and all six stages. The new quests are in [story-and-content.md](story-and-content.md). Every quest meets the target time of its stage. So does every cost and reward.

| | Before | Built | Goal |
|---|---|---|---|
| Whole game, no pauses | 79 min | 362 min | |
| Whole game, with pauses | 118 min | 394 min (6.6 hours) | 6 to 8 hours |
| Stages 1 to 4, with pauses | | 154 min | |
| Longest wait | | 14 min | 15 min |
| Time on one-time tasks | 15% (no pauses) | 27% | 25% to 40% |

With pauses, Strength opens at about minute 10, Magic at 24, Speed at 57, Vitality at 99 and Spirit at 142. No task uses a stat before it opens, except that everything before minute 10 uses Strength.

Players whose save is from before the change see a short note about it once.

Three things differ from the proposal below:

- **Costs have a limit but no minimum.** Many quests cost nothing on purpose, so a minimum made no sense.
- **Purify the Grove** now gives 2 Ancient Bark and 30 Moonberries instead of 10 Ancient Bark. That closes the Cure I loop.
- **The five Synthesis I recipes** make 2 Tier II spells instead of 1. A full stack of Earth I already gives 130 Strength, so the first 65 Fire II added nothing, and the Mythril Aegis came after a wait of more than 20 minutes.

The rest of this document is the proposal as approved, so its tables and minutes describe the old game or the trial, not the game as it is. Its trial figures also included new costs and times for stages 5 and 6.

**In short:** make stats speed work up steadily instead of explosively, open the five stats one at a time over the game, and never use a stat before the player can raise it. In a trial with today's 48 quests, this turned a 79-minute game into one of about 7 hours. The trial also shows that the second half needs more content, not just slower content.

All times come from the corrected simulator: three heroes, played without mistakes. "With pauses" adds 10 seconds of thinking before each new choice, which is closer to a person.

## Decisions for the owner

| # | Question | Recommendation |
|---|---|---|
| 1 | Which stat formula? | Steady growth (C below): twice as fast at 45, eight times at 255 |
| 2 | Should research and workshop time drop in steps at 30, 75, 140 and 210? | Yes. This is roadmap item 4 and your own playtest note |
| 3 | May stat requirements and the order of quests change? Most requirements go up, but Spirit Walk loses its requirement and Deep Sea Scavenge swaps Vitality for Speed | Yes. The new order can't work otherwise |
| 4 | What does "6 to 8 hours" measure? | The simulator with 10-second pauses, then confirmed by your own playthrough |
| 5 | What happens to existing players? | They keep everything. No reset |
| 6 | When a quest uses up spells that a hero has equipped, should its time be set before or after they are spent? | Before. Today the hero turns weak first and does the whole quest slowly |
| 7 | Should auto-quest repeats stop costing time? | Yes. Your rule says the delay is only visual, but each repeat loses about 2.5 seconds |

## What is wrong today

A perfect run takes 79 minutes, or 118 with pauses.

**Tasks use stats that can't be raised yet.** 17 of the 48 quests are first finished before their stat can go up. So are 13 pieces of research.

| Stat | First raised (minute) | Quests finished before that | Examples |
|---|---|---|---|
| Strength | 12 | 4 | Hunt Goblins, Chop Wood |
| Magic | 20 | 3 | Recover the Ancient Tome |
| Speed | 27 | 2 | Hunt Bats |
| Vitality | 55 | 8 | Prologue, Hunt Spiders, Finding the Hearth |
| Spirit | 62 | 0 | |

**Power explodes.** Every 10 points cut the remaining time by a quarter, so late spells are worth hundreds of times more than early ones.

| Minute | 12 | 27 | 38 | 50 | 59 | 70 | 79 |
|---|---|---|---|---|---|---|---|
| Fastest hero works at | 2× | 2× | 6× | 24× | 75× | 315× | 458× |

**Long quests vanish.** At the stats they require, the one-hour final boss takes 27 seconds and the 30-minute Mythril Aegis takes 7.

**Too little time goes to objectives.** One-time quests and research take 15% of the heroes' time. The rule is about a third.

## The stat formula

All three options keep your rules: they multiply, never reach zero, and stop at 255. Levels, equipment and prestige stay out.

- **A, today:** every 10 points cut the time by a quarter.
- **B, slow doubling:** every 80 points double the speed.
- **C, steady growth:** every 35 points add another 100% of normal speed. Time = base time × 35 ÷ (stat + 25).

| Stat | 10 | 25 | 45 | 80 | 180 | 255 |
|---|---|---|---|---|---|---|
| A | 1× | 1.5× | 2.7× | 7.5× | 133× | 1,150× |
| B | 1× | 1.1× | 1.4× | 1.8× | 4.4× | 8.3× |
| **C** | 1× | 1.4× | 2× | 3× | 5.9× | 8× |

The same quests, at the stats they require today:

| Quest | Base time | Stat | A | B | C |
|---|---|---|---|---|---|
| Defeat Treant Guardian | 10 min | Strength 25 | 6m 29s | 8m 47s | 7m 00s |
| Ascetic Meditation | 10 min | Magic 50 | 3m 09s | 7m 04s | 4m 40s |
| Attune Void Crystals | 3 min | Magic 150 | 3s | 53s | 36s |
| Forge the Mythril Aegis | 30 min | Magic 200 | 7s | 5m 47s | 4m 40s |
| Defeat the Void Sovereign | 60 min | Vitality 180 | 27s | 13m 45s | 10m 14s |

Today's content, with nothing but the formula changed:

| | A | B | C |
|---|---|---|---|
| Whole game | 79 min | 140 min | 129 min |
| Fastest hero at the end | 458× | 8× | 8× |
| Longest wait for something new | 3 min | 9 min | 9 min |

**Recommendation: C.** The first spells are clearly felt, which B fails at: 15 points make a hero 43% faster instead of 14%. Late spells still help without erasing quests. Each extra point is worth a little less than the last, so spreading spells over three heroes beats building one super-hero.

The formula alone isn't enough: today's content still ends after about two hours.

### Steps for research and the workshop

| Stat reaches | 30 | 75 | 140 | 210 |
|---|---|---|---|---|
| Time saved | 20% | 40% | 60% | 75% |

These tasks take 15 to 30 seconds, so a smooth change barely shows. Steps give the player clear targets. Quests keep the smooth formula. With steps, today's content takes 143 minutes instead of 129. Roadmap item 4 also proposes quests that use several stats; those can wait for Phase 5.

## The order things open

One stat opens per stage. Times are from the trial run, with pauses.

| Stage | Minutes | Stat that opens | Cadences | Main spells | Places | Stats needed |
|---|---|---|---|---|---|---|
| 1. Village | 0–11 | Strength (11) | Recruit, Apprentice, Student | Fire I | Village, Mines, Greenwood | none |
| 2. Forest and mines | 11–33 | Magic (27) | Arcanist | Ice I | Ancient Ruins | 20–25 |
| 3. Library and grove | 33–81 | Speed (64) | Tide-Caller | Lightning I | Library, Sacred Grove | 20–40 |
| 4. Plains and water | 81–134 | Vitality (101) | Sentinel, Geologist | Water I | Plains, Tidal Caverns, Oasis | 25–60 |
| 5. Peaks | 134–214 | none, all four grow | Mythril Weaver, Scholar, Slayer | Cure I, Earth I, Haste I | Crystal Peaks | 60–110 |
| 6. Sanctum and rift | 214–448 | Spirit (253) | none yet | Shadow I, then all Tier II | Sanctum, Void Rift | 25–200 |

- **Before the first junction (about 10 minutes)** no stat can be raised at all. Those quests use only Strength, the first stat to open, and have no requirement. This is also where the first wall falls: the Ancient Tome needs Strength 25.
- **Vitality comes much earlier in the unlock order**, through a new J-Vit ability on Tide-Caller. Today it waits for the Mythril Weaver.
- **Most Tier I spells become weaker.** For example, a full stack of Cure I gives 140 Vitality instead of 200. Fire I, the first spell, gets slightly stronger. Tier II keeps today's strength and only arrives in the last stage.
- **Learning to raise a stat** never depends on that same stat. J-Magic, for example, is researched with Strength.
- **The magic limit** grows from 30 to 60 around minute 50 and to 100 around minute 120.

### What the trial showed

The trial kept today's 48 quests, but changed their order, stats, times and costs as described here.

| | Today | Trial, no pauses | Trial, with pauses |
|---|---|---|---|
| Whole game | 79 min | 7h 04m | 7h 28m |
| Fastest hero, minute 60 / end | 75× / 458× | 3× / 8× | 2× / 8× |
| Waits over 15 minutes | 0 | 4 | 5 |
| Longest wait | 3 min | 33 min | 31 min |
| Time on one-time tasks | 15% | 13% | 13% |

As a check, the same trial content on today's formula, without pauses, ended at 5h 44m with one 70-minute wait, and the last spells made heroes over 1,000 times faster.

Four things are still unsolved:

1. **The last stage is too thin.** The three longest waits come after minute 360: two while gathering for research and requirements, and one during the 28-minute final boss. New Phase 5 content has to fill the first two. The boss is capped at 15 minutes in the targets below.
2. **Two earlier waits just pass the limit**, at minutes 65 and 134. Small cost changes should fix these.
3. **One-time tasks need to reach a third of the time.** In a game this long, that means about 4.5 more hero-hours of them, for example 45 quests of 6 minutes, in place of repeated gathering.
4. **The trial broke the new stat rule in a few places.** Two quests (Ancient Tome and Forage for Reagents) and four pieces of research used Magic before it could be raised, and J-Spirit was researched with Spirit. The real version moves these to Strength or another open stat. The Cure I loop was also still in place.

One quest also misbehaved. The Mythril Construct took 71 minutes instead of the planned 20, because the hero paid 400 equipped spells and then fought without them. That is decision 6.

## Target ranges

Each quest gets a stage and a target time **at the stats it requires**. The base time is calculated from that, so nobody picks it by hand. Costs and rewards are counted in **hero-minutes**: how long one hero at that stage needs to gather them.

| Stage | One-time quest | Boss | Repeatable run | Cost limit | Reward of a one-time quest |
|---|---|---|---|---|---|
| 1 | 5–45 s | – | 20–40 s | 4 | 1–2 |
| 2 | 1–4 min | – | 30–60 s | 10 | 2–4 |
| 3 | 3–8 min | 8–12 min, a party fight | 45–75 s | 20 | 3–8 |
| 4 | 5–10 min | 10–15 min | 45–75 s | 20 | 5–12 |
| 5 | 5–9 min | 10–12 min | 60–90 s | 15 | 3–10 |
| 6 | 5–9 min | 10–12 min | 60–90 s | 15 | 3–10 |

The owner approved these on 2026-12-27, as part of [progression-review.md](progression-review.md), which gives the reasons. Stages 1 to 4 are Act 1, stage 5 is Act 2 and stage 6 is Act 3. Every quest belongs to a stage. The last quest, Tune the Great Forge, is an epilogue of 2 to 3 minutes outside the ranges. Every one-time quest should also open something: a place, a cadence, a recipe or another quest.

### Pace of each stage

Measured on the simulated run with pauses. "Now" is the game before the review. Waits, starts and the busiest hero's share are upper limits; the rest are lower limits.

| Stage | Minutes | One-time quests | Longest time without one finishing | One-time quests open, typical | Starts by hand per 10 min | Busiest hero's share of quest time | Weakest hero's best stat at the end |
|---|---|---|---|---|---|---|---|
| 1 Village | 0–10 | 5 (now 5) | 4 min (now 6.5) | 2 (now 2) | 30 (now 29) | – | 10 |
| 2 Forest and mines | 10–25 | 4 or more (now 1) | 5 min (now 9.5) | 2 (now 2) | 25 (now 21) | – | 10 |
| 3 Library and grove | 25–80 | 10 or more (now 9) | 8 min (now 10.7) | 3 (now 2) | 25 (now 14) | 50% (now 81%) | 25 (now 10) |
| 4 Plains to the Sanctum | 80–155 | 12 or more (now 7) | 10 min (now 35.6) | 3 (now 4) | 30 (now 17) | 45% (now 53%) | 45 (now 10) |
| 5 Act 2 | 155–265 | 23 (now 23) | 10 min (now 10.0) | 3 (now 3) | 40 (now 83) | 45% (now 69%) | 100 (now 114) |
| 6 Act 3 | 265–400 or so | 25 (now 25) | 10 min (now 13.4) | 3 (now 2) | 40 (now 100) | 45% (now 61%) | 150 (now 210) |

### How tests enforce this

Each test names the quest or ability at fault.

1. No quest or research uses a stat before the simulated player can raise it. Stage 1 is the only exception, and may use only Strength.
2. Every quest's time at its required stats, cost and reward fall inside its stage's range.
3. No wait is longer than 15 minutes, with pauses.
4. The whole game takes 6 to 8 hours, with pauses, for a player who buys first and for one who does quests first.
5. The fastest hero stays under a limit for each stage: 2×, 2×, 3×, 5×, 6× and 8×.
6. One-time tasks take 25% to 40% of the heroes' time.
7. No loop produces unlimited goods. The simulator already finds the Cure I and Ancient Bark loop, which has to be fixed in the content.

Tests 3 and 6 can only pass once the Phase 5 content exists. Until then they record today's value and fail if it gets worse.

## Existing saves

- Saves keep loading. Stats are worked out from equipped spells each time, so the new formula applies at once. A task already running keeps its old time.
- Players keep their items, finished quests, cadences and abilities, even when these now come later.
- Late-game players will notice slower heroes and weaker Tier I spells. A short in-game note should explain why.
- A hero may no longer meet the requirement of a repeating quest. It should stop with a message and lose nothing.
- Advanced players will move through the new early stages quickly. The new Phase 5 content is where they catch up with the new pace.
- Quests and abilities keep their names, because saves refer to them by name.

## If you approve

1. Formula, steps, and decisions 6 and 7, with their tests.
2. The new order, stats and requirements for stages 1 to 4, for you to play.
3. Stages 5 and 6, together with the new Phase 5 content.

Steps 1 and 2 should go live together. The formula on its own would slow players down without fixing the order.
