# Mythril — 15-Point Game Design & Systems Roadmap

**Created:** December 11, 2026  
**Design Pillars:** FF8 Junction System + FFT Job System · Blank-Slate 3-Character Party · No Equipment · No Prestige/Hard Resets · 2/3 Idle / 1/3 Active Ratio · Minimalist Dashboard · 255 Stat Cap · 0.5s Minimum Task Floor

---

## Execution Protocol (Mandatory for Every Item)

Each item in this roadmap **must** be executed one at a time (or as an explicitly user-approved bundle) following this exact lifecycle:

1. **Select Item**: Choose the next unchecked `[ ]` item (or one specified by the user).
2. **Plan (`/plan`)**: Research affected files across `Mythril.Data`, `Mythril.Blazor`, `Mythril.Headless`, `Mythril.Tests`, and `scripts/`, then produce a detailed Implementation Plan artifact (`RequestFeedback: true`).
3. **User Confirmation**: Wait for explicit user approval before modifying any source or data files.
4. **Implement & Verify**: Implement the approved plan strictly obeying [GEMINI.md](../GEMINI.md) (file `<250` lines, Razor `<=150` markup / `<=100` code-behind / `<=5` injects, `TreatWarningsAsErrors`, unit + bUnit tests) and verify `python -u scripts/check_health.py` exits `0`.
5. **Mark Complete**: Update the item's checkbox below from `- [ ]` to `- [x]` and record the completion date and commit SHA.
6. **Commit & Push**: Commit all verified changes (including the updated roadmap checkbox and refreshed health shields) and push to `origin/main`.

---

## Progress Tracker

### I. Game Design (Core Trade-Offs & Tactical Tension)
- [x] **1. FF8 "Spend-to-Weaken" Spell Consumption & Exclusive Spell Allocation** *(Completed 2026-12-11)*
- [x] **2. Spatial Party Presence, Travel Time & Mobility Cadence Abilities**
- [ ] **3. Location-Wide Cadence Auras & Co-Location Synergies**

### II. Systems & Logic (Mechanical Depth & Pacing Formulas)
- [ ] **4. Dual-Formula Scaling: Multiplicative Quests + Stat-Bracket Refinements**
- [ ] **5. Charge-Based & Migrating "Surge" Quests (3/3 Cooldown Pool)**
- [ ] **6. Multi-Character "Party Quests" (Milestone Encounters)**

### III. Content (Mid-Game Economy, Reworks & Progression Chains)
- [ ] **7. Elemental & Industrial Mid-Game Rework (Lightning Early-Speed + Ore Smelting Chain)**
- [ ] **8. Ancient Library Overhaul: "Tome Synthesis" & Hidden Cadence Clues**
- [ ] **9. Active Non-Refinement Cadence Commands (Cooldown Tactics)**

### IV. Features (Player Agency & Strategic Tooling)
- [ ] **10. Saved Cadence & Junction Loadouts ("Quick-Swap Profiles")**
- [ ] **11. In-Game Economy & Rate Ledger ("Production Dashboard")**
- [ ] **12. Searchable In-Game Codex & "Where Do I Get This?" Pinning**

### V. UI / UX & Visual Polish
- [ ] **13. Stabilized Drag-and-Drop & Tap-to-Assign Mobile Ergonomics**
- [ ] **14. Single-Source "Unseen / Discovery" Notification Service + Global vs Per-Character Badges**
- [ ] **15. Minimalist Interactive Node Map (SVG World View)**

---

## Detailed Specifications

### I. Game Design (Core Trade-Offs & Tactical Tension)

#### 1. FF8 "Spend-to-Weaken" Spell Consumption & Exclusive Spell Allocation
- **Concept**: Each spell stack can be junctioned to **at most one character-stat slot globally** (true FF8 exclusivity). Assigning an already-junctioned spell steals/swaps it from its previous owner. Simultaneously, introduce high-reward mid/late-game quests and Tier 2 syntheses that **consume spells directly**, temporarily reducing any character's stat junctioned to that spell until replenished.
- **Design Goal**: Eliminate zero-opportunity-cost global spell sharing; create authentic mid-game buildcrafting tension between stockpiling magic for peak stats vs. spending magic to progress.
- **Architecture & Simulation Hooks**:
  - Update `GameStateStore_Reducer` (`JunctionMagicAction`) to enforce global spell uniqueness.
  - Update `JunctionManager` + UI drag preview to show when a spell will be stolen from another character.
  - Update `LatticeSimulator_Stats` and `RoutedSimulator` to model party-wide spell contention.

#### 2. Spatial Party Presence, Travel Time & Mobility Cadence Abilities
- **Concept**: Each character occupies a `CurrentLocation` (starting in `Village`). Assigning a task in a different location automatically inserts a **Travel leg** with a fixed base duration determined by biome distance (**unaffected by `Speed`**). Unlocking mobility abilities (*Wayfinder*, *Deep Dive*, *Flight*, *Mass Recall*) reduces or bypasses travel time.
- **Design Goal**: Give locations physical weight, reward batch-farming a biome before relocating, and give mobility Cadence abilities meaningful non-stat identity.
- **Architecture & Simulation Hooks**:
  - Add `CharacterLocations` (`ImmutableDictionary<string, string>`) to `GameState` and `SaveData`.
  - Introduce `TravelTask : IGameTask` and biome distance graph in `Mythril.Data`.
  - Factor travel transitions into `RoutedSimulator`.

