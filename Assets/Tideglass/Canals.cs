using System;
using System.Collections.Generic;

namespace Tideglass
{
    public enum SeaChart { Islands, HighTide, Keepers, Gardens }

    // One bit per open port, clockwise from North. The core has no Unity dependencies.
    public sealed partial class Canals
    {
        public const int LevelCount = 12;
        public readonly int Size;
        public readonly int Level;
        public const int ChartCount = 4;
        public readonly SeaChart Chart;
        public bool Tide => Chart == SeaChart.HighTide;
        public bool Keepers => Chart == SeaChart.Keepers;
        public readonly int[] Depth;
        public int Pairs { get; private set; }
        private readonly int[] partners, signals;
        public int Partner(int i) => CanTurn(i) ? partners[i] : -1;
        public int Signal(int i) => CanTurn(i) ? signals[i] : 0;
        public static string Record(int level, bool tide) => (tide ? "best.tide." : "best.") + level;
        public static string Record(int level, SeaChart chart) => chart == SeaChart.Keepers
            ? "best.keepers." + level : chart == SeaChart.Gardens ? "best.gardens." + level : Record(level, chart == SeaChart.HighTide);
        public readonly int[] Ports;
        public readonly bool[] Wet;
        public readonly bool[] Fixed;
        public int Connected { get; private set; }
        public int Leaks { get; private set; }
        public int Turns => undo.Count;
        public bool Assisted { get; private set; }
        public void MarkHint() { if (!Solved) Assisted = true; }
        public int[] Moves() => undo.ToArray();
        public bool Solved => Connected == Ports.Length && Leaks == 0 && Conflicts == 0;
        public readonly int Par;
        private readonly int[] initial, solution;
        private readonly List<int> undo = new List<int>();
        private readonly Queue<int> queue = new Queue<int>();
        private uint seed;
        private int Random(int n)
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return (int)((seed >> 8) % (uint)n);
        }

        public Canals(int level, bool tide = false) : this(level, tide ? SeaChart.HighTide : SeaChart.Islands) { }

        public Canals(int level, SeaChart chart)
        {
            if ((uint)chart >= ChartCount) throw new ArgumentOutOfRangeException(nameof(chart));
            if (level < 0 || level >= LevelCount) throw new ArgumentOutOfRangeException(nameof(level));
            Level = level;
            Chart = chart;
            bool tide = Tide;
            Size = 3 + level / 3;
            Ports = new int[Size * Size];
            Wet = new bool[Ports.Length];
            Fixed = new bool[Ports.Length];
            partners = new int[Ports.Length];
            signals = new int[Ports.Length];
            Depth = new int[Ports.Length];
            for (int i = 0; i < partners.Length; i++) partners[i] = -1;
            if (Gardens)
            {
                flowers = new int[Ports.Length];
                Garden plan = Terraces[level];
                Plant(plan);
                solution = (int[])Ports.Clone();
                Refill();
                if (!Solved) throw new InvalidOperationException("The garden needs one watercourse.");
                Par = Wind(plan);
                initial = (int[])Ports.Clone();
                Refill();
                if (Solved) throw new InvalidOperationException("The garden needs a starting challenge.");
                return;
            }
            if (Keepers)
            {
                Currents = new int[Ports.Length];
                Inlet = new int[Ports.Length];
                Beacon = new int[Ports.Length];
                Spring = new int[Ports.Length];
                Blocked = new bool[Ports.Length];
                var route = Routes[Level];
                Trace(route);
                solution = (int[])Ports.Clone();
                openInlets = (int[])Inlet.Clone();
                Refill();
                if (!Solved) throw new InvalidOperationException("The two watercourses do not fill the bay.");
                Par = Scatter(route);
                initial = (int[])Ports.Clone();
                initialInlets = (int[])Inlet.Clone();
                Refill();
                if (Solved) throw new InvalidOperationException("The bay must need at least one move.");
                return;
            }
            seed = (uint)((tide ? 49009 : 891) + level * 13493);
            BuildTree();
            solution = (int[])Ports.Clone();
            Fixed[0] = Fixed[Ports.Length - 1] = true;
            int[] order = new int[Ports.Length - 2];
            for (int i = 0; i < order.Length; i++) order[i] = i + 1;
            for (int k = order.Length - 1; k > 0; k--)
            {
                int i = Random(k + 1);
                int temp = order[k]; order[k] = order[i]; order[i] = temp;
            }
            foreach (int i in order) if (Ports[i] == 15) Fixed[i] = true;
            if (tide) LinkChannels(order);
            int rotations = 0;
            int scrambled = 0;
            int goal = level == 0 ? 2 : level == 1 ? 4 : Math.Min(Ports.Length - 2, 4 + level * 3);
            if (tide)
            {
                // In the first two bays the only wrong tiles are doublets.
                // Keep each pair together and place them first in a stable order.
                goal = level < 2 ? Pairs : goal;
                int[] grouped = new int[order.Length];
                int offset = 0;
                foreach (int i in order) if (signals[i] != 0) grouped[offset++] = i;
                foreach (int i in order) if (signals[i] == 0) grouped[offset++] = i;
                order = grouped;
            }
            foreach (int i in order)
            {
                if (Fixed[i] || (partners[i] >= 0 && partners[i] < i) || scrambled >= goal) continue;
                int period = Period(Ports[i]);
                int steps = 1 + Random(period - 1);
                if (level == 0 || (tide && level == 1)) steps = 1;
                Spin(i, period - steps);
                rotations += steps;
                scrambled++;
            }
            Par = rotations;
            initial = (int[])Ports.Clone();
            Refill();
        }

