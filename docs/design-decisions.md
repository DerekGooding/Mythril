# Design decisions

The owner's rulings on game design. Newer entries win over older ones.

---
## [2026-12-27] Auto-quest is earned

- **AutoQuest**: It doesn't cover all of a hero's slots by itself. Repeating quests in more slots takes a cadence ability that the player has unlocked.

---
## [2026-12-27] New panels and the full map

The owner approved both mock-ups.

- **Panels**: All panels, buttons and the bottom bar get the pixel frames, colours and icons of the map. Heroes appear as pixel portraits in their outfit.
- **Fonts**: Names, buttons and numbers use Jersey 10. Sentences use Ark Pixel, a thin pixel font.
- **Full map**: One connected world shows every place with its own landmark and road. The view follows the chosen hero, and the player can drag it. This replaces the map with only the Village and Greenwood Forest.
- **Finding heroes**: A hero who is off screen gets a marker at the edge. An overview shows the whole known world, on a phone too without dragging.
- **Undiscovered places**: Hidden in mist, without names or outlines.

---
## [2026-12-27] Progression plan approved

The owner approved all eight recommendations of the progression review. Where they differ from older rulings, these win.

- **Time away**: Heroes keep working while the game is in the background, asleep or closed. Running tasks finish and repeating work goes on for up to one hour per absence. One-time quests wait for the player. A card on return says what happened.
- **One adventure per hero**: A hero can be on one one-time quest or party fight at a time. Extra slots are for repeating quests and the workshop.
- **First party fight**: The Treant Guardian, in Act 1. Players who beat it already keep the win.
- **Shared magic**: Several heroes can junction the same spell, so that two Strength heroes are possible early. Each hero can still put a spell on only one of their own stats. This replaces the rule that a spell can be on one hero only.
- **Fill out what is there**: Where the game feels stale, or one hero solves everything, give the existing acts more to choose from. Don't patch single spots, and don't add acts for it.
- **Solar Essence**: Stays rare, and one gives 50 Cure I.
- **Workshop**: Recipes repeat by themselves for every hero and slot. AutoQuest stays for quests.
- **Targets**: Act 3 quests take 5 to 9 minutes at their required stats, party fights 12 at most, and costs are worth 15 hero-minutes at most in stages 5 and 6. The last quest is a short epilogue.
- **Unknown abilities**: An ability that costs an item the player has never seen shows as "???".
- **After the ending**: An end screen first. Later, three optional Encore fights that give no power.
- **Measuring**: "6 to 8 hours" is checked for two simulated players, one who buys first and one who does quests first.
- **Spell tiers**: Tier II spells take a stat to 210 at most. Only the three compound spells reach 255, each best at two stats. This also lowers heroes in existing saves, as an exception to "They keep everything", and a note tells the player once.
- **Party bonuses**: The six "Tune the…" jobs in the Village improve the whole party for good, such as more ore or faster travel. They are the one exception to "Permanent growth: None", and never raise stats.
- **Sacrifices in Act 3**: The five quests that cost 60 of a Tier II spell stay. The quest shows who gets weaker, and two in a row never ask for the same stat.
- **New content**: The content list in `docs/progression-review.md` is approved: 18 one-time quests, 2 party jobs, 6 Village jobs, 6 repeatable and 4 surge quests, all optional. It is built and measured one place at a time, and adds nothing to the first ten minutes.

---
## [2026-12-27] Sound

The owner approved the plan in `docs/sound-plan.md`.

- **Music**: 16-bit style, calculated by our own script. The version with recorded instruments was not chosen.
- **Notes**: The map's music gains a part with each note the player recovers.
- **Work sounds**: The new axe, weapon hit and gathering replace the first ones.
- **Sizes**: Up to 700 KB of effects and 22 MB of music. Each track is loaded only when it is needed.

---
## [2026-12-27] Progression: late-game targets, research and a full review

- **Late-game targets**: The cost and reward targets for stages 5 and 6 in `docs/progression-design.md` come down to what the game has now. Higher costs made waits too long and one-time quests too rare.
- **Research**: Any free hero can research a cadence's abilities, also when another hero has that cadence equipped. Only the hero who has it equipped can use them.
- **Review**: The whole progression system gets a deep review of what is fun and whether the pace is strong. Its plan goes to the owner before it is built.

---
## [2026-12-27] Pinned requirements

- **Pins**: The player can pin what an unlock needs, and sees in a checklist when each requirement is met.

---
## [2026-12-27] Story and late-game content

The owner approved all five recommendations in `docs/story-and-content.md`.

- **Story**: The Founders put out the Great Forge because every spark in it was taken from the Void. The party returns the first spark and relights the forge without taking anything. The Void Sovereign isn't evil.
- **Hero names**: Players can name the three heroes, who start as Ash, Rowan and Wren. The names replace Protagonist, Wifu and Himbo. Heroes stay blank slates.
- **New places and monsters**: All five places and eight monsters are kept, one act at a time.
- **Party quests**: Some big fights need all three heroes at once. They come with Act 2. Each hero covers a different stat.
- **Surge quests**: Bonus jobs with limited charges that refill. Each act brings some, and nothing depends on them.
- **Permanent growth**: None. Heavy Training and Ascetic Meditation give spells, and their texts say so.

