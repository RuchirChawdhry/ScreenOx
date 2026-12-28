"""Headless stdio MCP smoke test: initialize + tools/list only, no captures.

Usage: python scripts/mcp-stdio-smoke.py <screenox-shim-or-dll>

Keeps stdin open while reading responses (a closed pipe makes the SDK drop
responses on shutdown). Exits nonzero on any protocol failure. Safe on
headless CI runners: listing tools does not touch the desktop.
"""

import json
import queue
import subprocess
import sys
import threading

EXPECTED_TOOLS = {
    "capture_desktop",
    "capture_element",
    "capture_elements",
    "capture_taskbar",
    "capture_window",
    "get_tree",
    "list_screens",
    "list_windows",
}


def main() -> int:
    exe = sys.argv[1]
    proc = subprocess.Popen(
        [exe, "mcp", "serve"],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL,
    )
    lines: queue.Queue = queue.Queue()

    def reader() -> None:
        while True:
            line = proc.stdout.readline()
            if not line:
                return
            lines.put(line)

    threading.Thread(target=reader, daemon=True).start()

    def send(obj: dict) -> None:
        proc.stdin.write((json.dumps(obj) + "\n").encode())
        proc.stdin.flush()

    def recv() -> dict:
        return json.loads(lines.get(timeout=30))

    send({
        "jsonrpc": "2.0",
        "id": 1,
        "method": "initialize",
        "params": {
            "protocolVersion": "2025-06-18",
            "capabilities": {},
            "clientInfo": {"name": "ci-smoke", "version": "0"},
        },
    })
    init = recv()
    server = init["result"]["serverInfo"]
    print(f"initialize: {server['name']} {server['version']}")
    if len(sys.argv) > 2 and server["version"] != sys.argv[2]:
        raise AssertionError(f"Expected MCP version {sys.argv[2]}, got {server['version']}")

    send({"jsonrpc": "2.0", "method": "notifications/initialized"})
    send({"jsonrpc": "2.0", "id": 2, "method": "tools/list"})
    tools = recv()["result"]["tools"]
    names = {t["name"] for t in tools}
    print(f"tools/list: {len(tools)} tools: {sorted(names)}")
    if names != EXPECTED_TOOLS:
        print(f"FAIL: expected {sorted(EXPECTED_TOOLS)}")
        return 1

    proc.stdin.close()
    proc.wait(timeout=10)
    print("MCP stdio smoke OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
