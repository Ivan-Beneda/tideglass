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
Console.WriteLine($"{checks} assertions passed.");
