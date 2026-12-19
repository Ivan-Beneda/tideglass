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
Console.WriteLine($"{checks} assertions passed.");
