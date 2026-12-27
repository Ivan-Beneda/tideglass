using System;

namespace Tideglass
{
    // Each island owns its run. Opening the chart or returning to
    // a visited island must preserve its current orientation and undo stack.
    public sealed class Voyage
    {
        private readonly Canals[,] islands = new Canals[Canals.ChartCount, Canals.LevelCount];
        [Flags]
        public enum Seal { None = 0, Lit = 1, Unassisted = 2, Par = 4 }
        private readonly int[,] records = new int[Canals.ChartCount, Canals.LevelCount];
        private readonly Seal[,] seals = new Seal[Canals.ChartCount, Canals.LevelCount];
        private readonly int[,][] courses = new int[Canals.ChartCount, Canals.LevelCount][];
        public int Best(SeaChart page, int level) => records[(int)page, level];
        public Seal Awards(SeaChart page, int level) => seals[(int)page, level];
        public int ChapterProgress(int chapter)
        {
            if (chapter < 0 || chapter >= 4) return 0;
            int n = 0;
            for (int i = 3 * chapter; i < 3 * chapter + 3; i++)
                if (Best(SeaChart.Keepers, i) > 0) n++;
            return n;
        }
        public int Pennants
        {
            get
            {
                int raised = 0;
                for (int n = 0; n < 4; n++)
                    if (ChapterProgress(n) == 3) raised |= 1 << n;
                return raised;
            }
        }
        public int Unfinished(SeaChart page, int start = 0)
        {
            if ((uint)page >= Canals.ChartCount || start < 0 || start > Canals.LevelCount) return -1;
            for (int n = 0; n < Canals.LevelCount; n++)
            {
                int i = (start + n) % Canals.LevelCount;
                if (Best(page, i) == 0) return i;
            }
            return -1;
        }
        public int Complete(SeaChart page)
        {
            int total = 0;
            for (int i = 0; i < Canals.LevelCount; i++) if (Best(page, i) > 0) total++;
            return total;
        }
        public void RestoreRecord(SeaChart page, int level, int turns)
        {
            if ((uint)page >= Canals.ChartCount || (uint)level >= Canals.LevelCount || turns <= 0 || turns > 1000000) return;
            records[(int)page, level] = turns;
            seals[(int)page, level] |= Seal.Lit;
            if (turns <= new Canals(level, page).Par) seals[(int)page, level] |= Seal.Par;
        }
        public bool Finish()
        {
            if (Active == null || !Active.Solved || ChartOpen) return false;
            int chart = (int)Active.Chart, i = Active.Level;
            bool improved = records[chart, i] == 0 || Active.Turns < records[chart, i];
            if (improved) records[chart, i] = Active.Turns;
            if (courses[chart, i] == null || Active.Turns < courses[chart, i].Length)
                courses[chart, i] = Active.Moves();
            seals[chart, i] |= Seal.Lit;
            if (!Active.Assisted) seals[chart, i] |= Seal.Unassisted;
            if (Active.Turns <= Active.Par) seals[chart, i] |= Seal.Par;
            return improved;
        }

        // Store commands, never a derived board or serialized Unity objects.
        // One byte of intent plus one printable ASCII character per move.
        // A corrupt or stale command is rejected before the live game changes.
        public const int SavedTurnLimit = 1024;
        public string Trail(SeaChart page, int level, bool replay)
        {
            var board = islands[(int)page, level];
            if (board == null || !replay && board.Turns > SavedTurnLimit) return "";
            int[] moves = replay ? courses[(int)page, level] : board.Moves();
            if (moves == null || moves.Length > SavedTurnLimit) return "";
            var data = new char[1 + moves.Length];
            bool marked = replay ? (Awards(page, level) & Seal.Unassisted) == 0 : board.Assisted;
            data[0] = marked ? '1' : '0';
            for (int n = 0; n < moves.Length; ++n) data[n + 1] = (char)('A' + moves[n]);
            return new string(data);
        }

        public bool RestoreTrail(SeaChart page, int level, bool replay, string data)
        {
            if (Active != null || (uint)page >= Canals.ChartCount || (uint)level >= Canals.LevelCount ||
                string.IsNullOrEmpty(data) || data.Length > SavedTurnLimit + 1 ||
                data[0] != '0' && data[0] != '1') return false;
            var board = new Canals(level, page);
            if (data[0] == '1') board.MarkHint();
            for (int n = 1; n < data.Length; n++)
                if (!board.Turn(data[n] - 'A')) return false;
            if (replay)
            {
                if (!board.Solved || Best(page, level) <= 0 || Best(page, level) > board.Turns) return false;
                courses[(int)page, level] = board.Moves();
                if (!board.Assisted) seals[(int)page, level] |= Seal.Unassisted;
            }
            else
            {
                if (board.Solved && Best(page, level) <= 0) return false;
                islands[(int)page, level] = board;
            }
            return true;
        }

        // Replays never rotate the player's island. The live undo stack is
        // untouched even if the viewer closes half-way through a linked turn.
        public bool CanWatch => Active != null && !ChartOpen &&
            (Active.Turns > 0 || courses[(int)Active.Chart, Active.Level] != null);
        public Playback Watch()
        {
            if (!CanWatch) return null;
            int[] moves = courses[(int)Active.Chart, Active.Level] ?? Active.Moves();
            return new Playback(Active.Chart, Active.Level, moves);
        }

        public sealed class Playback
        {
            public Canals Board { get; }
            private readonly int[] moves;
            public int Length => moves.Length;
            public bool AtEnd => Board.Turns >= Length;
            public int Next => AtEnd ? -1 : moves[Board.Turns];
            internal Playback(SeaChart chart, int level, int[] moves)
            {
                Board = new Canals(level, chart);
                this.moves = moves;
            }
            public int Step(bool forward)
            {
                if (!forward) return Board.Undo();
                int next = Next;
                return next >= 0 && Board.Turn(next) ? next : -1;
            }
        }

        public SeaChart Page { get; private set; }
        public bool TidePage => Page == SeaChart.HighTide;
        public void SetPage(bool tide) => SetPage(tide ? SeaChart.HighTide : SeaChart.Islands);
        public void SetPage(SeaChart page)
        {
            if ((uint)page < Canals.ChartCount && (ChartOpen || Active == null)) Page = page;
        }
        public Canals Active { get; private set; }
        public bool ChartOpen { get; private set; }
        public int Cursor { get; private set; }
        public Canals Peek(int index) => index >= 0 && index < Canals.LevelCount ? islands[(int)Page, index] : null;
        public Canals Visit(int level, bool reset = false)
        {
            if (level < 0 || level >= Canals.LevelCount) throw new ArgumentOutOfRangeException(nameof(level));
            int page = (int)Page;
            if (reset || islands[page, level] == null) islands[page, level] = new Canals(level, Page);
            Active = islands[page, level];
            Cursor = level;
            ChartOpen = false;
            return Active;
        }
        public void Toggle()
        {
            if (Active == null) return;
            Page = Active.Chart;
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
            if (next >= 0 && next < Canals.LevelCount) Cursor = next;
        }
    }
}
