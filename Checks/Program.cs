using Tideglass;

int checks = 0;
void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    checks++;
}

for (int p = 1; p < 16; p++)
{
    Require(Canals.Rotate(p, 4) == p, "Four turns are an identity");
    Require(Canals.Rotate(Canals.Rotate(p, 1), 3) == p, "Undo rotation");
    Require(Canals.Rotate(p, Canals.Period(p)) == p, "Symmetry period");
}
for (int level = 0; level < Canals.LevelCount; level++)
{
    var board = new Canals(level);
    int[] original = board.Ports.ToArray();
    Require(!board.Solved && board.Wet[0], "Nontrivial starting position");
    Require(!board.Turn(0) && !board.Turn(-1) && !board.Turn(board.Ports.Length), "Pinned and invalid tiles");
    Require(board.Ports.SequenceEqual(new Canals(level).Ports), "Deterministic seed");
    Require(board.Neighbour(board.Size-1, 1) == -1, "No horizontal wrapping");
    Require(board.Ports.Sum(n => System.Numerics.BitOperations.PopCount((uint)n)) == 2*(board.Ports.Length-1), "Tree degree sum");
    int first = board.Hint();
    Require(board.Turn(first) && board.Undo() == first && board.Ports.SequenceEqual(original), "Undo restores board");
    int limit = board.Ports.Length * 4;
    var steps = new List<int>();
    while (!board.Solved && steps.Count < limit)
    {
        int i = board.Hint();
        Require(board.Turn(i), "Hint identifies a movable cell");
        steps.Add(i);
    }
    Require(board.Solved && board.Leaks == 0 && board.Wet.All(v => v), "All islands receive water");
    Require(!board.Turn(first), "A completed board is stable");
    Require(board.Turns == board.Par, "Reference solution count");
    for (int i = steps.Count-1; i >= 0; i--) Require(board.Undo() == steps[i], "Reverse order");
    Require(board.Ports.SequenceEqual(original), "All actions reversible");
    board.Turn(board.Hint());
    board.Reset();
    Require(board.Ports.SequenceEqual(original) && board.Undo()==-1, "Reset clears history");
    Console.WriteLine($"Level {level+1}, size {board.Size}, reference {steps.Count}, tiles {string.Join(",",steps)}");
}
var keys = new HashSet<string>();
for (int level = 0; level < Canals.LevelCount; level++)
{
    Require(keys.Add(Canals.Record(level, true)) && keys.Add(Canals.Record(level, false)),
        "Two independent leaderboards");
    Require(Canals.Record(level, false) == $"best.{level}", "Original record keys remain valid");
    var t = new Canals(level, true);
    var copy = new Canals(level, true);
    int n = t.Ports.Length;
    Require(t.Pairs == Math.Min(4, 1 + (level + 2) / 3), "Escalating signal count");
    Require(!t.Solved && t.Tide && t.Ports.SequenceEqual(copy.Ports), "Deterministic linked puzzle");
    Require(!t.Ports.SequenceEqual(new Canals(level).Ports), "New water network");
    Require(t.Partner(-1) == -1 && t.Signal(n) == 0 && t.Partner(0) == -1, "No phantom pair");
    int[] start = t.Ports.ToArray();
    foreach (int i in Enumerable.Range(0, n))
    {
        int j = t.Partner(i);
        Require(j == copy.Partner(i), "Deterministic partners");
        Require(t.Wet[i] == (t.Depth[i] >= 0), "Wave depth follows wet tiles only");
        if (j < 0) { Require(t.Signal(i) == 0, "Ordinary tiles have no flag"); continue; }
        Require(t.Partner(j) == i && i != j && t.Signal(j) == t.Signal(i), "Links are reciprocal");
        Require(t.Signal(i) >= 1 && t.Signal(i) <= t.Pairs, "Legible signal");
        Require(Canals.Period(t.Ports[i]) == Canals.Period(t.Ports[j]), "Same period");
        Require(t.Turn(i) && t.Turns == 1, "One action turns two islands");
        for (int k = 0; k < n; ++k)
            Require(t.Ports[k] == (k == i || k == j ? Canals.Rotate(start[k], 1) : start[k]),
                "Only the pair changes");
        Require(t.Undo() == i && t.Ports.SequenceEqual(start), "Both islands restored by undo");
        Require(t.Turn(j), "Partner is also playable");
        t.Reset();
        Require(t.Turns == 0 && t.Ports.SequenceEqual(start), "Reset including pairs");
    }
    foreach (int signal in Enumerable.Range(1, t.Pairs))
        Require(Enumerable.Range(0, n).Count(i => t.Signal(i) == signal) == 2, "Exactly two flags per signal");
    int limit = n * 4;
    var turns = new List<int>();
    while (!t.Solved && t.Turns < limit)
    {
        int i = t.Hint();
        if (level <= 1) Require(t.Signal(i) != 0, "Practice only needs linked islands");
        int tile = t.Partner(i) < 0 || (t.Turns & 1) != 0 ? i : t.Partner(i);
        Require(t.Turn(tile), "Reference path interchangeable within a pair");
        turns.Add(tile);
    }
    Require(t.Solved && t.Turns == t.Par && t.Leaks == 0 && t.Depth.All(d => d >= 0), "Reachable par");
    if (level < 2) Require(t.Par == level + 1, "One and two turns in the teaching bays");
    Console.WriteLine($"Tide {level + 1}, pairs {t.Pairs}, reference {t.Par}, tiles {string.Join(",",turns)}");
    foreach (int i in turns.AsEnumerable().Reverse()) Require(t.Undo() == i, "Undo whole route");
    Require(t.Ports.SequenceEqual(start), "Return to starting position");
    // Interleave mistakes, exact inverse actions and hints from an unfamiliar position.
    var rng = new Random(2048 + level);
    for (int round = 0; round < 40; ++round)
    {
        t.Reset();
        for (int k = 0; k < 48 && !t.Solved; ++k)
        {
            if (rng.Next(5) == 0) t.Undo();
            else t.Turn(rng.Next(n));
        }
        for (int k = 0; k < limit && !t.Solved; ++k) Require(t.Turn(t.Hint()), "Recovery move");
        Require(t.Solved && t.Connected == n, "Recovery from random play");
    }
}
var routes = new Voyage();
routes.SetPage(true);
var spring = routes.Visit(5);
spring.Turn(spring.Hint());
routes.SetPage(false);
Require(routes.TidePage, "A page switch outside the chart cannot redirect the next island");
routes.Toggle();
routes.SetPage(false);
Require(routes.Peek(5) == null && routes.Active == spring, "Previewing the other page keeps the board");
routes.Toggle();
Require(!routes.ChartOpen && routes.TidePage && routes.Peek(5) == spring, "Cancel returns to correct page");
routes.Toggle();
routes.SetPage(false);
var originalTrip = routes.Visit(5);
Require(!originalTrip.Tide && originalTrip.Turns == 0, "Same ordinal in another trip");
routes.Toggle();
routes.SetPage(true);
Require(routes.Visit(5) == spring && spring.Turns == 1 && spring.Undo() >= 0, "Independent linked history");
var trip = new Voyage();
Require(!trip.ChartOpen && trip.Peek(0) == null, "Empty voyage");
trip.Toggle();
Require(!trip.ChartOpen, "No chart until a board exists");
var firstBoard = trip.Visit(0);
int move = firstBoard.Hint();
Require(firstBoard.Turn(move), "Start a puzzle");
var partial = firstBoard.Ports.ToArray();
trip.Toggle();
Require(trip.ChartOpen && trip.Cursor == 0, "Opening selects active island");
trip.Focus(2, 3);
trip.Focus(1, 3);
Require(trip.Cursor == 4 && trip.Active == firstBoard, "Moving the cursor never changes island");
var side = trip.Visit(trip.Cursor);
Require(!trip.ChartOpen && side.Level == 4 && side.Turns == 0, "Commit a selection");
side.Turn(side.Hint());
var resumed = trip.Visit(0);
Require(resumed.Ports.SequenceEqual(partial) && resumed.Turns == 1, "Restore exact turn and orientation");
Require(resumed.Undo() == move && resumed.Turns == 0, "Resume keeps undo history");
Require(trip.Peek(4) == side && side.Turns == 1, "Independent timelines");
var fresh = trip.Visit(4, true);
Require(fresh != side && fresh.Turns == 0, "Reset replaces only the active board");
Require(trip.Peek(0) == firstBoard && trip.Peek(12) == null && trip.Peek(-1) == null, "Read-only preview bounds");
foreach (int columns in new [] { 2, 3 })
{
    for (int level = 0; level < Canals.LevelCount; level++)
    {
        foreach (int d in new [] { 0, 1, 2, 3 })
        {
            trip.Visit(level);
            trip.Toggle();
            trip.Focus(d, columns);
            int focus = trip.Cursor;
            Require(focus >= 0 && focus < Canals.LevelCount, "Chart stays in range");
            Require((d & 1) == 1 ? focus / columns == level / columns : focus % columns == level % columns,
                "No accidental line wrap or column shift");
            if (focus != level) trip.Focus((d + 2) % 4, columns);
            Require(trip.Cursor == level && trip.ChartOpen, "Reversible movement");
            trip.Toggle();
            trip.Focus(d, columns);
            Require(trip.Cursor == level && !trip.ChartOpen, "Closed chart ignores input");
        }
    }
}
// Keepers is authored rather than seeded. Every move must be reversible,
// including a straight gate whose mask looks the same after a half turn.
int[] keeperPar = { 2, 4, 7, 2, 8, 12, 15, 20, 24, 33, 43, 48 };
int mixed = 0, closed = 0;
for (int level = 0; level < Canals.LevelCount; level++)
{
    var t = new Canals(level, SeaChart.Keepers);
    int size = t.Ports.Length;
    Require(keys.Add(Canals.Record(level, t.Chart)) && t.Keepers && !t.Tide, "New chart has its own record");
    Require(t.Par == keeperPar[level] && !t.Solved, "Authored difficulty");
    Require(t.Spring.Count(x => x == 1) == 1 && t.Spring.Count(x => x == 2) == 1, "Exactly two springs");
    Require(t.Beacon.Count(x => x == 1) == 1 && t.Beacon.Count(x => x == 2) == 1, "Exactly two beacons");
    Require(t.Ports.Sum(n => System.Numerics.BitOperations.PopCount((uint)n)) == 2 * (size - 2), "Two trees");
    Require((level < 3) == (t.Gates == 0) && (level < 6) == (t.Pairs == 0), "Mechanics in chapter order");
    var original = t.Ports.ToArray();
    var inlets = t.Inlet.ToArray();
    var flow = t.Currents.ToArray();
    for (int i = 0; i < size; i++)
    {
        if (t.Beacon[i] != 0 || t.Spring[i] != 0) Require(!t.Turn(i), "Structures are anchored");
        if (!t.CanTurn(i)) continue;
        int other = t.Partner(i);
        if (other >= 0) Require(t.Partner(other) == i && t.Symmetry(i) == t.Symmetry(other), "Reversible pair");
        Require(t.Turn(i), "Free island");
        for (int k = 0; k < size; ++k)
        {
            int steps = k == i || k == other ? 1 : 0;
            Require(t.Ports[k] == Canals.Rotate(original[k], steps) && t.Inlet[k] == Canals.Rotate(inlets[k], steps),
                "Valve and channel rotate together");
            Require(t.Wet[k] == (t.Currents[k] != 0) && t.Wet[k] == (t.Depth[k] >= 0), "Visible current");
        }
        Require(t.Undo() == i && t.Ports.SequenceEqual(original) && t.Inlet.SequenceEqual(inlets) &&
            t.Currents.SequenceEqual(flow), "Undo restores the two flows");
    }
    if (level == 3)
    {
        // C1 initially points upstream. All port masks match but no water passes.
        Require(t.ClosedGates == 1 && t.Blocked[2] && !t.Wet[2] && t.Lit == 1, "Reversed valve blocks the light");
        Require(t.Hint() == 2 && t.Turn(2) && !t.Solved && t.Turn(2) && t.Solved, "Half turn");
        Require(t.Ports.SequenceEqual(original) && !t.Inlet.SequenceEqual(inlets), "Mask alone is insufficient");
        t.Reset();
    }
    if (level == 4)
    {
        Require(t.Currents.Count(c => c == Canals.Mixed) == 4 && t.Conflicts == 4, "Both springs contaminate each other");
        Require(t.Turn(5) && t.Currents.All(c => c != Canals.Mixed), "Cutting the connection clears contamination");
        t.Reset();
    }
    var solution = new List<int>();
    while (!t.Solved && t.Turns < 4 * size)
    {
        var i = t.Hint();
        Require(t.Turn(i), "Guided route");
        solution.Add(i);
    }
    Require(t.Solved && t.Lit == 2 && t.Turns == t.Par && t.Conflicts == 0 &&
        t.Currents.All(c => c == Canals.Sun || c == Canals.Moon), "Clear, separate currents");
    Console.WriteLine($"Keepers {level+1}, gates {t.Gates}, pairs {t.Pairs}, reference {t.Par}, tiles {string.Join(",",solution)}");
    foreach (var i in solution.AsEnumerable().Reverse()) Require(t.Undo() == i, "Undo all gates");
    var random = new Random(7345 + level);
    for (int round = 0; round < 40; ++round)
    {
        t.Reset();
        Require(t.Ports.SequenceEqual(original) && t.Inlet.SequenceEqual(inlets) && t.Currents.SequenceEqual(flow),
            "Reset all orientations and current flags");
        for (int k = 0; k < 64 && !t.Solved; ++k)
        {
            if (random.Next(5) == 0) t.Undo();
            else t.Turn(random.Next(size));
            if (t.ClosedGates != 0) { Require(t.Conflicts > 0 && !t.Solved, "No closed gate can win"); closed++; }
            if (t.Currents.Contains(Canals.Mixed)) { Require(t.Conflicts > 0 && !t.Solved, "No mixed water can win"); mixed++; }
        }
        for (int k = 0; k < 4 * size && !t.Solved; ++k) Require(t.Turn(t.Hint()), "Recovery with gates and pairs");
        Require(t.Solved && t.Lit == 2, "Random route recovered");
    }
}
Require(closed > 0 && mixed > 0, "Both failure modes exercised");
// Test each transmission independently. Derive its stencil from grid deltas,
// without using the same traversal helper as the game.
int[] gardenPar = { 1, 3, 6, 8, 9, 13, 1, 7, 15, 22, 30, 40 };
int[] hubs = { 1, 2, 3, 4, 5, 6, 1, 5, 8, 12, 16, 18 };
for (int level = 0; level < Canals.LevelCount; ++level)
{
    var t = new Canals(level, SeaChart.Gardens);
    int n = t.Ports.Length;
    Require(keys.Add(Canals.Record(level, t.Chart)) && t.Gardens && !t.Keepers && !t.Tide, "Fourth chart has separate scores");
    Require(t.Par == gardenPar[level] && !t.Solved && t.FlowerCount == hubs[level], "Garden difficulty");
    int[] original = t.Ports.ToArray();
    var wheels = Enumerable.Range(0,n).Where(i => t.Flower(i) != 0).ToArray();
    Require(wheels[0] == t.FirstFlower && wheels.Length == hubs[level], "Move set");
    Require(t.Flower(-1) == 0 && t.Flower(n) == 0 && t.Driver(-1) < 0 && t.Driver(n) < 0, "Invalid cell");
    for (int i = 0; i < n; i++)
    {
        if (t.Flower(i) == 0)
        {
            Require(!t.Turn(i) && t.Follower(i, 2) < 0, "Only a flower turns directly");
            continue;
        }
        Require(t.Drives(i) > 0 && t.Follower(i, 4) < 0 && t.Driver(i) == i && t.Turn(i), "Working flower");
        int count = 0;
        for (int j = 0; j < n; j++)
        {
            int dx = Math.Abs(i%t.Size - j%t.Size), dz = Math.Abs(i/t.Size - j/t.Size);
            bool reaches = t.Flower(i) == 1 ? dx+dz == 1 : dx == 1 && dz == 1;
            bool driver = reaches && j > 0 && j < n-1 && t.Flower(j) == 0 && original[j] != 15;
            if (driver)
            {
                count++;
                Require(t.Flower(t.Driver(j)) != 0, "Can explain which flower moves a contact");
            }
            int expected = Canals.Rotate(original[j], i == j ? 1 : driver ? 3 : 0);
            Require(t.Ports[j] == expected, "No wrap or accidental transfer between hubs");
        }
        Require(t.Drives(i) == count && t.Undo() == i && t.Ports.SequenceEqual(original), "Reverse all gears");
    }
    while (!t.Solved && t.Turns < 120) Require(t.Turn(t.Hint()), "Garden instruction");
    Require(t.Solved && t.Turns == gardenPar[level] && t.Connected == n && t.Leaks == 0, "Known garden solution");
    Console.WriteLine($"Garden {level+1}, hubs {wheels.Length}, par {t.Par}, tiles {string.Join(",", t.Moves())}");
    var random = new Random(9001 + level);
    for (int k = 0; k < 48; k++)
    {
        t.Reset();
        for (int step = 0; step < 52; step++)
        {
            if (random.Next(6) == 0 || t.Solved) t.Undo();
            else t.Turn(wheels[random.Next(wheels.Length)]);
        }
        int limit = t.Turns + 3 * t.FlowerCount;
        while (!t.Solved && t.Turns < limit) Require(t.Turn(t.Hint()), "Reachable hub recovery");
        Require(t.Solved, "Recover from arbitrary reachable garden state");
        while (t.Turns > 0) t.Undo();
        Require(t.Ports.SequenceEqual(original), "Complete reverse reaches starting layout");
    }
}
Require(keys.Count == Canals.ChartCount * Canals.LevelCount, "Independent records for each bay");
var charts = new Voyage();
charts.SetPage(SeaChart.Keepers);
var work = charts.Visit(3);
work.Turn(work.Hint());
charts.Toggle();
charts.SetPage(SeaChart.HighTide);
charts.Toggle();
Require(charts.Page == SeaChart.Keepers && charts.Active == work && work.Turns == 1, "Chart cancellation preserves sluice");
charts.Toggle();
charts.SetPage(SeaChart.Islands);
var older = charts.Visit(3);
Require(!older.Keepers && !older.Tide && older.Turns == 0, "No shared turns");
charts.Toggle();
charts.SetPage(SeaChart.Keepers);
Require(charts.Visit(3) == work && work.Turn(work.Hint()) && work.Solved, "Resume correct inlet");
// Run the playback viewer on every board. Assisting a run must survive an
// undo. Beginning a fresh one resets assistance but preserves previous awards.
for (int chart = 0; chart < Canals.ChartCount; chart++)
{
    SeaChart page = (SeaChart)chart;
    var log = new Voyage();
    log.SetPage(page);
    Require(log.Watch() == null && !log.Finish() && log.Complete(page) == 0, "Empty log is silent");
    for (int level = 0; level < Canals.LevelCount; ++level)
    {
        var board = log.Visit(level);
        Require(!log.CanWatch && board.Turn(board.Hint()), "First stroke");
        var viewer = log.Watch();
        var initial = viewer.Board.Ports.ToArray();
        Require(viewer.Length == 1 && viewer.Step(false) < 0 && viewer.Step(true) >= 0 &&
            viewer.AtEnd && viewer.Step(true) < 0, "Single-turn viewer bounds");
        Require(viewer.Step(false) >= 0 && board.Turns == 1 && viewer.Board.Ports.SequenceEqual(initial),
            "Rewinding a viewer must not undo the actual move");
        board.Undo();
        board.MarkHint();
        board.Turn(board.Hint());
        board.Undo();
        Require(board.Assisted && board.Turns == 0, "Undo preserves assistance");
        while (!board.Solved && board.Turns < 150)
        {
            var before = board.Ports.ToArray();
            int movesBefore = board.Turns;
            int advice = board.Hint();
            var previewBoard = board.Forecast(advice);
            Require(board.Turns == movesBefore && !board.Solved && board.Ports.SequenceEqual(before) &&
                !log.CanWatch == (movesBefore == 0) && board.Forecast(-1) == null, "Try before committing");
            Require(board.Turn(advice) && board.Ports.SequenceEqual(previewBoard.Ports) &&
                board.Solved == previewBoard.Solved && board.Conflicts == previewBoard.Conflicts &&
                board.Connected == previewBoard.Connected && board.Turns == previewBoard.Turns,
                "Forecast matches the real move");
        }
        Require(board.Forecast(0) == null, "Cannot forecast a solved island");
        Require(log.Finish() && !log.Finish() && log.Best(page, level) == board.Par, "First result saved once");
        Require(log.Awards(page, level) == (Voyage.Seal.Lit | Voyage.Seal.Par), "Two awards");
        var moves = board.Moves();
        var preview = log.Watch();
        foreach (int i in moves) Require(preview.Next == i && preview.Step(true) == i, "Recorded forward move");
        Require(preview.Board.Solved && preview.AtEnd && preview.Next < 0 &&
            preview.Board.Ports.SequenceEqual(board.Ports), "Viewer reaches the recorded solution");
        foreach (var i in moves.Reverse()) Require(preview.Step(false) == i, "Rewind exact move");
        Require(preview.Board.Ports.SequenceEqual(initial) && !preview.AtEnd && board.Solved,
            "Full rewind leaves the winning state alone");
        var replacement = log.Visit(level, true);
        Require(!replacement.Assisted && log.CanWatch && log.Watch().Length == moves.Length,
            "Best course remains available during another attempt");
        for (int k = 0; !replacement.Solved && k < 150; ++k)
            Require(replacement.Turn(replacement.Hint()), "Unassisted route");
        Require(!log.Finish() && log.Awards(page, level) ==
            (Voyage.Seal.Par | Voyage.Seal.Lit | Voyage.Seal.Unassisted), "Matching a best adds the missing seal");
        var restored = new Voyage();
        restored.SetPage(page);
        restored.RestoreRecord(page, level, log.Best(page, level));
        string run = log.Trail(page, level, false), course = log.Trail(page, level, true);
        Require(!restored.RestoreTrail(page, level, false, "9A") &&
            !restored.RestoreTrail(page, level, false, "0!") &&
            !restored.RestoreTrail(page, level, false, run + "A") &&
            !restored.RestoreTrail(page, level, true, "0") &&
            !restored.RestoreTrail(page, level, false, new string('0', Voyage.SavedTurnLimit + 2)) &&
            !restored.RestoreTrail(page, -1, false, run) && restored.Peek(level) == null, "Reject damaged history atomically");
        Require(restored.RestoreTrail(page, level, false, run) && restored.RestoreTrail(page, level, true, course),
            "Load valid solo history and best recording");
        var loaded = restored.Visit(level);
        Require(loaded.Solved && !loaded.Assisted && loaded.Moves().SequenceEqual(replacement.Moves()) &&
            restored.Awards(page, level) == log.Awards(page, level), "Restore precise board and awards");
        loaded.Undo();
        loaded.MarkHint();
        var savedAgain = new Voyage();
        savedAgain.SetPage(page);
        Require(savedAgain.RestoreTrail(page, level, false, restored.Trail(page, level, false)), "Load unfinished run");
        var pending = savedAgain.Visit(level);
        Require(!pending.Solved && pending.Assisted && loaded.Ports.SequenceEqual(pending.Ports) &&
            pending.Undo() == loaded.Undo() && !savedAgain.RestoreTrail(page, level, false, run), "Keep help and undo across restart");
        var reel = restored.Watch();
        while (!reel.AtEnd) Require(reel.Step(true) >= 0, "Loaded recording advances");
        Require(reel.Board.Solved && !loaded.Solved, "Loaded recording independent of live state");
        Require(log.Complete(page) == level + 1, "Completion counts islands, not replays");
        log.Toggle();
        Require(!log.CanWatch && !log.Finish(), "Browsing does not record a run");
        log.Toggle();
    }
}
var harbour = new Voyage();
Require(harbour.Pennants == 0 && harbour.Unfinished(SeaChart.Keepers) == 0,
    "No letters arrive before the first crossing");
