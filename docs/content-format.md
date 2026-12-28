# Content format

All game content is in `Mythril.Blazor/wwwroot/data/content_graph.json`: one JSON array of nodes, loaded by `Mythril.Data/ContentLoader.cs`. `Mythril.Tests/ContentGraphTests.cs` checks the rules below.

Every node has this shape:

```json
{ "id": "item_fire_i", "type": "Item", "name": "Fire I", "data": {}, "in_edges": {}, "out_edges": {} }
```

- `id` is unique, and is the type followed by the name in snake case: `quest_hunt_goblins`, `cadence_slayer`, `ability_recruit_j_str`.
- An edge is `{ "targetId": "item_gold", "quantity": 100 }`. `requires_quest` and `requires_ability` are lists of plain ids instead.

## Renaming

Saves refer to content by name. To rename something, change its `name` and add the old one to its `former_names`:

```json
{ "id": "quest_hunt_goblins", "type": "Quest", "name": "Chase Goblins", "former_names": ["Hunt Goblins"], ... }
```

- Keep every name it ever had, and never give an old name to something else.
- The `id` isn't saved, so it can change as well.
- Stats and the `J-` abilities can't be renamed, because the code refers to them. Heroes aren't content: their ids are in `ResourceManager` and never change, and the names the player sees are in `HeroNames`.
- Search the code and `wwwroot` for the old name. The world screen's art refers to content by name too.

## Node types

| Type | `data` | Edges |
|---|---|---|
| Item | `description`, `item_type`: Currency, Consumable, Material, Spell or KeyItem; `augments` for spells; `wakes`, on one of the lost notes, the `region_type` whose music changes when a quest has given it | none |
| Stat | `description` | none |
| Quest | `description`; `story`, what the player is told when it is first finished; `duration` in seconds, `quest_type`: Single, Recurring, Unlock or Surge; `kind`, such as Hunt or Mining, if something helps with it; `primary_stat`, `required_stats`, `stat_rewards`; `party`: true for a quest that takes all three heroes; `boss`: true for a fight that has the boss's sounds and music | in: `requires_quest`, all of which must be done, and `requires_ability`, one of which must be learned; out: `consumes`, `rewards`, `unlocks_cadence` |
| Location | `region_type`; `map`, where it is in the world (see below) | in: `requires_quest`; out: `contains` (its quests), `leads_to` (roads, with the seconds they take as the quantity) |
| Cadence | `description` | in: `requires_stat` for hidden cadences, with the value a hero needs as the quantity; out: `provides_ability` |
| Ability | `description`, `primary_stat`, `metadata` | out: `consumes` (its research cost) |
| Refinement | `primary_stat` | in: `requires_ability`; out: `consumes`, `produces` |
| Act | `opening` and `closing`, one to four short lines each; `song`: true if the closing is told with the music of the ending | in: `requires_quest`, unless it opens with the game; out: `ends_with` (the quest that closes it) |

Quests and abilities can also have a top-level `effects` list, such as `[{ "Type": "MagicCapacity", "Value": 60 }]`. The types are in the `EffectType` enum. `QuestSpeed` and `MaterialBonus` name the `kind` of quest they help with in `Target`, and `WorkshopSpeed` has none. On an ability, all three help only the hero who has the cadence equipped.

On a one-time quest, the same three and `TravelReduction` (without a `Target`) help every hero for good once the quest is done. They come on top of what a hero's abilities give, and several quests add up. No other effect does anything on a quest.

## The map

Every location has a `map`. All positions are `[x, y]` in art pixels of one world that is about 720 wide and 720 high.

- `at`: where the landmark stands. `label`: the middle of the lower edge of the name.
- `spots`: the feet of each of the three heroes. Keep them 32 pixels apart, and 37 above the middle of the road, so that nobody walks over a hero.
- `road`: the corners of the road from the location that has it in `leads_to`, without slopes. It starts where that location's own road ends. Village has only the point where the roads begin.
- `props`: what stands there, each with `name`, and `x` and `y` from `at` to the middle of its lower edge. The name is a sprite in `assets/world/manifest.json`, or a sheet with an `idle` clip. A prop can have `before`, what stands there until the story of the place is done.

The tests in `WorldMapTests` check that names, roads and heroes don't cover each other.

## Rules

- `Prologue` is the only quest available at the start, and it gives at least 100 gold.
- Every quest is in exactly one location, and every location except Village has a `requires_quest`.
- Every spell has `augments`, such as `[{ "Stat": "Strength", "ModifierAtFull": 200 }]`. Without them, junctioning it does nothing.
- Two recipes for the same ability can't have the same first input; the second would replace the first.
- A road works both ways and is listed once. Every location must be connected.
- Every cadence has a quest that unlocks it or a `requires_stat`.
- A Surge quest holds three charges, and one comes back every 10 minutes. It is a bonus: the simulator leaves it out, so no quest, cadence or location may need it.
- A party quest is Single and has exactly three `required_stats`, one for each hero. The slowest hero in their own stat decides how long it takes, and `primary_stat` has no effect.
- Every one-time quest has a `story` of one or two sentences. No text names the heroes, because players do, or says what they think or feel.
- When a save loads, a finished one-time quest gives back what is missing and only one-time quests give, as long as another one still costs it (`Keepsakes`). So a new quest may cost such a thing, and old saves can still pay.
- Every quest must be reachable, no loop may create unlimited resources, and the end game must be reachable.
