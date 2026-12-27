# Tideglass on two targets

Tested on 12 December 2026 with Unity 6000.6.6f1, Universal Render Pipeline 17.6.0 and Input System 1.20.0. Both targets build from the checked-in scene. The sample scene and editor caches are unnecessary.

[Version 1.2, tested on 18 December 2026](docs/challenges.md) adds a second voyage on the same editor, scene and lighting settings. The shader takes its reef radius from the running level.

[Version 1.3, Keepers](docs/keepers.md) adds a third voyage on Unity **6000.6.6f1**. The project keeps the existing scene, lighting, original level seeds and the first two sets of record keys. The new watercourse, progression and viewer logic is shared by the Windows and WebGL builds.

## Light and colour

The brief is a sunny chain of small islands with clear readable water. A moving puzzle needs illumination that follows the pieces. One real-time directional light casts hard shadows. There are no baked lightmaps. The camera uses orthographic projection and includes layer zero. A teal sea separates sand, leaves and amber channel rims.

| Setting | Value |
| --- | --- |
| Project colour space | Linear |
| Scene light | Sunrise over the channel, rotation (49°, 134°, 0°) |
| Key | Temperature 5350 K, intensity 1.38 |
| Shadows | Hard, strength 0.70, bias 0.04, normal bias 0.21 |
| Ambient | Trilight, cool sky, blue-grey horizon and ground |
| Web | Mobile_RPAsset, main light shadows, 1024 map and 50-unit shadow distance |
| Desktop | PC_RPAsset |
| Camera | Orthographic, HDR disabled, no scene post-processing volume |

Adjust the light in `Assets/Scenes/Tideglass.unity`. Temperature controls warmth, intensity affects the shaded islands, and the water pass has its own highlights in `Assets/Tideglass/Resources/Coast.shader`. Check the legibility of fixed rocks and the yellow hint marker in both quality profiles after a change. The generation defaults live in `Assets/Editor/TideBuild.cs`. The generator refuses to replace an existing scene.

## Release checks for 1.3.0

Review date 27 December 2026. A short disposable project path avoids the Windows path limit inside long URP package filenames. The two targets were built separately with Unity CLI 1.4.0 and the pinned Editor. The WebGL build rewrote two screen-space ambient occlusion entries in the runtime list of the staged URP global settings. Keep the original desktop settings in the source checkout. Keep generated compiler settings, logs, provenance files and diagnostic folders in the build workspace.

1. Run `dotnet run --project Checks/Checks.csproj -c Release`. All 49,072 assertions passed, covering each of the 36 routes, 480 randomized attempts on Keepers islands, replay scrubbing, seal rules, route wrapping and delivery progress. The original 24 reference move sequences match the 1.2 source.
2. In an isolated batch Editor copy, open `Assets/Scenes/Tideglass.unity` in Play Mode and run the [review script](Checks/Editor/PlayerReview.cs). The script deliberately rebuilds runs and refuses to run outside batch Editor Play Mode. It cleared all 36 boards in 945 reference turns, replayed and rewound the courses, checked the four pennants and read six non-silent effect clips. Peak sample magnitudes ranged from 0.106 to 0.224. The Console had zero errors and zero warnings after the run.
3. For visual review, capture the **screen** Game view at its actual aspect ratio. The first review checked the two streams, sluice and final bay at phone sizes. Enlarging the arrows and adding overhead view improved the 6 × 6 board. The next review checked the four mail chapters, safe areas and the markers on played boards. The final in-game check included all four raised pennants.
4. The Windows x64 check ran the extracted 1.3.0 player. The game logged `Tideglass player check passed levels 36/36` and exited with code 0. The check stepped through each replay and exercised the in-game viewer in manual mode on the final course. The check opened Mira’s mail after verifying all four pennants. All 187 members matched their source files. The archive scan found no local profile path and the game assembly used the neutral diagnostic root.
5. The [browser checks](Web/browser.mjs) run the WebGL export with fresh browser storage for each scenario. All 11 scenarios passed in Edge using mouse, keyboard and emulated touch. The suite covered 320, 375, 390, 840, 1,200, 1,280 and 1,440 CSS pixel widths. It opened the envelope by touch, switched chapters, solved all 48 steps of Home waters, stepped through replays, restored a saved delivery after reloading and checked the loader’s retry button. Physical phones, gamepads and screen readers remain untested. Set `CAPTURE` to an empty folder to save the unmodified gameplay frames. Run the privacy check on the whole web export, including the three decompressed payloads.

