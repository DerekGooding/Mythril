"""
Reachability simulation: runs Mythril.Headless and parses output/simulation_report.json.
"""
import json
import subprocess
from pathlib import Path

from .config import record_failure


def _format_game_time(minutes: float) -> str:
    total_seconds = minutes * 60
    if minutes >= 50 * 60:
        return f"{minutes / (60 * 24):.1f}d"
    if minutes >= 120:
        return f"{minutes / 60:.1f}h"
    if total_seconds >= 300:
        return f"{minutes:.1f}m"
    return f"{total_seconds:.0f}s"


def check_reachability() -> dict:
    print("--- Running Reachability Simulation ---")
    try:
        subprocess.check_call(["dotnet", "run", "--project", "Mythril.Headless", "--", "--run-sim"])
    except subprocess.CalledProcessError:
        record_failure("reachability", "Simulation failed: unreachable quests, infinite loops, or End Game not reached.")
        return {"passed": False, "time": "N/A"}

    report_path = Path("output/simulation_report.json")
    if not report_path.exists():
        record_failure("reachability", "output/simulation_report.json not found after simulation run.")
        return {"passed": False, "time": "N/A"}

    with open(report_path, "r", encoding="utf-8") as f:
        report = json.load(f)

    total_count = int(report.get("TotalQuests", 0))
    reachable_count = int(report.get("ReachableQuests", 0))
    unreachable = report.get("UnreachableQuests", [])
    infinite_loops = report.get("InfiniteLoops", [])
    sustainable_count = len(report.get("SustainableActivities", []))
    unsustainable_count = len(report.get("UnsustainableActivities", []))
    raw_minutes = float(report.get("RoutedCompletionTimeMinutes", 0.0))
    end_game_reached = bool(report.get("EndGameReached", False))
    game_time = _format_game_time(raw_minutes)

    passed = True
    if unreachable:
        passed = False
        record_failure("reachability", f"{len(unreachable)} unreachable quests: {', '.join(unreachable)}", {"unreachable": unreachable})

    if infinite_loops:
        passed = False
        record_failure("economic_loop", f"Unbounded economic loops detected: {', '.join(infinite_loops)}", {"loops": infinite_loops})

    if not end_game_reached:
        passed = False
        record_failure("reachability", "Path-routed simulation did not reach End Game.")

    baseline_path = Path("docs/pacing_baseline.json")
    if baseline_path.exists():
        with open(baseline_path, "r", encoding="utf-8") as f:
            baseline = json.load(f)

        base_time = float(baseline.get("routed_completion_time_minutes", 0))
        if base_time > 0:
            threshold = base_time * 1.15
            if raw_minutes > threshold:
                passed = False
                record_failure(
                    "pacing",
                    f"Pacing regression detected: {raw_minutes:.1f}m (baseline: {base_time:.1f}m, max: {threshold:.1f}m)",
                    {"actual": raw_minutes, "baseline": base_time},
                )

        base_reachable = int(baseline.get("reachable_quests", 0))
        if reachable_count < base_reachable:
            passed = False
            record_failure(
                "reachability",
                f"Content regression: Reachable quests dropped from {base_reachable} to {reachable_count}",
                {"actual": reachable_count, "baseline": base_reachable},
            )

    return {
        "passed": passed,
        "time": game_time,
        "sustainable": sustainable_count,
        "unsustainable": unsustainable_count,
        "completed": reachable_count,
        "total": total_count,
    }
