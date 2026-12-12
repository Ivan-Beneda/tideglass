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
