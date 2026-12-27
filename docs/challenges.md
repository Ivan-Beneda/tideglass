# High tide · Príliv

Second voyage, introduced in Tideglass 1.2. The pictures below document that release. [Current controls and saves / Ovládanie a ukladanie v 1.4](gardens.md) · [Current Windows build](https://github.com/Ivan-Beneda/tideglass/releases/latest)

[Play Twins](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=tide) · [Skús Dvojičky](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=tide) · [Windows 1.2 archive](https://github.com/Ivan-Beneda/tideglass/releases/tag/v1.2.0)

![Two marked A islands in a channel leading from a spring to a lighthouse](signals.webp)

Open the chart with **L** and choose **High tide**. Seven of the nine islands in *Twins* already have water. Turn either A. Both canals swing into place. Undo once to see what the connection changed. The next bay introduces B. By the last bay there are four coupled pairs and ordinary islands to reason about.

**Slovensky** · Na mape vyber Príliv. Na Dvojičkách stačí otočiť jediné A. Skús ťah vrátiť a otočiť dvojicu z opačného konca. V druhom zálive už nájdeš aj B. Všetky štyri plavby sú od začiatku otvorené a každá má vlastné rekordy.

## Why these pairs work

[Canals.cs](../Assets/Tideglass/Canals.cs) grows a spanning tree from a new seed. A pair connects two rotatable tiles of the same symmetry period. A straight canal repeats after two quarter turns. A bend, a dead end or a T-junction needs four. Each scramble rotates a pair together, once per pair. Its two tiles always have the same residual turn count relative to the reference solution.

For the player, either half produces the same transformation. The history records the chosen half so undo can restore the selection as well as rotate both tiles back. A hint can correct a tile at the wet frontier without losing synchronisation. Par counts the turns back to the constructed tree. A shorter valid arrangement may exist.

[Voyage.cs](../Assets/Tideglass/Voyage.cs) keeps 48 independent board slots in version 1.4, up from 24 when this voyage first shipped. Browsing the chart cannot move the player to a different bay until they confirm. Cancelling restores the original page. Classic islands retain the original local record keys. No leaderboard account or server is involved.

## Drawing the changes

- [Signals](../Assets/Tideglass/TideChart.cs) combine letters, enamel colours and a double highlight. The labels stay on the corner as the ceramic tray turns. They also receive pointer taps. [Xbox accessibility guideline 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) informed the use of distinct symbols and colour.
- [Islands.cs](../Assets/Tideglass/Islands.cs) turns both meshes together. A breadth-first traversal sets the distance of each wet cell from the spring. Newly connected cells fill in that order. The distance delay is capped at 410 ms on top of a 40 ms lead-in. A further move discards obsolete visual transitions.
- [The coastal shader](../Assets/Tideglass/Resources/Coast.shader) measures the distance to the canal deck and four reefs to place shallow water and foam. Small eagle rays flex their wings through a vertex displacement. A wake follows the heading of the boat. These cues distinguish the voyages even with the audio muted.

[Full chart](voyages.webp) · [Touch layout](phone-tide.webp) · [First bay](high-tide.webp) · [Controls and Unity references](ui.md)

## 18 December 2026 · release checks

| Surface | Check | Result |
| --- | --- | --- |
| C# / .NET 11 | All voyages, pair symmetry, exact undo and 480 seeded mistake-and-recovery runs | 15,353 assertions passed |
| Unity 6000.6.6f1 | Two visual passes in Play mode, chart switch, independent histories and undo | No console errors or warnings at exit |
| WebGL 2 / Edge | Five browser scenarios including first and second linked wins, touch emulation and recovery from a missing loader | 5 passed |
| Windows x64 | ZIP extraction, verification and automated play in the extracted executable | 187 members verified, 24/24 levels solved |

The first review exposed how easy it was for a badge to overlap the canal on a 6 × 6 board. The second moved the badges into the corners and added shallow-water cues. In batch mode Unity sometimes returned the last rendered screen. We checked frame advancement and verified the shipped interface independently through the browser canvas.

The checks do not measure frame rate on a low-end phone. Touch was emulated in Edge. No physical gamepad test was performed for this release. The Windows ZIP is unsigned. See [build commands](../README.md#build-and-test).
