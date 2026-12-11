"""
Docs staleness check: counts source file changes since last doc update via git commit SHA.
"""
import subprocess
from pathlib import Path

from .config import DOC_FILES, SOURCE_EXTENSIONS, DOCS_STALENESS_THRESHOLD, record_failure


def check_docs_staleness() -> int:
    print("--- Checking Docs Staleness ---")
    stale_count = 0

    try:
        subprocess.check_call(
            ["git", "rev-parse", "--is-inside-work-tree"],
            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
        )
    except Exception:
        print("Not a git repository, skipping staleness check.")
        return 0

    for doc in DOC_FILES:
        doc_path = Path(doc)
        if not doc_path.exists():
            continue

        try:
            # If the doc has unstaged/staged changes in the working tree, treat it as freshly updated.
            wt_status = subprocess.check_output(
                ["git", "status", "--porcelain", "--", str(doc_path)], text=True
            ).strip()
            if wt_status:
                continue

            last_sha = subprocess.check_output(
                ["git", "log", "-1", "--format=%H", "--", str(doc_path)], text=True
            ).strip()
            if not last_sha:
                continue

            changed_files = set(subprocess.check_output(
                ["git", "diff", "--name-only", f"{last_sha}..HEAD"], text=True
            ).splitlines())
            wt_lines = subprocess.check_output(["git", "status", "--porcelain"], text=True).splitlines()
            for line in wt_lines:
                if len(line) > 3:
                    changed_files.add(line[3:].strip().strip('"'))
            source_changes = [f for f in changed_files if Path(f).suffix in SOURCE_EXTENSIONS]

            if len(source_changes) > DOCS_STALENESS_THRESHOLD:
                stale_count += 1
                record_failure(
                    "docs_stale",
                    f"{doc} is stale ({len(source_changes)} source files changed since last update; threshold {DOCS_STALENESS_THRESHOLD}).",
                    {"doc": doc, "changes": len(source_changes), "threshold": DOCS_STALENESS_THRESHOLD},
                )
        except Exception as e:
            print(f"Error checking staleness for {doc}: {e}")

    return stale_count