        // A signal connects two islands with the same rotational period.
        // Prefer well-separated partners so the action is easy to notice.
        private void LinkChannels(int[] order)
        {
            int target = Math.Min(4, 1 + (Level + 2) / 3);
            foreach (int i in order)
            {
                if (Pairs >= target) break;
                if (Fixed[i] || partners[i] >= 0) continue;
                int second = -1, distance = 0;
                foreach (int j in order)
                {
                    if (i == j || Fixed[j] || partners[j] >= 0 || Period(Ports[i]) != Period(Ports[j])) continue;
                    int d = Math.Abs(i / Size - j / Size) + Math.Abs(i % Size - j % Size);
                    if (d > distance) { distance = d; second = j; }
                }
                if (second < 0) continue;
                partners[i] = second;
                partners[second] = i;
                signals[i] = signals[second] = ++Pairs;
            }
        }

        private void Spin(int i, int steps)
        {
            Ports[i] = Rotate(Ports[i], steps);
            if (Gardens)
            {
                for (int d = 0; d < 4; d++)
                {
                    int driven = Follower(i, d);
                    if (driven >= 0) Ports[driven] = Rotate(Ports[driven], 4 - steps);
                }
                return;
            }
            int j = partners[i];
            if (j >= 0) Ports[j] = Rotate(Ports[j], steps);
            if (Keepers)
            {
                Inlet[i] = Rotate(Inlet[i], steps);
                if (j >= 0) Inlet[j] = Rotate(Inlet[j], steps);
            }
        }

        // Grow a randomized spanning tree by adding exactly one new cell at a time.
        private void BuildTree()
        {
            var fringe = new List<int>();
            void Expand(int cell)
            {
                for (int d = 0; d < 4; d++)
                {
                    int next = Neighbour(cell, d);
                    if (next >= 0 && Ports[next] == 0) fringe.Add(cell * 4 + d);
                }
            }
            Expand(0);
            while (fringe.Count > 0)
            {
                int choice = Random(fringe.Count), edge = fringe[choice];
                fringe[choice] = fringe[fringe.Count - 1];
                fringe.RemoveAt(fringe.Count - 1);
                int cell = edge / 4, dir = edge % 4, next = Neighbour(cell, dir);
                if (Ports[next] != 0) continue;
                Ports[cell] |= 1 << dir;
                Ports[next] |= 1 << ((dir + 2) % 4);
                Expand(next);
            }
        }

        public int Neighbour(int cell, int dir)
        {
            switch (dir)
            {
                case 0: return cell >= Size ? cell - Size : -1;
                case 1: return cell % Size + 1 < Size ? cell + 1 : -1;
                case 2: return cell + Size < Ports.Length ? cell + Size : -1;
                case 3: return cell % Size != 0 ? cell - 1 : -1;
                default: return -1;
            }
        }

        public static int Period(int p) => p == 15 ? 1 : p == 5 || p == 10 ? 2 : 4;
        public static int Rotate(int mask, int count) =>
            ((mask << (count & 3)) | (mask >> (4 - (count & 3)))) & 15;

        public bool CanTurn(int cell) => cell >= 0 && cell < Ports.Length && !Fixed[cell];
        public bool Turn(int cell)
        {
            if (!CanTurn(cell) || Solved) return false;
            undo.Add(cell);
            Spin(cell, 1);
            Refill();
            return true;
        }

        // Clone the current orientation to try a move. Forecast never appends
        // to the live undo list, completes a voyage or writes a local record.
        public Canals Forecast(int cell)
        {
            if (Solved || !CanTurn(cell)) return null;
            var copy = new Canals(Level, Chart);
            Array.Copy(Ports, copy.Ports, Ports.Length);
            if (Keepers) Array.Copy(Inlet, copy.Inlet, Inlet.Length);
            copy.undo.AddRange(undo);
            copy.Assisted = Assisted;
            copy.Turn(cell);
            return copy;
        }

        public int Undo()
        {
            if (undo.Count == 0) return -1;
            int cell = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Spin(cell, 3);
            Refill();
            return cell;
        }

        public void Reset()
        {
            Array.Copy(initial, Ports, Ports.Length);
            if (Keepers) Array.Copy(initialInlets, Inlet, Inlet.Length);
            undo.Clear();
            Assisted = false;
            Refill();
        }

        // Prefer a wrong tile on the frontier, so the hint visibly extends the flow.
        // Hints use the known construction. They make no shortest-path claim.
        public int Hint()
        {
            if (Solved) return -1;
            int candidate = -1;
            for (int i = 0; i < Ports.Length; i++)
            {
                if (Fixed[i] || Ports[i] == solution[i] && (!Keepers || Inlet[i] == openInlets[i])) continue;
                if (Keepers && Blocked[i]) return i;
                if (Wet[i]) return i;
                if (candidate == -1) candidate = i;
                for (int d = 0; d < 4; d++)
                {
                    int j = Neighbour(i, d);
                    if (j >= 0 && Wet[j] && (Ports[j] & (1 << ((d + 2) % 4))) != 0)
                        return i;
                }
            }
            return candidate;
        }

        private void Refill()
        {
            Array.Clear(Wet, 0, Wet.Length);
            Leaks = Connected = 0;
            if (Keepers)
            {
                FillBothSprings();
                return;
            }
            Wet[0] = true;
            for (int i = 1; i < Depth.Length; i++) Depth[i] = -1;
            queue.Clear();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Connected++;
                for (int d = 0; d < 4; d++)
                {
                    if ((Ports[i] & (1 << d)) == 0) continue;
                    int j = Neighbour(i, d);
                    if (j < 0 || (Ports[j] & (1 << ((d + 2) % 4))) == 0)
                    {
                        Leaks++;
                        continue;
                    }
                    if (Wet[j]) continue;
                    Wet[j] = true;
                    Depth[j] = Depth[i] + 1;
                    queue.Enqueue(j);
                }
            }
        }
    }
}