---
## [2026-12-27] Look approved, publish as we go

- **Look**: Approved: the overall map and scene style, with hero heads 30% larger than in the first style test.
- **Hero designs**: Concept A for all three heroes.
- **Releases**: Finished work goes live as it is made. The game has no player base yet, so nothing is held back for a phase approval. Both test projects must still pass first.

---
## [2026-12-26] Progression redesign and hero proportions

The owner approved all seven recommendations in `docs/progression-design.md`. Where they differ from the older pacing and formula rulings below, these win.

- **Stat formula**: Steady growth. Time = base time × 35 ÷ (stat + 25), so a hero works twice as fast at 45 and eight times as fast at 255.
- **Research and workshop**: Their time drops in steps instead: 20% at 30, 40% at 75, 60% at 140 and 75% at 210.
- **Requirements and order**: Stat requirements and the order of quests may change. A task never uses a stat before the player can raise it, except in the opening minutes, which use only Strength.
- **Measuring length**: "6 to 8 hours" means the simulator with 10-second pauses, confirmed by the owner's own playthrough.
- **Existing players**: They keep everything. No reset.
- **Equipped spells**: When a quest spends spells a hero has equipped, its time is set before they are spent.
- **Auto-quest repeats**: They cost no time. This enforces the 2026-03-03 ruling that the delay is only visual.
- **Hero proportions**: Heroes get larger heads than in the first style test, so their faces read at map size.

---
## [2026-12-26] Face-lift

- **Art style**: 16-bit pixel art in the style of an SNES JRPG.
- **World first**: The main screen is an overworld map where the party walks between locations, and any location can be opened to watch the work there. Quests, inventory, cadences and the workshop open as panels over it. This replaces the "minimalist dashboard" rule from 2026-03-04.
- **Devices**: Every feature works equally well by touch and by mouse from its first version.
- **Length**: About 6 to 8 hours of content.
- **Included**: A written world story, music and sound effects. Animated bosses were offered and not chosen.
- **Hero looks**: A hero's outfit shows the cadence they have equipped, like the job system in Final Fantasy V. With several cadences equipped, the one with the highest priority sets the outfit. The suggested priority is how late in the game a cadence is acquired. Combinations don't get outfits of their own.
- **Monsters**: Ordinary quest monsters appear in location scenes, fully animated.
- **Themes**: The light theme is dropped.
- **Progression**: To be reviewed and redesigned from start to finish. Two known flaws: power ramps up far too fast, and early tasks depend on stats the player has no way to raise yet.
- **Unchanged core rules**: Blank-slate characters, a party of three, no equipment, and no prestige or resets.

---
## [2026-03-03] Task Scaling, Junction UX & Content Expansion

### **Task Scaling Mechanics**
- **Stat Dependencies**: Every task (Quests, Refinement, Research) must have unique stat dependencies that influence completion time.
- **Formula**: Stat effects must be **multiplicative**, not linear, to prevent tasks from reaching zero or negative durations.
- **Minimum Duration**: All tasks must require a minimum of **0.5 seconds** to complete, regardless of character stats.
- **Examples**: 
    - Physical farming (e.g., Bats) should be improved by **Speed**.
    - Heavy labor (e.g., Treants) should be improved by **Strength**.

### **Junction System & UX**
- **Interaction Model**: Junctioning is performed by **dragging magic items** from the inventory directly onto character stats (requires the corresponding Cadence ability to be unlocked).
- **Junction Removal**: The "Junction" button on the character display is dedicated to **removing** junctions.
- **Visual Feedback**: During a drag operation, the UI must provide a "Predicted Effect" preview.
    - Show stat changes in **green** for increases.
    - Show stat changes in **red** for decreases (relative to the current junction).
    - Junctions never have a negative absolute effect, only a comparative decrease.
- **Efficiency**: No confirmation dialogs are required for junctioning/unjunctioning.

### **Auto-Quest Visuals**
- **Delay Implementation**: The Auto-Quest delay is **purely visual**. It adds no mechanical time cost to the task loop.

### **Content Strategy**
- **Expansion Model**: Both horizontal (new areas/jobs) and vertical (deeper quests/items) expansion are acceptable.
- **Progression Integrity**: New content must not invalidate existing progression (e.g., early-game jobs should not get abilities that make late-game jobs redundant).
- **Junction Depth**: Priority is to expand the Junction system.
    - Add more magic spells.
    - Create quests that require expending magic resources.
    - Ensure all game tasks are mechanically influenced by junctioned stats.

---
## [2026-03-03] Character Growth, Inventory Scaling & Longevity

