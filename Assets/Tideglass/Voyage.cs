using System;

namespace Tideglass
{
    // One voyage lasts for the running session. Opening the chart or returning to
    // a visited island must preserve its current orientation and undo stack.
    public sealed class Voyage
    {
        private readonly Canals[] islands = new Canals[Canals.LevelCount];
        public Canals Active { get; private set; }
        public bool ChartOpen { get; private set; }
        public int Cursor { get; private set; }
        public Canals Peek(int index) => index >= 0 && index < islands.Length ? islands[index] : null;
        public Canals Visit(int level, bool reset = false)
        {
            if (level < 0 || level >= islands.Length) throw new ArgumentOutOfRangeException(nameof(level));
            if (reset || islands[level] == null) islands[level] = new Canals(level);
            Active = islands[level];
            Cursor = level;
            ChartOpen = false;
            return Active;
        }
        public void Toggle()
        {
            if (Active == null) return;
            Cursor = Active.Level;
            ChartOpen = !ChartOpen;
        }
        public void Focus(int direction, int columns)
        {
            if (!ChartOpen || columns <= 0 || columns > Canals.LevelCount) return;
            int x = Cursor % columns;
            int next = direction switch
            {
                0 => Cursor - columns,
                1 when x < columns - 1 => Cursor + 1,
                2 => Cursor + columns,
                3 when x > 0 => Cursor - 1,
                _ => Cursor
            };
            if (next >= 0 && next < islands.Length) Cursor = next;
        }
    }
}
