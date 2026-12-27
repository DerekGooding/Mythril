# Content format

All game content is in `Mythril.Blazor/wwwroot/data/content_graph.json`: one JSON array of nodes, loaded by `Mythril.Data/ContentLoader.cs`. `Mythril.Tests/ContentGraphTests.cs` checks the rules below.

Every node has this shape:

```json
{ "id": "item_fire_i", "type": "Item", "name": "Fire I", "data": {}, "in_edges": {}, "out_edges": {} }
```

- `id` is unique, and is the type followed by the name in snake case: `quest_hunt_goblins`, `cadence_slayer`, `ability_recruit_j_str`.
- An edge is `{ "targetId": "item_gold", "quantity": 100 }`. `requires_quest` and `requires_ability` are lists of plain ids instead.

## Node types

| Type | `data` | Edges |
|---|---|---|
| Item | `description`, `item_type`: Currency, Consumable, Material, Spell or KeyItem; `augments` for spells | none |
| Stat | `description` | none |
| Quest | `description`, `duration` in seconds, `quest_type`: Single, Recurring or Unlock; `kind`, such as Hunt or Mining, if an ability helps with it; `primary_stat`, `required_stats`, `stat_rewards` | in: `requires_quest`; out: `consumes`, `rewards`, `unlocks_cadence` |
| Location | `region_type` | in: `requires_quest`; out: `contains` (its quests) |
| Cadence | `description` | in: `requires_stat` for hidden cadences; out: `provides_ability` |
| Ability | `description`, `primary_stat`, `metadata` | out: `consumes` (its research cost) |
| Refinement | `primary_stat` | in: `requires_ability`; out: `consumes`, `produces` |

Quests and abilities can also have a top-level `effects` list, such as `[{ "Type": "MagicCapacity", "Value": 60 }]`. The types are in the `EffectType` enum. `QuestSpeed` and `MaterialBonus` name the `kind` of quest they help with in `Target`, and `WorkshopSpeed` has none. All three help only the hero who has the cadence equipped.

## Rules

- `Prologue` is the only quest available at the start, and it gives at least 100 gold.
- Every quest is in exactly one location, and every location except Village has a `requires_quest`.
- Every spell has `augments`, such as `[{ "Stat": "Strength", "ModifierAtFull": 200 }]`. Without them, junctioning it does nothing.
- Two recipes for the same ability can't have the same first input; the second would replace the first.
- Hidden cadence thresholds are applied from `Mythril.Data/HiddenCadenceRules.cs`. The `requires_stat` edges must match it.
- Every quest must be reachable, no loop may create unlimited resources, and the end game must be reachable.
