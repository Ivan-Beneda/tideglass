# Tideglass

Guide a post boat past the unlit beacons. Turn an island to redirect its canal, keep two springs apart and get the water through one-way gates. Watch the harbour pennants rise as each stretch of coast opens.

**Tideglass 1.3** has three voyages and 36 puzzles, from a 3 × 3 inlet to a 6 × 6 archipelago. The same C# game runs on Windows and the web. Switch between English and Slovak in the player.

[Open the demo](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass&lang=en) · [Slovenská verzia](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass) · [Portfolio source](https://github.com/Ivan-Beneda/portfolio)

[Keepers in English](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=1) · [Strážcovia po slovensky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=keepers&bay=1) · [Field guide and test notes](docs/keepers.md)

![Sun and moon water follow separate paths around Home waters in the Keepers voyage.](docs/keepers-route.png)

[Play High tide](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=tide) · [Príliv po slovensky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=tide) · [Mechanics and playtest notes](docs/challenges.md)

[Download the Windows x64 build](https://github.com/Ivan-Beneda/tideglass/releases/latest) and extract the complete ZIP before starting `Tideglass.exe`.

## Try it

- Click or tap a tile to turn it clockwise. The source and fixed tiles stay in place.
- Move the selection with the arrows and rotate with **Space** or **Enter**. Try **H** for a suggestion, **Z** to undo and **R** twice to restart an unfinished puzzle.
- The first puzzle takes two turns. In the top row, turn the centre tile and then the right corner. Try the next island without a hint.
- Select the island name or press **L** for the chart. **T** changes voyages, **Enter** opens a bay and **Q** and **E** visit neighbours. In *High tide*, turn one A to see its partner swing with it.
- Try *Keepers*. Join sun to sun and moon to moon. Pink stripes mean the watercourses mixed. In [The sluice](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=4), a pipe can look connected while the arrow points upstream. Turn the gate twice.
- Open the book with **J**. Choose **C** for an overhead view, **V** to reduce motion, **F** to switch languages and **M** for sound. **A** opens Mira’s mail in *Keepers*. Each chapter has three deliveries.
- Press **P** to watch the route. Step back or forward with the arrow keys, pause with **Enter** and return to your board with **Esc**. Your turns and undo history stay intact.

[Strážcovia a ovládanie](docs/keepers.md#slovensky) · [One-way gate on a phone](docs/keepers-gate.png) · [Mira’s mail](docs/keepers-mail.png) · [Earlier island art](docs/preview.webp) · [High tide](docs/voyages.webp)

## How it works

- `Assets/Tideglass/Canals.cs` represents ports with four bits and checks opposite ports before flooding a neighbour. A seeded spanning tree provides a reachable reference layout. The turn counter compares against that reference.
- `KeeperRoutes.cs` holds twelve hand-authored pairs of watercourses. A flood from each spring checks flow direction, mixtures and lighthouse identity.
- `Islands.cs`, `CoastMesh.cs` and `Harbour.cs` build the coastline, cutter, mill, terns, lighthouse, palms and islands. The mill speeds up as water reaches the bay.
- `Voyage.cs` keeps separate boards and undo stacks. The replay viewer runs on a separate board. `WebStatus.cs` reports the selected tile, directions and progress to the browser’s live region.
- `Resources/Coast.shader` combines URP lighting and shadows with animated wave highlights. `Tidegame.cs` maps pointer positions to board cells via the orthographic camera and a plane.
- Local Unity PlayerPrefs store only the best turn count per bay. These restore deliveries, flags, par awards and the next unfinished island. Current moves, replay tracks, the no-hints seal and control settings last for the session.

## Build and test

Use Unity 6000.6.6f1 with Web and Windows build support. Open `Assets/Scenes/Tideglass.unity` and press Play. For the portable logic tests install the .NET 11 SDK.

```powershell
dotnet run --project Checks/Checks.csproj -c Release
unity build . --target WebGL --execute-method TideBuild.Web --no-tail
./Web/Publish.ps1
unity build . --target StandaloneWindows64 --execute-method TideBuild.Desktop --no-tail
```

With the Unity CLI installed, close the editor before running the build commands. Alternatively choose the two build entries under **Tideglass** in the editor. The web publishing script puts the loader and four generated files into `dist/`. Serve that directory over HTTP. The desktop executable is `Builds/Windows/Tideglass.exe`.

The C# checks cover all 36 puzzles with 49,072 assertions. The [Play Mode check](Checks/Editor/PlayerReview.cs) runs all three voyages and the replay viewer through the live game methods. [Build and lighting notes](BUILD.md) describe the scene and verification.

For a Windows release, [stage a clean build with PowerShell 7](BUILD.md#preparing-a-windows-release) and run `./Checks/Package.ps1 -Smoke` in the staged project. The command checks the diagnostic path and every archive entry, extracts the game and runs the player checks. It refuses to overwrite an existing ZIP.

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
