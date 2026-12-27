# Tideglass 1.4 · A field guide to the islands

[Záhrady / Gardens](gardens.md) · [Workshop and references](atelier.md) · [Exact build checks](../BUILD.md) · 27 December 2026

[Slovenská hra](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk) · [Play in English](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en) · [Windows build](https://github.com/Ivan-Beneda/tideglass/releases/latest)

## Skús prvé dve minúty

Začni na Palmovom ostrove. Modrý prameň v rohu zásobuje tri polia z deviatich. Ťukni na horný prostredný diel a potom na pravý horný. Po dvoch otočeniach má voda cestu na všetky polia. Tlačidlom **Ďalej** otvoríš Záliv citrónov.

Stlač H a otoč zvýraznené pole. Klikni na názov ostrova, v mape vyber dvanásty ostrov a potom sa vráť. Pôvodný ťah aj možnosť vrátiť ho zostali zachované. Od verzie 1.4 sa rozpracované úlohy, záznamy a nastavenia uložia aj po zatvorení hry. Každý záznam má [limit 1 024 ťahov](gardens.md#local-progress).

Na mape otvor **Príliv** a zvoľ **Dvojičky**. Ťukni na ktorékoľvek A. Oba kanály sa otočia spolu. Na ďalšej mape vyskúšaj A aj B. Ak sa potrebuješ vrátiť, jediné Z obnoví obidva ostrovy. [Podrobnosti a ukážky](challenges.md)

Dve stlačenia mušle ukážu skúšku. Na okrúhlom ciferníku a zlatej stuhe sleduj zmenu toku. Ťuknutím na stuhu ju potvrď alebo sa vráť cez **Späť**. V denníku nájdeš podrobný postup, nastavenia, Mirinu poštu počas plavby Strážcovia a herbár na plavbe Záhrady.

![Mapa po dokončení všetkých štyroch plavieb, s náhľadmi skutočných kanálov.](gardens-atlas.webp)

[Prvá verzia mapy](chart.webp)

## Inputs

| Action | Mouse or touch | Keyboard | Standard controller |
| --- | --- | --- | --- |
| Select or rotate | Select a tile to turn it | Arrows select, Space or Enter turns | D-pad, south button |
| Open chart | Island name on the central pennant | L | Start |
| Change voyage | One of four voyage tabs | T, Shift + T | Right shoulder |
| Choose island | Select a chart entry | Arrows and Enter, Q/E cycle during play | D-pad and south button |
| Close chart | Cross | Escape or L | East button |
| Suggest a turn | Shell | H | West button |
| Preview a suggestion | Shell again | H again | West again |
| Apply or cancel | Gold ribbon or shell | Enter or Escape | South or east |
| Undo a turn | Undo | Z | East button |
| Restart | Reset, then confirm | R twice | North twice |
| Open the log | Book | J | Left shoulder |
| Toggle sound | Speaker or log | M | D-pad left in the log |
| Switch language | SK or EN in the log | F | D-pad up in the log |
| Change view | Log | C | Right stick click or D-pad down in the log |
| Larger type | Log | G | D-pad right in the log |
| Reduce motion | Log | V | North in the log |
| Mail or herbarium | Log ribbon | A | Right shoulder in the log |
| Watch a run | Replay in the log or on completion | P | West in the log or on completion |
| Step through a replay | Arrows below the board | Left and right | D-pad left and right |

A restart needs confirmation for an unfinished puzzle with a move or a hint. A completed puzzle restarts immediately. The mobile browser tests use emulated touch. Controller bindings use the Input System's button positions and still need a physical controller check.

## Code and scene

The existing runtime interface used fixed-layout IMGUI. Keeping the same renderer lets [Tidegame.cs](../Assets/Tideglass/Tidegame.cs) handle the Input System once. The hit test and draw pass share the same rectangles in [TideChart.cs](../Assets/Tideglass/TideChart.cs). Text is drawn at the target pixel size. A pointer must start and finish on the same target. Closing the chart consumes the click so the island below cannot turn.

[Voyage.cs](../Assets/Tideglass/Voyage.cs) keeps one puzzle instance for each visited island. Switching rebuilds the visible mesh from the stored port bits. Opening the chart generates small textures from the live water and port masks, including the preview of an unvisited island from its seed. A preview never changes a puzzle. The textures are reused on repaint and released on destruction.

The saved [scene](../Assets/Scenes/Tideglass.unity) keeps its original illumination. The runtime camera now fits the projected corners around the title, shell and result area. [ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset) records application version 1.4.0. Unity stays at 6000.6.6f1. An earlier note on this page referred to 1.1.0 before the newer voyages shipped. [Web/index.html](../Web/index.html) draws the loading scene, progress and accessible retry. Playwright and PNG checks are development tools.

## Review on 12 December 2026

- Unity CLI 1.3.0 connected to the dedicated editor at version 6000.6.6f1. Input System 1.20.0, active input handler 1. The pre-edit console had zero errors and zero warnings. A backup of the scene and edited project files was made under the temporary project directory.
- Play mode verified the active controller, a suggestion, a turn, moving from island 1 to 7, returning to the same object and history, confirming a reset and opening the chart. The editor reported no compilation failure and no new console errors. Intermediate diagnostics included an unused hint flag while only the plain layout was present.
- [First themed pass](first-review.webp) introduced the navy panels, amber selection, separate water meter and two-column chart. The general tutorial came back while a hint was still highlighted.
- [Second themed pass](second-review.webp) kept the hint until the selection changes. The chart acquired live miniatures and more space below the header. The six-by-six island remained clear of the controls in a portrait Game view. The batch capture tool occasionally reused the last rendered frame. Frame advancement was checked, and the final interaction states were independently captured from the shipped WebGL build.
- In Edge the initial web panels were too light. The WebGL player now converts the tint for white panel textures to linear colour. The text, puzzle art and chart textures keep their original colour values. See the [completed board](solved.webp), [portrait chart](portrait.webp) and [320 px room](phone.webp).

## Verification on 27 December 2026

[Checks/Program.cs](../Checks/Program.cs) passed 63,228 assertions. [Web/browser.mjs](../Web/browser.mjs) passed 16 focused browser checks. The extra full voyage verified all 48 bays, 1,100 keyboard turns and reloading both collections. See the [build record](../BUILD.md#release-checks-for-140) for exact coverage, caveats and commands.

## Earlier verification of version 1.2

The application at that date passed 15,353 assertions including all layouts, undo stacks, independent boards, invalid indices and reversible chart navigation. [Web/browser.mjs](../Web/browser.mjs) drives the real game through the canvas. Five scenarios covered the two-turn solution, undo, keyboard and pointer selection, a viewport change, touch selection of the last island, a 320 px display, turning a pair from either side, changing voyages, undoing a linked win and a failed loader with retry. The earlier screenshot checks sampled plain panel areas. Current checks inspect colour variation, black frames and shader failures. Set CAPTURE to an empty local folder to save the PNGs.

[Checks/Package.ps1](../Checks/Package.ps1) packages the Unity player and verifies each archive member. The smoke check extracts the new archive and starts the unpacked executable with the existing opt-in test flag. The Windows player solved all 24 levels with exit code zero. This exercises the real engine and progression, with no synthetic user records. Unity's build logs included an initial licensing-client diagnostic followed by successful entitlement resolution and completed WebGL and Windows builds. The builds are unsigned.

## Documentation consulted for this version

- [IMGUI Controls](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-controls)
- [IMGUI Layout Modes](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-layout)
- [Customize IMGUI controls](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-customization)
- [GUI.DrawTexture](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/gui/drawtexture)
- [Color.linear](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/color/linear)
- [Input System gamepad support](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Gamepad.html)
