import json
import os
import sys

DATA_DIR = "Mythril.Blazor/wwwroot/data"
OUTPUT_FILE = "Mythril.Blazor/wwwroot/data/content_graph.json"

HIDDEN_CADENCE_STATS = {
    "Geologist": [("Strength", 60)],
    "Tide-Caller": [("Speed", 60)],
    "The Sentinel": [("Vitality", 60)],
    "Scholar": [("Magic", 100)],
    "Slayer": [("Strength", 100), ("Speed", 100)],
}


def load_json(filename: str):
    with open(os.path.join(DATA_DIR, filename), "r", encoding="utf-8") as f:
        return json.load(f)


def generate_id(node_type: str, name: str) -> str:
    clean_name = name.lower().replace(" ", "_").replace("-", "_").replace("'", "")
    return f"{node_type.lower()}_{clean_name}"


def build_graph() -> list[dict]:
    nodes: list[dict] = []

    items = load_json("items.json")
    quests = load_json("quests.json")
    locations = load_json("locations.json")
    cadences = load_json("cadences.json")
    quest_details = load_json("quest_details.json")
    quest_unlocks = load_json("quest_unlocks.json")
    quest_cadence = load_json("quest_cadence_unlocks.json")
    refinements = load_json("refinements.json")
    stats = load_json("stats.json")
    abilities_meta = load_json("cadence_abilities.json")
    stat_augments = load_json("stat_augments.json")

    ab_map = {a["Name"]: a for a in abilities_meta}
    aug_map = {a["Item"]: a.get("Augments", []) for a in stat_augments}

    for item in items:
        item_data = {
            "description": item.get("Description", ""),
            "item_type": item["ItemType"],
        }
        if item["Name"] in aug_map:
            item_data["augments"] = aug_map[item["Name"]]
        nodes.append({
            "id": generate_id("item", item["Name"]),
            "type": "Item",
            "name": item["Name"],
            "data": item_data,
            "in_edges": {},
            "out_edges": {},
        })

    for stat in stats:
        nodes.append({
            "id": generate_id("stat", stat["Name"]),
            "type": "Stat",
            "name": stat["Name"],
            "data": {"description": stat["Description"]},
            "in_edges": {},
            "out_edges": {},
        })

    details_map = {d["Quest"]: d for d in quest_details}
    unlocks_map = {u["Quest"]: u["Requires"] for u in quest_unlocks}
    cadence_unlock_map = {q["Quest"]: q["Cadences"] for q in quest_cadence}

    for quest in quests:
        q_name = quest["Name"]
        detail = details_map.get(q_name, {})
        node = {
            "id": generate_id("quest", q_name),
            "type": "Quest",
            "name": q_name,
            "data": {
                "description": quest["Description"],
                "duration": detail.get("DurationSeconds", 10),
                "quest_type": detail.get("Type", "Single"),
                "primary_stat": detail.get("PrimaryStat", "Vitality"),
                "required_stats": detail.get("RequiredStats"),
                "stat_rewards": detail.get("StatRewards"),
            },
            "in_edges": {},
            "out_edges": {},
        }
        if "Effects" in detail:
            node["effects"] = detail["Effects"]
        if q_name in unlocks_map and unlocks_map[q_name]:
            node["in_edges"]["requires_quest"] = [generate_id("quest", r) for r in unlocks_map[q_name]]
        if detail.get("Requirements"):
            node["out_edges"]["consumes"] = [
                {"targetId": generate_id("item", r["Item"]), "quantity": r["Quantity"]}
                for r in detail["Requirements"]
            ]
        if detail.get("Rewards"):
            node["out_edges"]["rewards"] = [
                {"targetId": generate_id("item", r["Item"]), "quantity": r["Quantity"]}
                for r in detail["Rewards"]
            ]
        if q_name in cadence_unlock_map and cadence_unlock_map[q_name]:
            node["out_edges"]["unlocks_cadence"] = [
                {"targetId": generate_id("cadence", c), "quantity": 1}
                for c in cadence_unlock_map[q_name]
            ]
        nodes.append(node)

    for loc in locations:
        node = {
            "id": generate_id("location", loc["Name"]),
            "type": "Location",
            "name": loc["Name"],
            "data": {"region_type": loc.get("Type", "Plains")},
            "in_edges": {},
            "out_edges": {},
        }
        if loc.get("RequiredQuest"):
            node["in_edges"]["requires_quest"] = [generate_id("quest", loc["RequiredQuest"])]
        if loc.get("Quests"):
            node["out_edges"]["contains"] = [
                {"targetId": generate_id("quest", q), "quantity": 1} for q in loc["Quests"]
            ]
        nodes.append(node)

    for cad in cadences:
        node = {
            "id": generate_id("cadence", cad["Name"]),
            "type": "Cadence",
            "name": cad["Name"],
            "data": {"description": cad["Description"]},
            "in_edges": {},
            "out_edges": {"provides_ability": []},
        }
        if cad["Name"] in HIDDEN_CADENCE_STATS:
            node["in_edges"]["requires_stat"] = [
                {"targetId": generate_id("stat", stat_name), "quantity": req_val}
                for stat_name, req_val in HIDDEN_CADENCE_STATS[cad["Name"]]
            ]
        for abil in cad.get("Abilities", []):
            ab_id = generate_id("ability", f"{cad['Name']}_{abil['Ability']}")
            ab_info = ab_map.get(abil["Ability"], {})
            ab_node = {
                "id": ab_id,
                "type": "Ability",
                "name": abil["Ability"],
                "data": {
                    "description": ab_info.get("Description", ""),
                    "primary_stat": abil.get("PrimaryStat", "Magic"),
                    "metadata": abil.get("Metadata", {}),
                },
                "in_edges": {},
                "out_edges": {},
            }
            if "Effects" in abil:
                ab_node["effects"] = abil["Effects"]
            if abil.get("Requirements"):
                ab_node["out_edges"]["consumes"] = [
                    {"targetId": generate_id("item", r["Item"]), "quantity": r["Quantity"]}
                    for r in abil["Requirements"]
                ]
            nodes.append(ab_node)
            node["out_edges"]["provides_ability"].append({"targetId": ab_id, "quantity": 1})
        nodes.append(node)

    for ref in refinements:
        matching_abilities = [n["id"] for n in nodes if n["type"] == "Ability" and n["name"] == ref["Ability"]]
        for recipe in ref["Recipes"]:
            consumes = [{"targetId": generate_id("item", recipe["InputItem"]), "quantity": recipe["InputQuantity"]}]
            for extra in recipe.get("AdditionalInputs", []):
                consumes.append({"targetId": generate_id("item", extra["Item"]), "quantity": extra["Quantity"]})
            nodes.append({
                "id": generate_id("recipe", f"{ref['Ability']}_{recipe['InputItem']}_{recipe['OutputItem']}"),
                "type": "Refinement",
                "name": f"{ref['Ability']} - {recipe['OutputItem']}",
                "data": {"primary_stat": ref.get("PrimaryStat", "Strength")},
                "in_edges": {"requires_ability": matching_abilities},
                "out_edges": {
                    "consumes": consumes,
                    "produces": [{"targetId": generate_id("item", recipe["OutputItem"]), "quantity": recipe["OutputQuantity"]}],
                },
            })

    return nodes


def migrate(check_only: bool = False) -> None:
    nodes = build_graph()
    serialized = json.dumps(nodes, indent=2)

    if check_only:
        if not os.path.exists(OUTPUT_FILE):
            print(f"[FAIL] {OUTPUT_FILE} does not exist. Run python scripts/migrate_to_graph.py.")
            sys.exit(1)
        with open(OUTPUT_FILE, "r", encoding="utf-8") as f:
            existing = f.read()
        if existing.strip() != serialized.strip():
            print(f"[FAIL] {OUTPUT_FILE} is out of sync with flat JSON files. Run python scripts/migrate_to_graph.py.")
            sys.exit(1)
        print(f"[SUCCESS] {OUTPUT_FILE} is in sync with flat JSONs ({len(nodes)} nodes).")
        return

    with open(OUTPUT_FILE, "w", encoding="utf-8") as f:
        f.write(serialized)
    print(f"Migration complete. Graph saved to {OUTPUT_FILE} with {len(nodes)} nodes.")


if __name__ == "__main__":
    migrate(check_only="--check" in sys.argv)
