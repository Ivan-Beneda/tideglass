# Water, clay and a pilot’s book

Tideglass 1.4.0 · Design notes and references · 27 December 2026

[Play the first flower](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=gardens&bay=1) · [Prvý lupeň](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=gardens&bay=1) · [Source and build record](../BUILD.md)

## Odkiaľ priteká voda

Verzia 1.3 zobrazovala počet zavlažených dielov a ťahov v dvoch samostatných ukazovateľoch nad hracou plochou. Teraz stačí sledovať drážku. Z okraja napojeného na prameň vychádzajú krátke biele čiarky. Voda postupuje po jednotlivých vetvách. Tmavá keramika zostáva suchá. Pri obmedzenom pohybe zostanú viditeľné zaplnené drážky, tvary kvetov a smerové značky na stavidlách.

Na mape má každý ostrov svoju vlastnú sieť kanálov. Do denníka sa zmestili pravidlá, tri pečate, záznam a nastavenia. Pečať za hru bez nápovedy môžeš získať aj pri ďalšom pokuse. Poloha mušle pod ostrovom sa nemení. Pri malej šírke obrazovky ostanú navrchu ciferník, názov ostrova a kniha. Zvuk a jazyk nájdeš v knihe spolu s pohľadom zhora, veľkosťou písma a obmedzením pohybu.

Vľavo je verzia 1.3, vpravo 1.4. Ide o zodpovedajúce stavy skutočnej hry v prehliadači.

![Palmový ostrov, mapa, Suchý dok, denník a Mirina pošta pred zmenou a po nej.](atelier-web.webp)

## A move the player can inspect

A useful question at the water’s edge is “What will turn if I touch this wheel?” Every garden has just one kind of action. The side contacts come first. The seventh island deliberately returns to a single move on a larger board to teach the diagonal contacts. The last garden combines both kinds across 18 wheels. A shared channel can move twice. The second move can undo the first change.

