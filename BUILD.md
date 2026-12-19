# Tideglass on two targets

Tested on 12 December 2026 with Unity 6000.6.6f1, Universal Render Pipeline 17.6.0 and Input System 1.20.0. Both targets build from the checked-in scene. The sample scene and editor caches are unnecessary.

[Version 1.2, tested on 18 December 2026](docs/challenges.md) adds a second voyage on the same editor, scene and lighting settings. The shader takes its reef radius from the running level. Both targets build from the same five gameplay scripts and the geometry builder.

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

## Verification

- Queried the active camera, light count, type, temperature, intensity and ambient mode in the editor. Entered and exited Play Mode. Fixed a disposal-order error when the island hierarchy unloaded ahead of the camera and repeated the check.
- Built again from a fresh copy of the public sources. Both WebGL and Windows x64 targets returned success. The Unity CLI log included an initial licensing-client diagnostic, followed by successful entitlement resolution.
- Loaded the web player in Edge at 1100 and 360 CSS pixels. Completed Palm Key in two moves, opened Lemon Bay, and tested the touch hint in portrait. [Version 1.1](docs/ui.md) adds a separate flow and turn meter below the island selector in portrait and a two-column chart. The current WebGL checks include widths of 320, 390, 840, 1,200 and 1,440 CSS pixels.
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
```

Staging copies the project sources and writes the compiler's [PathMap option](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/advanced#pathmap) in that copy only. Its neutral root is `/_/Tideglass`. Keep using the original checkout for interactive debugging. Packaging refuses a personal profile path in the game's CodeView record and verifies the bytes of every archive member.

## Windows player smoke test

Run `Tideglass.exe -tide-check -logFile tide-check.log` from the extracted Windows folder. The optional check loads and solves each scene in turn without changing best scores. The tested x64 player returned exit code 0 and logged 24/24 levels in 1.2.0. In the first release, a D3D12 diagnostic about querying the info queue did not prevent the player from finishing.