### **Stat Progression**
- **Permanent Upgrades:** There are no permanent stat upgrades or "Character Levels". Stats are strictly derived from assigned Cadences and Junctioned magic.
- **Character Impact:** Tasks are natively affected by character stats (e.g., higher Strength speeds up Strength-dependent tasks).
- **Future Potential:** One-time permanent buffs from specific late-game quests may be considered eventually, but are not part of the current architecture.

### **Inventory Management**
- **Capacity Limits:** Non-magic items (Materials, Gold) have no capacity limit.
- **UI Scaling:** Large inventories should be managed via minimal UI solutions: filtering and horizontal scrolling.

### **Longevity & Prestige**
- **Prestige Mechanics:** There are no prestige or "hard reset" mechanics.
- **Expansion Model:** The game advances strictly through horizontal and vertical content expansion: new Cadences, new resources, and new magic.

---
## [2026-03-01] Junctioning Specifics & Cadence Sharing Rules

### **Resource Limits**
- **Magic:** Shared as a global inventory resource.
- **Capacity:** Initial limit is **30** of any single spell. This limit can be expanded via future Cadence ability unlocks.

### **Junction Scaling**
- **Formula:** Linear scaling (e.g., +1 Stat per fixed amount of Magic), modeled after the FF8 system.

### **Equipping & Persistence**
- **Exclusivity:** Each Cadence is a unique entity. A single Cadence can only be equipped by **one character** at a time (FF8 GF model).
- **Dependency:** Junctions are tied to the equipped Cadence. If a Cadence is unequipped, the character **loses all associated Junctions**. Junction knowledge does not persist across Cadence swaps unless the new Cadence also provides the required junction ability (e.g., "J-Str").


### **Vision**
The game is inspired by the **FF8 Junction System** and the **FF Tactics Job System**.
- **Cadences** function as both **Jobs** and **Guardian Forces (GFs)**.

### **The Core Game Loop**
1. **Unlock & Equip:** Unlock a Cadence and equip it to a character.
2. **Ability Progression:** Spend items to unlock new abilities within that Cadence.
3. **Refinement**: Use Cadence abilities to refine rewarded items into **Magic**.
4. **Junctioning**: Combine Magic with Cadence **Junction Abilities** to increase character stats.
5. **Scaling**: Higher stats allow characters to perform related quests faster or unlock higher-tier item quests.

---
## [2026-03-04] Automation, Balancing, and Aesthetics

### **Automation & Pacing**
- **Gameplay Ratio**: Aim for an optimal gameplay ratio of **2/3 idle** (automated recurring tasks) and **1/3 active** (one-time objectives and long-running quests).
- **Multi-Tasking**: As players unlock more task slots, they should be encouraged to keep a balance between automated resource generation and manual progression.
- **The "Wall"**: The first significant "grind" where junction optimization becomes necessary should occur around **10 minutes** into a fresh game.

### **Character & Stat Limits**
- **Character Identity**: Characters remain **Blank Slates**. No unique starting passives or narrative roles that influence builds.
- **Stat Ceiling**: Maximum stat values are capped at **255** (Final Fantasy standard).

### **Equipment & Economy**
- **No Equipment**: There will be no dedicated equipment slots (Weapons/Armor). **Junctioning remains the primary and only system** for stat modification.
- **Resource Scarcity**: Rare progression-gating resources (e.g., Mythril Spark) should initially be one-time rewards. They may become recurring sources much later in the progression tree.

### **Visual Aesthetic**
- **Minimalism**: Maintain the clean, minimalist dashboard look.
- **Visual Cues**: Expand the use of icons for quest requirements. In addition to the "shield" for stats, introduce a "bullet point" or similar icon for item requirements.

---
## [2026-07-30] Content Vector, Cadence Depth & Pacing Expansion

### **Content Expansion Vector**
- **Compound Alchemy & Multi-Step Synthesis**: Prioritize multi-stage Workshop refinement chains (raw materials -> Tier 1 Magic -> Tier 2/Compound Spells/Elixirs) rather than adding complex standalone subsystems.
- **No Equipment or Prestige**: Content expansion strictly adheres to FF8 Junctioning & FF Tactics Job paradigms. No equipment slots, no hard prestige resets.

### **Cadence & Junction Depth**
- **Deepening Existing Cadences**: Expand existing Cadences with additional unlockable abilities instead of overwhelming the player with excessive superficial Cadences.
- **Abundant Junction Distribution**: Ensure Junction abilities (`J-Str`, `J-Vit`, `J-Magic`, `J-Speed`, `J-Spirit`) are widely distributed across the existing Cadence pool so a fully equipped 4-character party can junction every stat by mid-to-late game.

### **Pacing & Runtime Target**
- **Scope Target**: Target a mid-game expansion extending optimal completion time from **84.4 minutes to ~3-4 hours** with Tier 2 Cadence abilities, multi-step Workshop refinements, and stat-gated boss quests.