```powershell
./Web/Publish.ps1
./Checks/Privacy.ps1 -Web ./dist
$env:CHANNEL = 'msedge'
$env:CAPTURE = Join-Path $PWD 'Web/captures'
npm --prefix Web ci
npm --prefix Web test
```

A typical review session uses the following commands. Set `$stage` to a disposable copy that includes the `Checks/Editor` folder. This is separate from the minimal release copy produced below.

```powershell
unity open $stage --batchmode --until-ready
unity command scene open --project-path $stage -- --path Assets/Scenes/Tideglass.unity
unity command editor.playmode set_run_in_background --project-path $stage
unity command editor.playmode start --project-path $stage
unity status --project-path $stage --until-ready
unity command job wait --project-path $stage -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10
unity command script eval --project-path $stage -- --file Checks/Editor/PlayerReview.cs --timeout 150000
unity command console status --project-path $stage
unity command editor.playmode stop --project-path $stage
unity status --project-path $stage --until-ready
unity command editor.playmode set_run_in_background --project-path $stage -- --enabled false
unity close $stage --if-saved
```

## Earlier verification

- Queried the active camera, light count, type, temperature, intensity and ambient mode in the editor. Entered and exited Play Mode. Fixed a disposal-order error when the island hierarchy unloaded ahead of the camera and repeated the check.
- Built again from a fresh copy of the public sources. Both WebGL and Windows x64 targets returned success. The Unity CLI log included an initial licensing-client diagnostic, followed by successful entitlement resolution.
- Loaded the web player in Edge at 1100 and 360 CSS pixels. Completed Palm Key in two moves, opened Lemon Bay, and tested the touch hint in portrait. [Version 1.1](docs/ui.md) adds a separate flow and turn meter below the island selector in portrait and a two-column chart. The earlier WebGL checks include widths of 320, 390, 840, 1,200 and 1,440 CSS pixels.
- The standalone puzzle checks do not need Unity. They exercise the same file the player uses. The checks do not measure graphics performance.

## References

The Unity 6.3 manuals below document the workflow used as a baseline. Actual project values were read in the installed 6.6 editor.

- [Lighting workflow](https://docs.unity3d.com/6000.3/Documentation/Manual/lighting-configuration-workflow.html)
- [Choose the active render pipeline](https://docs.unity3d.com/6000.3/Documentation/Manual/srp-setting-render-pipeline-asset.html)
- [Light component in URP](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/light-component.html)
- [Shadow configuration](https://docs.unity3d.com/6000.3/Documentation/Manual/shadow-configuration.html)

Local workflow references were Unity CLI project, editor, build and test commands, plus the Unity Pipeline documentation for scripts, scenes, runtime, build and compilation, and editor lifecycle and observability.

## Preparing a Windows release

The C# compiler records the location of its symbol file inside the player assembly, even when the symbol file is left out of the archive. Stage a release copy with a short, unused directory name before building. PowerShell 7 runs the checks. The Unity CLI reads the pinned editor version from the staged project.

```powershell
$stage = Join-Path (Split-Path $PWD) 'tide-release'
./Checks/Stage.ps1 -Destination $stage
unity build $stage --target StandaloneWindows64 --execute-method TideBuild.Desktop
& (Join-Path $stage 'Checks/Package.ps1') -Smoke
./Checks/Privacy.ps1 -Archive (Join-Path $stage 'Builds/Tideglass-Windows-1.3.0.zip')
```

Staging copies the project sources and writes the compiler's [PathMap option](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/advanced#pathmap) in that copy only. Its neutral root is `/_/Tideglass`. The Windows packager also writes a sibling `.zip.sha256` file. Keep using the original checkout for interactive debugging. Packaging refuses a personal profile path in the game's CodeView record and verifies the bytes of every archive member.

## Windows player smoke test

Run `Tideglass.exe -tide-check -logFile tide-check.log` from the extracted Windows folder. The optional check loads and solves each scene in turn without changing best scores. In 1.3 the check expects 36/36 levels, replays each course and verifies the four harbour flags. The Windows check invokes gameplay methods in the shipping player. The launch flags `-tide-keepers -tide-island 4 -tide-sk -tide-still` open the first one-way gate in Slovak with reduced motion for a manual check. The [browser tests](Web/browser.mjs) drive pointer, keyboard and emulated touch input and can capture real WebGL frames. The tested x64 player returned exit code 0 and logged 24/24 levels in 1.2.0. In the first release, a D3D12 diagnostic about querying the info queue did not prevent the player from finishing.