#### 3. Location-Wide Cadence Auras & Co-Location Synergies
- **Concept**: Add **Location Aura** abilities (e.g., *Essence Harvest* boosting rare/magic drops for every character currently in the same biome; *The Sentinel*'s *Bastion* lowering stat gates by 10% for co-located allies).
- **Design Goal**: Create a spatial party puzzle—spread 3 characters across 3 biomes for parallel diversity, or stack 2–3 characters in one biome to supercharge an aura.
- **Architecture & Simulation Hooks**:
  - Add `EffectType.LocationAura` to `EffectDefinition`.
  - Evaluate co-located party auras in `ResourceManager_Rewards` and `ResourceManager_Quests`.

---

### II. Systems & Logic (Mechanical Depth & Pacing Formulas)

#### 4. Dual-Formula Scaling: Multiplicative Quests + Stat-Bracket Refinements
- **Concept**: Keep smooth multiplicative scaling for **Quests** (expanding to **multi-stat weights**, e.g., `60% Strength / 40% Speed` on boss hunts), while shifting **Workshop Refinements & Ability Research** to **discrete Stat Breakpoints** (e.g., `30 / 75 / 140 / 210` granting flat `-20% / -40% / -60% / -75%` duration or bonus output).
- **Design Goal**: Create crisp, memorable mid-game junction targets (*"I only need +12 Magic to hit the 75 bracket!"*) and make every stat feel intentionally mapped to task types.
- **Architecture & Simulation Hooks**:
  - Extend `IGameTask` with optional `SecondaryStat` and `StatWeight`.
  - Extract a pure `TaskScalingService` shared across `ResourceManager`, `LatticeSimulator`, `FlowSimulator`, and `RoutedSimulator`.

#### 5. Charge-Based & Migrating "Surge" Quests (3/3 Cooldown Pool)
- **Concept**: Add `QuestType.Charged` alongside `Single`, `Recurring`, and `Unlock`. High-yield Surge quests (e.g., *Slime Outbreak*, *Rift Anomaly*) hold `3/3` charges that deplete on completion and regenerate on a real-time cooldown (optionally migrating to an adjacent unlocked biome when depleted).
- **Design Goal**: Reinforce the **2/3 idle / 1/3 active** loop—steady recurring farms run automatically while players actively pounce on lucrative charged bursts.
- **Architecture & Simulation Hooks**:
  - Track `QuestCharges` and `QuestCooldownTimers` in `GameState` (`TickAction`).
  - Model average charge-replenished throughput in `FlowSimulator`.

#### 6. Multi-Character "Party Quests" (Milestone Encounters)
- **Concept**: Major milestone encounters (*Defeat Treant Guardian*, *Defeat the Crystal Warden*, *Defeat the Void Sovereign*) require **2 or all 3 characters simultaneously** (occupying one slot per participating character regardless of Logistics) with role-specific stat thresholds.
- **Design Goal**: Require a balanced 3-character party build rather than funneling all top Cadences and spells onto a single hyper-carry.
- **Architecture & Simulation Hooks**:
  - Add `PartySize` and `RoleRequirements` to `QuestDetail`.
  - Track synchronized party progress in `GameState` and render linked party cards in `PartyPanel`.

---

### III. Content (Mid-Game Economy, Reworks & Progression Chains)

#### 7. Elemental & Industrial Mid-Game Rework (Lightning Early-Speed + Ore Smelting Chain)
- **Concept**:
  - Rebalance `Lightning I` into early-mid game as the **primary Speed junction** (toning down `Ice I`'s dual Magic/Speed dominance and giving `Fire Shard` / `Ice Shard` early sources/refinements).
  - Add a **multi-step Industrial smelting chain** (`Iron Ore` → `Iron Ingot` → `Mythril Components` → `Conduits`) across Forgotten Mines and Crystal Peaks.
  - Resolve the 4 currently starving recurring activities (`Power the Forge`, `Purify the Grove`, `Refine Shadow`, `Refine Life:Solar Essence`) to reach `100%` economic sustainability.
- **Design Goal**: Eliminate dead-end materials, make every biome economically purposeful, and deepen Workshop alchemy chains.
- **Architecture & Simulation Hooks**:
  - Author in flat JSONs → recompile via `scripts/migrate_to_graph.py` → verify `100%` reachability and sustainability in `FlowSimulator`.

#### 8. Ancient Library Overhaul: "Tome Synthesis" & Hidden Cadence Clues
- **Concept**: Rework *Study Ancient Texts* so Ancient Library yields **Ancient Fragments** refined into **Cipher Tomes**—unlocking cross-Cadence *Mixology / Refine Scrap* redundancies and revealing cryptic in-game riddles that hint at Hidden Cadence stat unlock thresholds.
- **Design Goal**: Make Hidden Cadences discoverable through gameplay rather than blind luck, and give Ancient Library a strong mid-game purpose.
- **Architecture & Simulation Hooks**:
  - Add fragment/tome items, recipes, and clue metadata in `content_graph.json`, surfaced in the Journal/Codex UI.

#### 9. Active Non-Refinement Cadence Commands (Cooldown Tactics)
- **Concept**: Mastered Cadences grant **1 active command button** on a cooldown (no resource cost): e.g., *Scholar → "Eureka"* (+25% instant progress on active research), *Tide-Caller → "High Tide"* (2x water/oasis drops for 60s), *Slayer → "Overdrive"* (2x quest speed for 30s), *Mythril Weaver → "Mass Recall"* (instant party return to Village).
- **Design Goal**: Reward active check-ins with punchy tactical cooldown buttons without introducing combat micro.
- **Architecture & Simulation Hooks**:
  - Add `ActiveBuffs` and `CommandCooldowns` to `GameState` + `ActivateCommandAction` reducer.

---

### IV. Features (Player Agency & Strategic Tooling)

#### 10. Saved Cadence & Junction Loadouts ("Quick-Swap Profiles")
- **Concept**: Save and name party presets (e.g., *"Ore Farming"*, *"Boss Push"*, *"Magic Synthesis"*) that atomically swap Cadence assignments and Magic Junctions in one click with a clear stat diff preview.
- **Design Goal**: Make frequent strategic pivoting between idle farming and active milestone pushes effortless.
- **Architecture & Simulation Hooks**:
  - Add `SavedLoadouts` to `GameState` / `SaveData` and an atomic `ApplyLoadoutAction` reducer.

#### 11. In-Game Economy & Rate Ledger ("Production Dashboard")
- **Concept**: Add a collapsible **Ledger** panel showing live **net resource rates (`/min`)**, Auto-Quest consumption vs. production, time-to-cap for Magic spells, and "Starving!" warnings when Workshop recipes outpace raw gathering.
- **Design Goal**: Expose the simulation's economic math directly to players so mid-game optimization is transparent and deeply rewarding.
- **Architecture & Simulation Hooks**:
  - Pure read-only `EconomyProjectionService` derived from `GameState.ActiveQuests` and `JunctionManager`.

#### 12. Searchable In-Game Codex & "Where Do I Get This?" Pinning
- **Concept**: Add a searchable **Codex / Appendix** drawer listing all discovered Items, Spells (with Stat Augment matrix), Locations, Cadences, and Abilities. Clicking any missing requirement on a Quest or Cadence card triggers `PathfindingService.HighlightPath(...)` and scrolls directly to its source.
- **Design Goal**: Turn `PathfindingService` into a first-class player tool and eliminate guesswork around item/spell sourcing.
- **Architecture & Simulation Hooks**:
  - Reuse `GameContent` + `PathfindingService` inside a modular `CodexDrawer.razor` + `CodexViewModel`.

---

### V. UI / UX & Visual Polish

#### 13. Stabilized Drag-and-Drop & Tap-to-Assign Mobile Ergonomics
- **Concept**: Reserve fixed layout geometry for stat-delta previews (`↑+42`) so hovered stat badges never reflow or lose drag focus under the cursor, and add a **Tap-to-Select → Tap-to-Assign** interaction mode alongside drag-and-drop for phone/PWA play.
- **Design Goal**: Eliminate desktop drag-hover jitter and make mobile PWA play feel native.
- **Architecture & Simulation Hooks**:
  - CSS layout stabilization in `CharacterDisplay.razor.css` + selection state in `DragDropService` + bUnit & Playwright touch tests.

#### 14. Single-Source "Unseen / Discovery" Notification Service + Global vs Per-Character Badges
- **Concept**: Replace scattered `HasUnseenCadence`, `HasUnseenWorkshop`, and `SeenContent` logic with a single deterministic, unit-tested `DiscoveryService`, and add explicit iconography distinguishing **Global Unlocks** (e.g., `Magic Pocket`) from **Per-Character Abilities** (`Logistics`, `AutoQuest`, Workshop access).
- **Design Goal**: Make notification dots 100% reliable and remove ambiguity around which abilities apply globally vs. per character.
- **Architecture & Simulation Hooks**:
  - Consolidate unseen/discovery state in `DiscoveryService` (`Mythril.Data`) with full MSTest coverage.

#### 15. Minimalist Interactive Node Map (SVG World View)
- **Concept**: Add a toggle between the classic Location accordion list and a CSS-variable-themed **SVG World Map** showing unlocked biomes, dashed paths to locked regions (with prerequisite tooltips), character pins moving along travel edges, and glowing pulse rings on active Charged/Surge quests.
- **Design Goal**: Give Mythril's world cohesive spatial identity while preserving the clean minimalist dashboard aesthetic.
- **Architecture & Simulation Hooks**:
  - Pure SVG `WorldMapPanel.razor` driven by `GameContent.Locations` + `GameState.CharacterLocations` + `GameState.QuestCharges`, verified by bUnit and Playwright 10-viewport responsive audits.
