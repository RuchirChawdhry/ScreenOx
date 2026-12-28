# Third-party notices

## WgcSharp (vendored WGC backend)

`screenox/Capture/WgcWindowCapture.cs` is vendored from
[WgcSharp](https://github.com/Giltanas/WgcSharp) 1.1.1 (`src/WgcSharp/WgcBackend.cs`)
with modifications (fresh-frame loop, transparent-frame rejection, rename). See the
file header for the list of changes.

```
MIT License

Copyright (c) 2026 Giltanas

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

The vendored file depends on [Vortice.Direct3D11](https://github.com/amerkoleci/Vortice.Windows)
(MIT) and Microsoft.Extensions.Logging.Abstractions (MIT), referenced as NuGet packages.

Bundled NuGet dependency notices (licenses per package) are in `DependencyNotices.md`,
packaged alongside this file.
