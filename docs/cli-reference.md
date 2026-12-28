# CLI reference

```
screenox list windows [--all]                 List top-level windows (handle, pid, title, bounds)
screenox list screens                         List monitors

screenox capture desktop [--monitor N|all]    Capture the virtual screen or one monitor
screenox capture window <query>               Capture a whole window
screenox capture taskbar [--parts]            Capture the taskbar, optionally each UIA part
screenox capture elements <query>             Capture accessible controls in a window
screenox capture element <query> <id|name>    Capture one UIA element (id from 'tree')

screenox tree <query> [--max-depth N]         Dump the UIA tree of a window
screenox demo calc [--open-pane]              Capture Calculator and optional sidebar
screenox mcp                                  Serve MCP over stdio
screenox --help                               Show usage
```

`<query>` is a window handle (`0x1A2B`), process id, or title/process substring.

Quote titles with spaces. Each word must occur in the title or process name, ignoring case. A decimal number can also match a numeric handle. Use a hexadecimal handle to narrow the search. Multiple window matches produce separate subfolders for captures. `tree --out` uses separate text files instead.

| Option | Applies to | Effect |
| --- | --- | --- |
| `--format png` or `--format jpeg` | Capture and demo | PNG by default. Prefer it for text and thin borders. |
| `--out <dir>` | Capture, demo and tree | Exact directory. Without it, tree prints to the console only. |
| `--all` | list windows | Include additional top-level windows. |
| `--monitor N` | capture desktop | Use an index from `list screens`, starting at zero. Omit or use `all` for the virtual screen. |
| `--parts` | capture taskbar | Also export accessible components. |
| `--max-depth N` | tree | Limit the depth of the walk. |
| `--open-pane` | demo calc | Try to open and restore the navigation pane. May activate Calculator. |

For `capture element`, use an ID from a fresh, full tree or a unique substring of the accessible name. A label can match several controls. IDs describe a walk of the tree and may change as the UI changes.

[Recipes](examples.md) · [Output](output.md) · [MCP](mcp.md)
