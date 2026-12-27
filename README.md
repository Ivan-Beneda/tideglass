# Tideglass

Turn the flower wheel at the centre of a dry garden. It moves a quarter-turn clockwise. Four neighbouring canals move the other way. One turn can send water through the whole island or cut off the last flower.

**Tideglass 1.4** has four voyages and 48 puzzles, from the first 3 × 3 inlet to an island with 18 interlocking flower wheels. Follow the post boat, open one-way gates, light beacons and collect twelve botanical drawings. The same Unity C# game runs on Windows x64 and the web, in English and Slovak.

![A low island of glazed canals, brass wheels and running water at Orchid court.](docs/gardens.webp)

[Open the demo](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass&lang=en) · [Slovenská verzia](https://ivan-beneda.vezen.chatgpt.site/?p=tideglass) · [Portfolio source](https://github.com/Ivan-Beneda/portfolio)

[Start in Gardens](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=gardens&bay=1) · [Prvý lupeň po slovensky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=gardens&bay=1) · [Field guide / Sprievodca](docs/gardens.md) · [Art and interaction notes](docs/atelier.md)

[Keepers in English](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=1) · [Strážcovia po slovensky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=keepers&bay=1) · [Field guide and test notes](docs/keepers.md)

![Sun and moon water follow separate paths around Home waters in the Keepers voyage.](docs/gardens-post.webp)

[Play High tide](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=tide) · [Príliv po slovensky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=tide) · [Mechanics and playtest notes](docs/challenges.md)

[Download the Windows x64 build](https://github.com/Ivan-Beneda/tideglass/releases/latest) and extract the complete ZIP before starting `Tideglass.exe`.

## Vyskúšaj si Záhrady

Na mape vyber **Záhrady** a ostrov **Prvý lupeň**. Ťukni na červený kvet uprostred. Otočí sa doprava a bočné kanály doľava. V siedmej záhrade skús modrý kvet. Zapojí kanály v rohoch. Po každom vyriešenom ostrove nájdeš v herbári ďalšiu kresbu.

Prvé stlačenie **H** označí vhodný ťah. Druhé zobrazí skúšku. **Enter** ju vykoná, **Esc** ju zruší. Úlohu môžeš dokončiť ľubovoľným platným riešením. **L** otvorí mapu, **J** lodný denník, **G** väčšie písmo, **A** herbár alebo Mirinu poštu. [Ovládanie v oboch jazykoch](PLAY.txt)

## Try it

- Click or tap a tile to turn it clockwise. The source and fixed tiles stay in place.
- Move the selection with the arrows and rotate with **Space** or **Enter**. **Z** undoes a move. **R** twice restarts an unfinished attempt.
- The shell or **H** marks a suggestion. Press it again to preview one move. Watch the water, then confirm with **Enter** or cancel with **Esc**. Asking for a hint counts as help, even if you cancel.
- The first puzzle takes two turns. In the top row, turn the centre tile and then the right corner. Try the next island without a hint.
- Select the island name or press **L** for the chart. **T** changes voyages, **Enter** opens a bay and **Q** and **E** visit neighbours. In *High tide*, turn one A to see its partner swing with it.
- Try *Keepers*. Join sun to sun and moon to moon. Pink stripes mean the watercourses mixed. In [The sluice](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=4), a pipe can look connected while the arrow points upstream. Turn the gate twice.
- Choose *Gardens*. Red four-petal wheels drive adjacent canals. Blue diagonal wheels engage the corners. The chart draws each island from its current canals. **A** opens the herbarium on this voyage and Mira’s mail in *Keepers*.
- Open the log with **J**. Choose **C** for an overhead view, **V** to reduce motion, **F** to switch languages, **G** for larger type and **M** for sound. On narrow screens the book contains all five settings.
- Press **P** to watch the route. Step back or forward with the arrow keys, pause with **Enter** and return to your board with **Esc**. Your turns and undo history stay intact.

[Strážcovia a ovládanie](docs/keepers.md#slovensky) · [One-way gate on a phone](docs/gardens-gate.webp) · [Island chart](docs/gardens-atlas.webp) · [Earlier island art](docs/preview.webp) · [High tide](docs/challenges.md)

## How it works

- `Assets/Tideglass/Canals.cs` represents ports with four bits and checks opposite ports before flooding a neighbour. The first two voyages use seeded spanning trees to provide reachable reference layouts. The turn counter compares against that reference.
- `KeeperRoutes.cs` holds twelve hand-authored pairs of watercourses. A flood from each spring checks flow direction, mixtures and lighthouse identity.
- `GardenRoutes.cs` defines twelve irrigation networks. A flower drives a set of side or corner contacts. A second flower can engage the same channel from another direction.
- `Islands.cs`, `Ceramics.cs`, `GardenCoast.cs`, `CoastMesh.cs` and `Harbour.cs` build the glazed islands, rills, gardens, houses, cutter, mill, terns, lighthouse and palms. The mill speeds up as water reaches the bay.
- `Voyage.cs` keeps separate boards and undo stacks. The replay viewer runs on a separate board. `WebStatus.cs` reports the selected tile, directions and progress to the browser’s live region.
- `Resources/Coast.shader` combines URP lighting and shadows with animated wave highlights. `Tidegame.cs` maps pointer positions to board cells via the orthographic camera and a plane.
- `LocalVoyage.cs` saves board commands with Unity PlayerPrefs. Existing best counts still restore deliveries, flags and par awards. Each active run and saved solution can retain up to 1,024 commands, including enough information to restore undo and earned seals. Settings and records are local to the player or browser profile. See [save rules](docs/gardens.md#local-progress).

## Build and test

Use Unity 6000.6.6f1 with Web and Windows build support. Open `Assets/Scenes/Tideglass.unity` and press Play. For the portable logic tests install the .NET 11 SDK.

```powershell
$stage = Join-Path (Split-Path $PWD) 'tide-review'
./Checks/Stage.ps1 -Destination $stage -Review
dotnet run --project (Join-Path $stage 'Checks/Checks.csproj') -c Release
unity build $stage --target StandaloneWindows64 --execute-method TideBuild.Desktop --no-tail
unity build $stage --target WebGL --execute-method TideBuild.Web --no-tail
& (Join-Path $stage 'Web/Publish.ps1')
```

Use a new, short stage path and close its editor before the builds. The stage keeps target-specific URP changes outside the source checkout. The WebGL shell and four generated files go in the stage’s `dist/`. Serve that directory over HTTP. The desktop executable is `Builds/Windows/Tideglass.exe` in the same stage. The two editor build entries are under **Tideglass**.

The C# checks cover all 48 puzzles with 63,228 assertions. The [Play Mode check](Checks/Editor/PlayerReview.cs) exercises all four voyages, previews and the replay viewer through the live game methods. [Build and lighting notes](BUILD.md) describe the scene and verification.

For a Windows release, [stage a clean build with PowerShell 7](BUILD.md#preparing-a-windows-release) and run `./Checks/Package.ps1 -Smoke` in the staged project. The command checks the diagnostic path and every archive entry, extracts the game and runs the player checks. It refuses to overwrite an existing ZIP.

After preparing the local WebGL files, open a shell at the root of your stage. Optional browser checks use Node.js 24 and Playwright.

```sh
cd Web
npm ci
npx playwright install chromium
npm test
npm start
```

Open [the local game](http://127.0.0.1:4212/?lang=en). Set `CHANNEL=msedge` to test an installed Edge browser. The browser suite accepts a public portfolio origin in `QA_BASE`. Use `FULL_VOYAGE=1` to also play all 1,100 reference turns with real browser keys and reopen both collections after a reload. The shipped game has no Node.js runtime dependency.

## Scope

Hint moves restore one known solution. Another valid orientation can take fewer moves, so par is a reference. A browser needs WebGL 2 and sufficient memory for Unity. The Windows build is x64.

The art sources, font preparation steps and credits for the Fraunces and Figtree adaptations are in the [workshop notes](docs/atelier.md#type-and-licences). Both fonts retain their SIL Open Font License notices.

Part of Ivan Beneda’s December 2026 portfolio, developed with AI assistance.
