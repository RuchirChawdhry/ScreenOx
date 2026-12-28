[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / MCP

# Give an agent a specific visual task

[Configure your MCP client](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/mcp.md) on the Windows desktop running the app. The client starts `screenox mcp`. Ask it to call `list_screens` first. A monitor list confirms the connection without taking a screenshot.

## Review one button

> Call list_windows and show me only the Calculator matches. Wait for me to pick a handle. Inspect that window with get_tree, find the equals button and capture only that control. Tell me whether the symbol is clipped. If you can’t see it, explain what’s missing.

Here are the tool arguments for the last two calls. Substitute the selected handle and the ID returned by the tree.

**get_tree**

```json
{"query":"0x1A2B"}
```

**capture_element**

```json
{"query":"0x1A2B","element":"e12","format":"png"}
```

If you need context around the button, ask for `capture_window` on the same handle. The agent makes the visual judgment.

## Compare two versions of a dialog

> Capture the selected Settings window in a fresh folder. Wait while I switch themes. Confirm the handle still matches the same dialog and take a second capture in a different folder. Compare label contrast, truncated text and focus indicators. Give me both paths and separate what you observed from what you inferred.

For a quick tree overview use the following **get_tree** arguments. The depth is a string.

```json
{"query":"0x1A2B","max_depth":"3"}
```

## Build a documentation inventory

> Run capture_elements on the selected handle. Use the returned paths to find the manifest. If you can read it, list each button’s name and image path. Flag unnamed controls for review. If you can’t read local files, give me the output path and stop there.

The bulk tool returns paths. A client with no filesystem access can still request individual images through `capture_element`. Avoid broadening to desktop capture just to work around a missing crop.

[Inspect the manifest yourself](https://github.com/RuchirChawdhry/ScreenOx/wiki/Manifests) · [Privacy considerations](https://github.com/RuchirChawdhry/ScreenOx/blob/main/SECURITY.md)
