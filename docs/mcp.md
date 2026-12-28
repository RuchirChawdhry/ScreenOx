# Connect ScreenOx to an agent

Install [ScreenOx](../README.md#install) in the Windows session where your app is running. Run `Get-Command screenox` in PowerShell. If the client can't find the command, use the full path from `(Get-Command screenox).Source` and escape backslashes in JSON.

The client launches `screenox mcp` and exchanges messages over standard input and output. A quiet terminal is normal if you start it by hand.

## Client configurations

Merge the relevant entry into your existing settings. These examples describe the configuration formats. They haven't all been exercised with ScreenOx.

### VS Code with GitHub Copilot

In `.vscode/mcp.json` for the local workspace:

```json
{
  "servers": {
    "screenox": { "type": "stdio", "command": "screenox", "args": ["mcp"] }
  }
}
```

### Codex

In your user `config.toml`:

```toml
[mcp_servers.screenox]
command = "screenox"
args = ["mcp"]
```

### Claude Code

```powershell
claude mcp add --transport stdio screenox -- screenox mcp
```

### Claude Desktop and Cursor

Use the [mcpServers example](../README.md#use-with-an-ai-agent) in `claude_desktop_config.json` or Cursor’s `.cursor/mcp.json`. Restart the client or reload the server after saving.

## Check the connection

Ask the client to call `list_screens`. Next, ask it to list windows, select a specific handle, then run `get_tree` before taking a screenshot. If the server starts but shows no windows, check which machine and desktop session the client uses.

## Tools

All tool arguments are strings. Brackets mark optional arguments. Each capture accepts optional `out_dir` and `format` (`png` or `jpeg`).

| Tool | Arguments | Result |
| --- | --- | --- |
| `list_windows` | [query] | Titles, handles, process IDs and bounds |
| `list_screens` | None | Monitors and virtual screen |
| `get_tree` | query, [max_depth], [out_dir] | Tree with element IDs |
| `capture_window` | query | Summary and up to three images inline |
| `capture_element` | query, element | Matching control, up to three images inline |
| `capture_elements` | query | Summary with paths to saved crops |
| `capture_desktop` | [monitor] | Desktop or monitor image |
| `capture_taskbar` | [parts] | Taskbar image and optional saved parts |

For example, pass `{"query":"Calculator","max_depth":"3"}` to `get_tree` or `{"parts":"true"}` to `capture_taskbar`. A query can match multiple windows even when only three images come back inline.

## Requests worth trying

- “Show me the controls with empty accessible names in this window. Include their IDs so I can inspect them.”
- “Capture this dialog at both sizes as I resize it. Compare the labels and flag anything that gets cut off.”
- “Capture only the toolbar buttons I select and give me their file paths.”

ScreenOx provides the images and tree. The agent interprets them. A local server can still send private information to the connected client. [Review capture privacy](../SECURITY.md) before granting access.
