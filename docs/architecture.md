# How capture works


- **Window, element, and taskbar captures use Windows Graphics Capture** (vendored WGC
  backend in `screenox/Capture/WgcWindowCapture.cs`, derived from
  [WgcSharp](https://github.com/Giltanas/WgcSharp) 1.1.1, MIT - see [third-party notices](../THIRD-PARTY-NOTICES.md)).
  They read the window's composited surface, so they are correct **even when the window is
  occluded** - no focus steal, no window-state changes. Element and taskbar-part captures
  are cropped from a single WGC frame of the parent window. The backend accepts the first
  frame that contains any nontransparent pixel (bounded by a 2s deadline and 5 distinct frames) and
  rejects fully transparent frames; the stock WgcSharp loop discarded the first frame and
  accepted the second unvalidated, which timed out or returned empty frames for static
  surfaces like the taskbar.
- Window, element, and taskbar captures are **WGC-only**: when WGC produces no valid frame
  (blank, unrendered, cloaked, or capture-protected surface) the command fails with an
  actionable error and a nonzero exit code - screen pixels are never substituted, regardless
  of occlusion. Element and taskbar-part images are cropped from the same validated frame,
  clipped to its bounds; elements lying fully outside the frame are skipped and recorded with
  a reason in `manifest.json` (`Skipped`). One exception: some Win32 UIA proxies (notably a
  ComboBox's inner text child) report **parent-relative** bounds - when a child rect misses
  its parent but lands fully inside it once offset by the parent's origin, the rect is
  corrected, cropped, and the correction is recorded as a `Note` on the manifest image entry.
- **Control discovery uses native UI Automation COM.** ScreenOx batches control properties with
  [UI Automation caching](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-cachingforclients),
  retrieving children and their metadata together per parent, rather than fetching
  each property across process boundaries. The tree retains the original ordering,
  element IDs, names, control types, and screen-space bounds.
- **Desktop captures read screen pixels** - a monitor has no window handle, and window
  capture here is WGC-only.
- **Minimized windows cannot be captured** - restore them manually first.
- Ordinary captures are passive. The Calculator demo can launch the app. An additional opt-in action is `demo calc --open-pane`, which
  toggles Calculator's sidebar via UIA invoke (this may activate the app) and tries to restore it
  afterwards. Without the flag, a run performs no invokes at all.


[Capture research](../SCREENSHOT-RESEARCH.md) · [Third-party notices](../THIRD-PARTY-NOTICES.md)
