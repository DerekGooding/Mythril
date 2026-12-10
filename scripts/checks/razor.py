"""
Razor enforcement: bUnit test presence, @key usage, data-testid coverage,
component complexity limits (<=150 markup, <=100 code-behind, <=5 injects),
and forbidding JS eval() interop.
"""
import re
from pathlib import Path

from .config import SOURCE_DIR, record_failure

MAX_RAZOR_MARKUP_LINES = 150
MAX_CODE_BEHIND_LINES = 100
MAX_INJECTED_SERVICES = 5
EXCLUDE_DIRS = {"bin", "obj", "output", "node_modules"}


def _is_excluded(path: Path) -> bool:
    return any(part in EXCLUDE_DIRS for part in path.parts)


def razor_files() -> list[Path]:
    return [p for p in SOURCE_DIR.rglob("*.razor") if not _is_excluded(p)]


def check_razor_has_test() -> int:
    print("--- Checking Razor Test Presence ---")
    missing_count = 0
    test_files = [p for p in Path("Mythril.Tests").rglob("*.cs") if not _is_excluded(p)]
    test_contents = [t.read_text(encoding="utf-8") for t in test_files]

    for razor in razor_files():
        component_name = razor.stem
        if component_name == "_Imports":
            continue
        if not any(f"RenderComponent<{component_name}>" in c for c in test_contents):
            missing_count += 1
            record_failure("razor_test", f"No bUnit test found for {component_name}")
    return missing_count


def check_key_usage() -> int:
    print("--- Checking @key Usage ---")
    loop_pattern = re.compile(r"@foreach\s*\(")
    count = 0
    for razor in razor_files():
        content = razor.read_text(encoding="utf-8")
        if loop_pattern.search(content) and "@key" not in content:
            count += 1
            record_failure("razor_key", f"@foreach without @key in {razor}")
    return count


def check_data_testid() -> int:
    print("--- Checking data-testid Usage ---")
    interactive_pattern = re.compile(r"<(button|input|form|select)")
    count = 0
    for razor in razor_files():
        content = razor.read_text(encoding="utf-8")
        if interactive_pattern.search(content) and "data-testid" not in content:
            count += 1
            record_failure("razor_testid", f"Interactive elements missing data-testid in {razor}")
    return count


def check_razor_complexity() -> int:
    print("--- Checking Razor Complexity & JS Eval Rules ---")
    violations = 0
    inject_pattern = re.compile(r"^\s*(@inject\s+|\[Inject\])", re.MULTILINE)
    eval_pattern = re.compile(r'Invoke(Void)?Async\s*(<[^>]+>)?\s*\(\s*"eval"')

    for razor in razor_files():
        content = razor.read_text(encoding="utf-8")
        lines = content.splitlines()
        markup_lines = len(lines)
        for idx, line in enumerate(lines):
            if line.strip().startswith("@code"):
                markup_lines = idx
                break

        if markup_lines > MAX_RAZOR_MARKUP_LINES:
            violations += 1
            record_failure("razor_markup_limit", f"{razor} exceeds {MAX_RAZOR_MARKUP_LINES} markup lines ({markup_lines})")

        inject_count = len(inject_pattern.findall(content))
        code_behind = razor.with_suffix(".razor.cs")
        if code_behind.exists():
            cb_content = code_behind.read_text(encoding="utf-8")
            inject_count += len(inject_pattern.findall(cb_content))

        if inject_count > MAX_INJECTED_SERVICES:
            violations += 1
            record_failure("razor_inject_limit", f"{razor} injects {inject_count} services (max {MAX_INJECTED_SERVICES})")

    for cb in Path("Mythril.Blazor").rglob("*.razor.cs"):
        if _is_excluded(cb):
            continue
        cb_content = cb.read_text(encoding="utf-8")
        cb_lines = len(cb_content.splitlines())
        if cb_lines > MAX_CODE_BEHIND_LINES:
            violations += 1
            record_failure("razor_codebehind_limit", f"{cb} exceeds {MAX_CODE_BEHIND_LINES} code-behind lines ({cb_lines})")

    for src in list(Path("Mythril.Blazor").rglob("*.cs")) + razor_files():
        if _is_excluded(src):
            continue
        if eval_pattern.search(src.read_text(encoding="utf-8")):
            violations += 1
            record_failure("js_eval", f"Forbidden JS eval() interop detected in {src}")

    return violations
