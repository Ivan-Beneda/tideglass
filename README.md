# Tideglass

Rotate the canal islands until the spring reaches every tile in the bay. Twelve seeded puzzles progress from a 3 × 3 inlet to a 6 × 6 archipelago. The same C# game runs on Windows and the web.

[Open the demo](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass&lang=en) · [Slovenská verzia](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass) · [Portfolio source](https://github.com/Ivan-Beneda/portfolio)

![A 3D water-routing puzzle for the web and Windows in Unity 6](docs/preview.webp)

[Download the Windows x64 build](https://github.com/Ivan-Beneda/tideglass/releases/latest) and extract the complete ZIP before starting `Tideglass.exe`.

## Try it

- Click or tap a tile to turn it clockwise. The source and fixed tiles stay in place.
- Move the selection with the arrows and rotate with **Space** or **Enter**. Try **H** for a suggestion, **Z** to undo and **R** twice to restart an unfinished puzzle.
- The first puzzle takes two turns. In the top row, turn the centre tile and then the right corner. Try the next island without a hint.
- Toggle Slovak and English with the language button. Sound is optional. Select the island name or press **L** for a map of all twelve puzzles. **Q** and **E** step through neighbouring islands. Switching keeps your current moves and undo history for this session.

[Field guide in Slovak, input map and visual review](docs/ui.md) · [Island chart](docs/chart.webp) · [Mobile play](docs/phone.webp)

## How it works

- `Assets/Tideglass/Canals.cs` represents ports with four bits and checks opposite ports before flooding a neighbour. A seeded spanning tree provides a reachable reference layout. The turn counter compares against that reference.
- `Islands.cs` and `CoastMesh.cs` generate the low-poly coastline, sailboat, lighthouse, palms and individual canal tiles. Stationary geometry shares batches. The boat, selected tile and water remain independently animated.
- `Resources/Coast.shader` combines URP lighting and shadows with animated wave highlights. `Tidegame.cs` maps pointer positions to board cells via the orthographic camera and a plane.
- The only persisted player information is the best turn count per level in local Unity PlayerPrefs.

## Build and test

Use Unity 6000.6.6f1 with Web and Windows build support. Open `Assets/Scenes/Tideglass.unity` and press Play. For the portable logic tests install the .NET 11 SDK.

```powershell
dotnet run --project Checks/Checks.csproj -c Release
unity build . --target WebGL --execute-method TideBuild.Web --no-tail
./Web/Publish.ps1
unity build . --target StandaloneWindows64 --execute-method TideBuild.Desktop --no-tail
```

With the Unity CLI installed, close the editor before running the build commands. Alternatively choose the two build entries under **Tideglass** in the editor. The web publishing script puts the loader and four generated files into `dist/`. Serve that directory over HTTP. The desktop executable is `Builds/Windows/Tideglass.exe`.

The C# checks cover all twelve levels with 1,376 assertions, including connectivity, undo, immutable cells and solutions after extra rotations. [Build and lighting notes](BUILD.md) describe the scene and verification.

With PowerShell 7, run `./Checks/Package.ps1 -Smoke` after the desktop build to package, verify, extract and test the player. The command refuses to overwrite an existing ZIP.

After publishing the local WebGL files, optional browser checks use Node.js 24 and Playwright.

```sh
cd Web
npm ci
npx playwright install chromium
npm test
npm start
```

Open [the local game](http://127.0.0.1:4212/?lang=en). Set `CHANNEL=msedge` to test an installed Edge browser. The browser suite accepts a public portfolio origin in `QA_BASE`. The shipped game has no Node.js runtime dependency.

## Scope

Hint moves restore one known solution. Another valid orientation can take fewer moves, so par is a reference. A browser needs WebGL 2 and sufficient memory for Unity. The Windows build is x64.

Part of Ivan Beneda’s December 2026 portfolio, developed with AI assistance.
