"""Validate actual RID tool selection, independent of the restoring SDK TFM."""
import json
from pathlib import Path
import sys

tool_path = Path(sys.argv[1])
version = sys.argv[2]
store = tool_path / ".store" / "screenox" / version
assets = json.loads((store / "project.assets.ridpackage.json").read_text(encoding="utf-8-sig"))
package = f"screenox.win-x64/{version}"
matches = [
    (target, libraries[package])
    for target, libraries in assets["targets"].items()
    if target.endswith("/win-x64") and package in libraries
]
assert matches, f"Windows x64 RID package not selected: {list(assets['targets'])}"
for target, entry in matches:
    assert "tools/net10.0/win-x64/screenox.dll" in entry["tools"], (target, entry)
    print(f"Restore target {target} selected {package}, with .NET 10 Windows x64 payload")
assert (store / "screenox.win-x64").is_dir(), "RID package directory missing"
