# Keepers · Strážcovia

Third voyage, introduced in Tideglass 1.3. The controls and save rules below include changes in 1.4. [Gardens / Záhrady](gardens.md) · [Current interface / Aktuálny vzhľad](atelier.md)

Mira’s post boat has twelve calls to make before she can go home. Each bay has two springs and two lights. A sun belongs to a sun, a moon to a moon. Join the wrong channels and the water picks up pink stripes. Even a perfectly wired bay can have a gate facing the wrong way.

[Open the first delivery](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=1) · [Try the first gate](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=4) · [Start with an overhead view](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=en&mode=keepers&bay=4&view=top&motion=reduce)

![The last delivery, six turns before the reference solution. Two watercourses wrap around one another.](gardens-post.webp)

[The same crossing in version 1.3](keepers-route.png)

## Slovensky

[Prvá zásielka](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=keepers&bay=1) · [Stavidlo](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=keepers&bay=4) · [Suchý dok](https://ivan-beneda.vezen.chatgpt.site/play/tideglass/?lang=sk&mode=keepers&bay=5)

1. Ťukni na kanál. Otočí sa o štvrť otáčky doprava. Pevný diel spoznáš podľa tmavých nitov v rohoch.
2. V plavbe **Strážcovia** priveď vodu zo slnečného prameňa k slnečnému majáku. Mesiac spoj s mesiacom. Vodu potrebujú aj slepé ramená. Ružové pásiky znamenajú, že sa voda zmiešala.
3. Na štvrtom ostrove skús dvakrát otočiť stavidlo v hornom rade. Koryto bude vyzerať rovnako ako na začiatku, no šípka už pustí vodu správnym smerom.
4. Od siedmeho ostrova sa vrátia dvojice. Otočením jedného A otočíš aj druhé. Ťah sa dá naraz vrátiť.
5. Otvor knihu a ťukni na **Mirinu poštu**. Ktorýkoľvek list ťa zavedie na príslušný ostrov. Za každú dokončenú trojicu pribudne pri veľkom majáku prístavná vlajka.

| Činnosť | Klávesnica | Dotyk |
| --- | --- | --- |
| Výber a otočenie | Šípky, Enter alebo medzerník | Ťukni na kanál |
| Mapa a zmena plavby | L, T alebo Shift + T | Názov ostrova a záložka plavby |
| Predchádzajúci a nasledujúci ostrov | Q a E | Vyber ho na mape |
| Nápoveda, skúška | H raz, H znova | Mušľa, potom opäť mušľa |
| Späť a reštart | Z, R | Šípky vedľa mušle |
| Denník a pošta | J, A | Kniha a obálka |
| Záznam | P, potom vľavo, vpravo, Enter | Záznam v denníku |
| Pohľad zhora, obmedzenie pohybu | C, V | Pohľad a Pohyb v denníku |
| Zvuk, jazyk a väčšie písmo | M, F, G | V denníku |
| Zavrieť | Esc | Krížik |

Na menšej obrazovke skús pohľad zhora. Všetkých 48 ostrovov je prístupných od začiatku. Po výhre ťa tlačidlo **Ďalej** zavedie k najbližšiemu nedokončenému ostrovu. Ak sa vrátiš na vyriešený ostrov, tlačidlom **Odznova** spustíš ďalší pokus.

![Stavidlo otočené proti prúdu](gardens-gate.webp)

[Stavidlo v pôvodnom rozhraní 1.3](keepers-gate.png) · [Výber zásielky v denníku 1.3](keepers-mail.png)

## Four legs of the trip

| Chapter | Calls | Introduced here | Reference turns |
| --- | --- | --- | --- |
| The post boat | Two lanterns, Headwind, Tangled lines | Separate two streams and match both lights | 2, 4, 7 |
| Tide mills | The sluice, Dry dock, Upriver | Reverse a one-way lock, separate contaminated water, turn a gate around a bend | 2, 8, 12 |
| Signal coast | Signal flags, Salt market, Amber quay | Rotate linked islands, sometimes with a gate on either end | 15, 20, 24 |
| Homeward | Star clock, Night watch, Home waters | Trace long branches, four pairs of flags and up to ten gates | 33, 43, 48 |

The ship’s log shows seals for a clear, a clear without hints and a clear within the reference count. These goals can be met on separate attempts. A gold marker appears after all three. Hint use stays attached to an attempt through undo. Start over for a clean attempt.

Open the replay viewer with **P**. It uses the shortest saved solution or, if there is none, the moves so far. Use the left and right arrows to inspect each turn. Enter starts or pauses playback. Reduced motion starts playback paused. Escape returns to the original board, including its undo stack.

![Version 1.3, halfway through a two-turn replay. The moon current now reaches its light. The next tile is outlined in gold.](keepers-replay.png)

### What survives a restart

The local record for each bay is its best turn count. Records also restore completed deliveries, pennants and the par seal. Version 1.4 also restores runs, solutions, the no-hints seal and controls. Each stored run or replay can hold 1,024 commands. A normal launch can resume your last unfinished board. A link to a voyage selects its first unfinished bay unless a specific bay is requested. Every bay remains available on the chart. The browser respects the system motion preference when no explicit choice is stored or linked. [Details and limits](gardens.md#local-progress)

The browser and Windows game have separate local storage. Browser storage depends on the site and browser profile. Clearing it loses those local records. The game has no account requirement or remote leaderboard.

## Inside the route

- [The twelve courses](../Assets/Tideglass/KeeperRoutes.cs) are written as paths. Columns increase eastward from A, rows increase southward from 1. The first leg runs from a spring to its beacon. Each later leg starts at an existing tile and adds new islands.
- Each bit in the four-bit port mask stands for a compass direction. A sluice has a separate inlet mask. A straight canal repeats after two turns, a straight sluice after four. The signal validator checks the complete rotational period before coupling two islands.
- The queue carries a tile and a spring identity. A tile can receive each identity once. The second arrival propagates that mixture through its branch, regardless of which spring visited first. A blocked gate, a mixed current or a mismatched light prevents a win. The nearest passing wave drives the visual fill delay.
- A win requires water on every island and zero leaks. Hints follow a known construction. The reference turn count describes that construction and other valid solutions can exist.
- [Voyage](../Assets/Tideglass/Voyage.cs) keeps one undo stack per bay and runs the viewer on an independent board. [Harbour](../Assets/Tideglass/Harbour.cs) builds the mill, wheel, cutter, dock and terns from geometry. The bird tips flex in the vertex shader. Turning a tile lifts and tucks its sides so the square deck clears neighbouring channels.

### Interface and feedback

The first phone review made the four-way gate symbols hard to read on a six-by-six grid. The next pass added high-contrast arrows and a close overhead camera. A further pass reserved space for the tip bar in landscape and put the numbered deliveries under a dedicated envelope in the book. Each card opens its own island without losing work elsewhere.

The moon, sun, double rings, stripe pattern and arrows give each water state a visual cue. Sound starts muted on a fresh profile. Six short procedural effects cover a turn, a victory, the gate latch, the water surge, contamination and a newly lit beacon. The browser also reports the selected coordinate, open ports, gate inlet, wet state and result to a polite live region. These are supplementary cues. Hardware screen-reader and physical controller testing remain separate checks.

### References consulted on 27 December 2026

Unity 6000.6 documents [fixed IMGUI layout](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-imgui/gui-layout), [browser plug-ins](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/interactingwithbrowserscripting/web-interacting-browser-js), [local PlayerPrefs](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/playerprefs) and [one-shot effects](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/audiosource/playoneshot). [Xbox Accessibility Guideline 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) informed the use of shapes alongside colour. [MDN’s status role](https://developer.mozilla.org/en-US/docs/Web/Accessibility/ARIA/Reference/Roles/status_role) informed the browser announcements.

[Build and verification](../BUILD.md) · [Earlier High tide mechanics](challenges.md) · [Project](../README.md)
