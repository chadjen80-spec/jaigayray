# Build guide

Requires Windows, Unity 6000.7.1f1 with WebGL support, and Node.js for the web tools. Close the editor before running scripts. If Unity is not in the default Hub folder, set `UNITY_PATH` to `Unity.exe`.

If PowerShell blocks scripts, start them with `powershell -ExecutionPolicy Bypass -File <script>`.

| Task | Command |
|---|---|
| Rules and content tests | `Tools/run-tests.ps1 -Platform EditMode` |
| Whole-game tests | `Tools/run-tests.ps1 -Platform PlayMode` |
| Windows build | `Tools/build-windows.ps1` |
| WebGL build | `Tools/build-webgl.ps1` |
| Zip both builds | `Tools/package.ps1` |
| All of the above | `Tools/build-all.ps1` |
| Play the Windows build automatically | `Tools/qa-windows.ps1 -Scenarios new,clip_spree` |
| Photograph every screen | `Tools/qa-windows.ps1 -Scenarios tour -Lang en` |
| Serve WebGL locally | `node Tools/serve-webgl.mjs` |
| Play the WebGL build automatically | `node Tools/qa-webgl.mjs` (server must be running) |
| Tap through the WebGL build on an emulated phone | `node Tools/qa-webgl-touch.mjs` (add `--auto clip_spree --cpu 4` to play a case on a slowed processor) |

Batch-mode methods: `Mercurialz.EditorTools.MercurialzMenu.` + `SetupAndGenerate`, `Validate`, `BuildWindows`, `BuildWebGL`, `BuildAll`.

Output: `Builds/Windows/`, `Builds/WebGL/`, `Builds/CosplayRescue-Windows-x64.zip`, `Builds/CosplayRescue-WebGL.zip`.

## WebGL compression

| Variant | How | Server needs |
|---|---|---|
| Default: Gzip with JavaScript fallback (`.unityweb`) | `Tools/build-webgl.ps1` | Nothing special |
| Brotli (`.br`) | Set `$env:MERCURIALZ_BROTLI = '1'` before building | HTTPS and `Content-Encoding: br` |

The default works on any static host. Do not add a `Content-Encoding` header to `.unityweb` files.

## Deploy

**itch.io:** upload `CosplayRescue-WebGL.zip` as an HTML project, tick "This file will be played in the browser", use a 1280 × 720 viewport and enable the fullscreen button. `index.html` is at the top level of the zip, as itch.io expects.

**Vercel:** in `Builds/WebGL`, run `vercel deploy` for a preview or `vercel deploy --prod`. No framework or build command. For the Brotli variant, first copy `Deploy/vercel.json` into that folder.

**Other static hosts:** upload the contents of `Builds/WebGL`. For Brotli on nginx, see `Deploy/nginx.conf`.

None of these deployments has been carried out yet; only the local HTTP server has been tested.

## Before a public Windows release

The EXE is not code-signed, so Windows SmartScreen may warn players. Signing needs a certificate owned by the publisher.