Require(harbour.ChapterProgress(-1) == 0 && harbour.ChapterProgress(4) == 0,
    "Invalid chapter");
for (int chapter = 0; chapter < 4; chapter++)
{
    int first = chapter*3;
    harbour.RestoreRecord(SeaChart.Keepers, first+2, keeperPar[first+2]);
    harbour.RestoreRecord(SeaChart.Keepers, first+1, keeperPar[first+1]+7);
    Require(harbour.ChapterProgress(chapter) == 2 && harbour.Pennants == (1 << chapter) - 1,
        "An incomplete chapter cannot raise a pennant");
    Require(harbour.Unfinished(SeaChart.Keepers, Canals.LevelCount) == first,
        "Route wraps to the earliest unfinished bay");
    Require(harbour.Awards(SeaChart.Keepers, first+1) == Voyage.Seal.Lit &&
        harbour.Awards(SeaChart.Keepers, first+2) == (Voyage.Seal.Lit | Voyage.Seal.Par),
        "Historical records imply only verifiable awards");
    harbour.RestoreRecord(SeaChart.Keepers, first, keeperPar[first]);
    Require(harbour.ChapterProgress(chapter) == 3 && harbour.Pennants == (1 << (chapter+1)) - 1,
        "Three deliveries raise the next pennant");
}
Require(harbour.Unfinished(SeaChart.Keepers) == -1 && harbour.Unfinished(SeaChart.Islands) == 0,
    "A finished voyage leaves other charts untouched");
Console.WriteLine($"{checks} assertions passed.");
