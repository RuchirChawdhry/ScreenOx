"""Check local documentation links, examples and public command coverage."""
import json
import re
import tomllib
from pathlib import Path
from urllib.parse import urlsplit
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
errors = []
docs = [ROOT / name for name in ("README.md", "CONTRIBUTING.md", "SECURITY.md", "packaging/README.md")]
docs.extend((ROOT / "docs").glob("*.md"))
docs.extend((ROOT / "wiki").glob("*.md"))
for page in docs:
    body = page.read_text(encoding="utf-8")
    for lang, block in re.findall(r"^```(json|toml)\n(.*?)^```", body, re.M | re.S):
        (json if lang == "json" else tomllib).loads(block)
    for link in re.findall(r'\]\(([^)]+)\)|src="([^"]+)"', body):
        target = urlsplit(link[0] or link[1])
        if target.scheme:
            continue
        path = (page.parent / target.path).resolve() if target.path else page
        if not path.is_file() or page.parent.name == "packaging":
            errors.append(f"{page.name}: check link {target.geturl()}")
        elif target.fragment:
            headings = re.findall(r"^#+ (.+)$", path.read_text(encoding="utf-8"), re.M)
            slugs = {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in headings}
            if target.fragment not in slugs:
                errors.append(f"{page.name}: missing anchor {target.fragment}")

cli = (ROOT / "docs/cli-reference.md").read_text(encoding="utf-8")
usage = (ROOT / "screenox/Options.cs").read_text(encoding="utf-8")
for command in re.findall(r"^\s+(screenox (?:list \w+|capture \w+|demo calc|\w+))", usage, re.M):
    if command not in cli:
        errors.append(f"Missing CLI entry: {command}")
server = (ROOT / "screenox/Mcp/McpServer.cs").read_text(encoding="utf-8")
guide = (ROOT / "docs/mcp.md").read_text(encoding="utf-8")
for tool in re.findall(r'Tool\("(\w+)"', server):
    if f"| `{tool}` |" not in guide:
        errors.append(f"Missing MCP entry: {tool}")
ElementTree.parse(ROOT / "assets/capture.svg")
if errors:
    raise SystemExit("\n".join(errors))
print(f"Checked {len(docs)} documentation files.")
