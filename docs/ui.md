# Tideglass 1.2 · A field guide to the islands

[Slovenská hra](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk) · [Play in English](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en) · [Windows build](https://github.com/Ivan-Beneda/tideglass/releases/latest)

## Skús prvé dve minúty

Začni na Palmovom ostrove. Modrý prameň v rohu zásobuje tri polia z deviatich. Ťukni na horný prostredný diel a potom na pravý horný. Po dvoch otočeniach má voda cestu na všetky polia. Tlačidlom **Ďalej** otvoríš Záliv citrónov.

Stlač H a otoč zvýraznené pole. Klikni na názov ostrova, v mape vyber dvanásty ostrov a potom sa vráť. Pôvodný ťah aj možnosť vrátiť ho zostali zachované. Hra drží rozpracované úlohy v pamäti do zatvorenia. Lokálne sa ukladá iba osobný rekord na každom ostrove.

V lodnom denníku otvor **Príliv** a zvoľ **Dvojičky**. Ťukni na ktorékoľvek A. Oba kanály sa otočia spolu. Na ďalšej mape vyskúšaj A aj B. Ak sa potrebuješ vrátiť, jediné Z obnoví obidva ostrovy. [Podrobnosti a ukážky](challenges.md)

![Výber ostrovov s náhľadmi skutočných kanálov](chart.webp)

## Inputs

| Action | Mouse or touch | Keyboard | Standard controller |
| --- | --- | --- | --- |
| Select or rotate | Select a tile to turn it | Arrows select, Space or Enter turns | D-pad, south button |
| Open chart | Island name in the top left | L | Start |
| Change voyage | Islands or High tide tab | T | Right shoulder |
| Choose island | Select a chart entry | Arrows and Enter, Q/E cycle during play | D-pad and south button |
| Close chart | Cross | Escape or L | East button |
| Suggest a turn | Hint | H | West button |
| Undo a turn | Undo | Z | East button |
| Restart | Reset, then confirm | R twice | North twice |
| Toggle sound | Speaker | M | Use the on-screen control |
| Switch language | SK or EN | Use the on-screen control | Use the on-screen control |

A restart needs confirmation for an unfinished puzzle with at least one move. A completed puzzle restarts immediately. The mobile browser tests use emulated touch. Controller bindings use the Input System's button positions and still need a physical controller check.

## Code and scene

The existing runtime interface used fixed-layout IMGUI. Keeping the same renderer lets [Tidegame.cs](../Assets/Tideglass/Tidegame.cs) handle the Input System once. The hit test and draw pass share the same rectangles in [TideChart.cs](../Assets/Tideglass/TideChart.cs). Text is drawn at the target pixel size. A pointer must start and finish on the same target. Closing the chart consumes the click so the island below cannot turn.

[Voyage.cs](../Assets/Tideglass/Voyage.cs) keeps one puzzle instance for each visited island. Switching rebuilds the visible mesh from the stored port bits. Opening the chart generates small textures from the live water and port masks, including the preview of an unvisited island from its seed. A preview never changes a puzzle. The textures are reused on repaint and released on destruction.

The camera and the lighting in [Assets/Scenes/Tideglass.unity](../Assets/Scenes/Tideglass.unity) are unchanged. The application version in [ProjectSettings/ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset) is 1.1.0. No new Unity packages were required. [Web/index.html](../Web/index.html) adds the lighthouse illustration, progress and accessible retry. The Playwright and PNG dependencies under Web are development tools.

## Review on 12 December 2026

- Unity CLI 1.3.0 connected to the dedicated editor at version 6000.6.6f1. Input System 1.20.0, active input handler 1. The pre-edit console had zero errors and zero warnings. A backup of the scene and edited project files was made under the temporary project directory.
- Play mode verified the active controller, a suggestion, a turn, moving from island 1 to 7, returning to the same object and history, confirming a reset and opening the chart. The editor reported no compilation failure and no new console errors. Intermediate diagnostics included an unused hint flag while only the plain layout was present.
- [First themed pass](first-review.webp) introduced the navy panels, amber selection, separate water meter and two-column chart. The general tutorial came back while a hint was still highlighted.
- [Second themed pass](second-review.webp) kept the hint until the selection changes. The chart acquired live miniatures and more space below the header. The six-by-six island remained clear of the controls in a portrait Game view. The batch capture tool occasionally reused the last rendered frame. Frame advancement was checked, and the final interaction states were independently captured from the shipped WebGL build.
- In Edge the initial web panels were too light. The WebGL player now converts the tint for white panel textures to linear colour. The text, puzzle art and chart textures keep their original colour values. See the [completed board](solved.webp), [portrait chart](portrait.webp) and [320 px room](phone.webp).

## Verification

Run the commands in [README](../README.md). [Checks/Program.cs](../Checks/Program.cs) checks 15,353 assertions including all layouts, undo stacks, independent boards, invalid indices and reversible chart navigation. [Web/browser.mjs](../Web/browser.mjs) drives the real game through the canvas. Five scenarios cover the two-turn solution, undo, keyboard and pointer selection, a viewport change, touch selection of the last island, a 320 px display, turning a pair from either side, changing voyages, undoing a linked win and a failed loader with retry. Screenshot checks sample plain panel areas instead of mocking game state. Set CAPTURE to a local folder to save the PNGs.

[Checks/Package.ps1](../Checks/Package.ps1) packages the Unity player and verifies each archive member. The smoke check extracts the new archive and starts the unpacked executable with the existing opt-in test flag. The Windows player solved all 24 levels with exit code zero. This exercises the real engine and progression, with no synthetic user records. Unity's build logs included an initial licensing-client diagnostic followed by successful entitlement resolution and completed WebGL and Windows builds. The builds are unsigned.

## Documentation consulted for this version

- [IMGUI Controls](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-controls)
- [IMGUI Layout Modes](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-layout)
- [Customize IMGUI controls](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-customization)
- [GUI.DrawTexture](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/gui/drawtexture)
- [Color.linear](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/color/linear)
- [Input System gamepad support](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Gamepad.html)
