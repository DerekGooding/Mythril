import json
import os
import sys

DATA_DIR = "Mythril.Blazor/wwwroot/data"
GRAPH_FILE = os.path.join(DATA_DIR, "content_graph.json")
VALID_ITEM_TYPES = {"Currency", "Consumable", "Material", "Spell", "KeyItem"}


def load_json(path: str):
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def verify_flat_schemas(violations: list[str]) -> None:
    items = load_json(os.path.join(DATA_DIR, "items.json"))
    for idx, item in enumerate(items):
        name = item.get("Name", f"<index {idx}>")
        if "Type" in item and "ItemType" not in item:
            violations.append(f"ITEM SCHEMA: '{name}' uses 'Type' instead of 'ItemType'.")
        item_type = item.get("ItemType")
        if item_type not in VALID_ITEM_TYPES:
            violations.append(f"ITEM SCHEMA: '{name}' has invalid ItemType '{item_type}'.")
        if not item.get("Description"):
            violations.append(f"ITEM SCHEMA: '{name}' is missing a non-empty Description.")


def verify() -> None:
    violations: list[str] = []
    verify_flat_schemas(violations)

    nodes = load_json(GRAPH_FILE)
    node_map = {n["id"]: n for n in nodes}
    print(f"Verifying {len(nodes)} nodes...")

    gated_locations = {
        n["id"] for n in nodes
        if n["type"] == "Location" and n["in_edges"].get("requires_quest")
    }

    quest_container: dict[str, str] = {}
    for loc in nodes:
        if loc["type"] == "Location":
            for edge in loc["out_edges"].get("contains", []):
                quest_container[edge["targetId"]] = loc["id"]

    root_nodes = [
        n for n in nodes
        if n["type"] == "Quest"
        and not n["in_edges"].get("requires_quest")
        and quest_container.get(n["id"]) not in gated_locations
    ]

    if len(root_nodes) != 1:
        names = [n["name"] for n in root_nodes]
        violations.append(f"ROOT RULE: Expected exactly 1 root quest, found {len(root_nodes)}: {names}")
    elif root_nodes[0]["name"] != "Prologue":
        violations.append(f"ROOT RULE: Root quest must be 'Prologue', found '{root_nodes[0]['name']}'")

    if root_nodes:
        root = root_nodes[0]
        rewards = root["out_edges"].get("rewards", [])
        gold_reward = next((r for r in rewards if "item_gold" in r["targetId"]), None)
        if not gold_reward or gold_reward["quantity"] < 100:
            violations.append(f"ECONOMIC ANCHOR: Root node '{root['name']}' must reward at least 100 Gold.")

    for node in nodes:
        if node["type"] == "Location" and node["name"] != "Village":
            if not node["in_edges"].get("requires_quest"):
                violations.append(f"LOCATION GATING: Location '{node['name']}' is not gated by a quest.")

        # Validate all edge targets exist in graph
        for rel, edges in node["out_edges"].items():
            for edge in edges:
                if edge["targetId"] not in node_map:
                    violations.append(f"BROKEN EDGE: '{node['id']}' --{rel}--> '{edge['targetId']}' not found.")

    if violations:
        print(f"\n[FAIL] Found {len(violations)} contract violations:")
        for v in violations:
            print(f"  - {v}")
        sys.exit(1)

    print("\n[SUCCESS] Content graph verified. No violations found.")
    sys.exit(0)


if __name__ == "__main__":
    verify()