Three pieces of reading informed the pacing. The [Game Developer interview on an island puzzle game](https://www.gamedeveloper.com/game-platforms/the-relaxing-open-world-puzzle-design-of-i-a-monster-s-expedition-i-) discusses traversal, story and a relaxed pace. [Patrick Traynor’s GDC session description](https://www.gdcvault.com/play/1034415/System-Centric-Puzzle-Design-in) discusses iterating on puzzle systems. [The Philosophy of Puzzle Design](https://www.gamedeveloper.com/design/the-philosophy-of-puzzle-design) considers how presentation shapes the experience. Tideglass keeps every island accessible from the chart, separates the two flower lessons and lets a player inspect a turn before committing to it.

[GardenRoutes.cs](../Assets/Tideglass/GardenRoutes.cs) lays out twelve channels as paths and branches. A second sequence places and winds each wheel. A hub must have a four-step orientation cycle and at least one usable contact. The same contact function controls the real move, the little brackets around its neighbours, undo and replay. [Canals.cs](../Assets/Tideglass/Canals.cs) computes a forecast on an independent board. The camera can show the forecast while the live turn count, replay and record stay intact.

The first hint marks the run as assisted. Previewing that hint costs no turn. A player can reset even before the first turn to begin another attempt. The [route guide](gardens.md) explains the seven-turn crossing in Orchid court and shows why a move with no immediate gain can still be worthwhile.

## Shape, glaze and daylight

The [gardens of Villa d’Este](https://whc.unesco.org/en/list/1025/) and the [Madeira levadas on Portugal’s UNESCO tentative list](https://whc.unesco.org/en/tentativelists/6230/) gave two useful references for the landscape. Look for the height changes in the first and the narrow water channels in the second. The Met’s [catalogue on Italian maiolica](https://www.metmuseum.org/met-publications/maiolica-italian-renaissance-ceramics-in-the-metropolitan-museum-of-art) informed the cream glaze, planted corners and cobalt linework. The game builds its own island arrangements, meshes and drawings in code. The references contributed no pictures, level layouts or models.

- [Ceramics.cs](../Assets/Tideglass/Ceramics.cs) constructs clay bases, rounded elbows, branching basins, narrow rims, corner rivets and the brass flower bearings. The water surface and the channel share a profile. Rounded channels can meet the next tile without a visible step.
- [GardenCoast.cs](../Assets/Tideglass/GardenCoast.cs) builds a coastal shelf, cypresses, flowering shrubs, lemon trees, domed buildings, channels and aqueducts. The static architecture shares a mesh. Moving pieces, wildlife and water stay separate.
- [Islands.cs](../Assets/Tideglass/Islands.cs) fits the real projected board corners between the current header and lower controls. On a turn it updates the water graph immediately and times the visible wave by distance. Undo recalculates those timings.
- [Coast.shader](../Assets/Tideglass/Resources/Coast.shader) uses the URP main light and ambient probe. The glaze, foam and channels use different surface responses. Marker placement follows the wet branch. Existing choices of morning sun, hard shadows and Trilight ambient lighting survive the upgrade.

The source scene, quality profiles and Editor version stay in place. The visible models are built at runtime. Unity’s [URP lighting methods](https://docs.unity.com/en-us/engine/6000.6/manual/materials-and-shaders/shaders/writing-custom-shaders-urp/use-built-in-shader-methods/lighting), [ambient lighting](https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting-light-sources/lighting-ambient-light), [shadow costs](https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting/shadows-in-urp/shadows-optimization) and [volume system](https://docs.unity.com/en-us/engine/6000.6/manual/post-processing-and-full-screen-effects/urp/volumes-landing-page/volumes) were checked against the running scene.

![Windows camera renders before and after. The starting island, linked puzzle, one-way gate and solution show the physical changes below the interface.](atelier-windows.webp)

The left column comes from an isolated 1.3 project with a camera export added for review. The right column comes from the 1.4 player. A hidden window provided no usable desktop framebuffer. The opt-in check uses [RenderPipeline.SubmitRenderRequest](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/rendering/renderpipeline/submitrenderrequest) and exports the camera image. IMGUI is absent from both columns. The Editor and WebGL captures show the actual interface.

## From a pointer to a channel

The existing [fixed IMGUI layout](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-layout) could follow the same geometry used by the game’s pointer picker. [TideChart.cs](../Assets/Tideglass/TideChart.cs) converts [Screen.safeArea](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/screen/safearea) to canvas units and places the title, shell, meter and buttons. The repaint pass handles captions, decorative textures and shape markers. The Input System reads touch, mouse, keyboard and controller in the game update. A press and release must name the same target. This keeps a click on the chart from rotating a canal underneath it.

[Archipelago.cs](../Assets/Tideglass/Archipelago.cs) samples the actual ports and water state into twelve reusable miniature maps. The chart has three columns in a narrow layout and four across a wider one. The log and [herbarium](../Assets/Tideglass/Herbarium.cs) are two pages of the same book. The six settings cells hold motion, view, text size, sound, language and replay.

The [custom IMGUI controls](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-customization) use a display face and a reading face rasterised at the current pixel size. Larger type requests an 18% increase. Long titles and constrained button legends scale to fit. The browser has separate focus feedback. The loading scene includes a visible progress indicator and a retry button that can receive normal browser focus.

### Small displays and different senses

- The [Game Accessibility Guidelines on colour](https://gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-colour-alone/) and [Xbox guideline 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) informed the sun, moon, paired letters, stripes and + / × petals. A player can inspect the selected wheel’s actual contacts.
- [Xbox guideline 109](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/109) informed the one-move prompt and follow-up in the book. [WebStatus.cs](../Assets/Tideglass/WebStatus.cs) reports coordinates, directions, current flow, pending changes, available contacts, collections and settings through the web live region.
- The [W3C target-size explanation](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) was used as a design reference. The flower icon also responds via its entire tile. In a 320 × 502 CSS-pixel play area the two side controls have hit regions of about 88 × 70 pixels each. The shell uses about 94 × 84 pixels.
- The first small-screen pass placed light labels over moving water. The release puts dark type on separate brush strokes. A [browser regression check](../Web/browser.mjs) samples the centres of Undo and Reset over nine captured states. The darkest and lightest sample groups use the 5th and 95th percentiles of relative luminance. Their measured ratios ranged from 12.64 to 12.95 in those particular frames. This is a local visual check. Accessibility conformance, physical phone use, hardware controllers and screen-reader operation remain unverified.

[Portrait Editor comparison](atelier-editor.webp) · [Phone play and controls](gardens.md#skúška-bez-ďalšieho-ťahu)

## Type and licences

The [Fraunces project](https://github.com/undercasetype/Fraunces) by the Fraunces Project Authors supplies the title face. [Figtree](https://github.com/erikdkennedy/figtree) by the Figtree Project Authors supplies the labels. Both use the SIL Open Font License 1.1. The source ships the [Fraunces notice](../Assets/Tideglass/Resources/GardenDisplay.txt) and [Figtree notice](../Assets/Tideglass/Resources/GardenText.txt). The Windows ZIP includes readable copies in `LICENSES`. Both player builds also include the notice files as Unity Resources.

The optional [font tool](../Checks/Type.py) takes local Fontsource variable packages for Fraunces 5.3.2 and Figtree 5.3.1. It instantiates weights 635 and 610, merges Latin and Latin Extended, renames the results GardenDisplay and GardenText, verifies Slovak glyphs and preserves both notices. The optional [gouache drawing code](../Checks/Gouache.mjs) produces the shell, chart ground, paper, markers and botanical drawings. The checked-in files suffice for both player builds.

To reproduce the art in fresh directories use Node 24 with sharp 0.35.4 and Python with fontTools 4.69.1 and Brotli. Supply a local `@fontsource-variable` folder containing the two packages. Keep generated review copies outside the game’s Assets folder.

```powershell
node Checks/Gouache.mjs $newArtworkFolder
python Checks/Type.py $fontsourceFolder $newTypeFolder
```

All external reading above was consulted on 27 December 2026. The GDC reference is to the session description.
