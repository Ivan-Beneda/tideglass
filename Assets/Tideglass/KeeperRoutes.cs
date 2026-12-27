using System;

namespace Tideglass
{
    // Keepers is a second kind of puzzle. Two kinds of water can reach the same
    // cell. They must fill every channel separately and reach their own lights.
    public sealed partial class Canals
    {
        public const int Moon = 1, Sun = 2, Mixed = Moon | Sun;
        public readonly int[] Currents, Inlet, Beacon, Spring;
        public readonly bool[] Blocked;
        public int Conflicts { get; private set; }
        public int ClosedGates { get; private set; }
        public int Lit { get; private set; }
        public int Gates { get; private set; }
        private readonly int[] openInlets, initialInlets;

        public bool IsLit(int i) => Keepers && Beacon[i] != 0 && Beacon[i] == Currents[i];
        public int Symmetry(int cell) => Keepers && Inlet[cell] != 0 ? 4 : Period(Ports[cell]);

        // Each waymark has a column letter and row number. In a watercourse,
        // the first leg runs from spring to beacon. A | starts a tributary
        // at an already traced point. No solution is generated at runtime.
        private readonly struct Route
        {
            public readonly string MoonRun, SunRun, Gates, Pairs, Turns;
            public Route(string moon, string sun, string gates, string pairs, string turns)
            {
                MoonRun = moon; SunRun = sun; Gates = gates; Pairs = pairs; Turns = turns;
            }
        }

        private static readonly Route[] Routes =
        {
            // 1: Two lanterns
            new Route(
                "a1b1c1|b1b2a2",
                "a3b3c3|c3c2",
                "", "",
                "b1b3"),
            // 2: Headwind
            new Route(
                "a1a2b2b1c1",
                "c3b3a3|c3c2",
                "", "",
                "a2b2b2b3"),
            // 3: Tangled lines
            new Route(
                "a1b1c1c2",
                "a3a2b2b3c3",
                "", "",
                "b1c1c1a2b2b3b3"),
            // 4: The sluice
            new Route(
                "a1b1c1d1|b1b2c2|b2a2",
                "a4b4c4d4|a4a3b3c3d3d2",
                "c1", "",
                "c1c1"),
            // 5: Dry dock
            new Route(
                "b1b2a2a1|a2a3a4b4",
                "c1c2d2d1|d2d3d4c4c3b3",
                "a3d4", "",
                "b2b2b2c2a3a3d4d4"),
            // 6: Upriver
            new Route(
                "b1a1a2a3a4b4c4|a2b2b3c3",
                "d4d3d2c2c1d1",
                "b3d2c1", "",
                "a1a2a2a3a4a4a4b4b3d2d2c1"),
            // 7: Signal flags
            new Route(
                "a1b1c1d1e1|b1b2a2a3b3|d1d2c2c3",
                "e5e4d4c4b4a4a5|e4e3d3|e3e2|c4c5b5|c5d5",
                "a2d2c4", "a2d2",
                "a2a2b1b2b2c2c3d1e4d3e3c4b4a4c5"),
            // 8: Salt market
            new Route(
                "c1b1a1a2a3b3c3c2d2d1e1|b1b2|a3a4",
                "e2e3d3d4c4b4b5a5|d4e4e5d5c5",
                "a1c3c4d4", "a1c3b2d3",
                "a1b2c2c2b1a3a4d2d2d1e3d4d4d4c4b4b5e4e5d5"),
            // 9: Amber quay
            new Route(
                "e1e2e3e4d4c4c3d3d2c2b2a2a1|d2d1c1b1",
                "e5d5c5b5a5a4a3b3|b5b4",
                "e3c4d2b5", "c4b5c1d5",
                "c4c4c4c1e2e3e3e4e4d4c3d3d3d2d2c2b2a2d1b1a4a3a3b4"),
            // 10: Star clock
            new Route(
                "a1b1b2c2d2d1e1f1f2f3|a1a2a3b3c3c4b4|b1c1|d2e2e3",
                "f6f5f4e4d4d5c5b5a5a4|d4d3|f5e5e6d6c6b6a6",
                "b2d1f2c3d4f5", "b2d1f2f5c1e5",
                "b2f2f2c1c1b1a2a3a3b3c3c3c3c4c4b4d2d2e1f1e2e2d4d4f4e4d5c5b5a5e6e6c6"),
            // 11: Night watch
            new Route(
                "f1e1d1c1b1a1a2a3b3c3c2d2e2|a2b2|c3c4b4a4a5",
                "a6b6c6c5d5d4d3e3f3f2|c5b5|d5e5e4f4f5f6e6d6",
                "a2b3c3c2d4f3e4", "a2c2b3d4d2b6",
                "a2a2b3b3b3d2e1d1c1b1a1a1a3a3c3c3b2c4c4b4a4a4a4c6c6c5b5d3d3d3d5e3f3f3f3e5e4e4f4f4f6f6e6"),
            // 12: Home waters
            new Route(
                "a1b1c1d1e1f1f2f3f4f5f6e6d6c6b6a6a5|a1a2a3a4",
                "b3b2c2d2e2e3e4e5d5c5b5b4c4d4d3c3",
                "c1f1f4f6c6a2e2e4b5d4", "c1f4f1f6c6e4b5d4",
                "c1c1c1f1f1c6c6c6b5b5b5a2a2a3a4a4b1d1e1f2f3f5e6d6b6a6a6a6b2b2c2d2e2e2e2e3e5e5e5d5c5b4b4b4c4d3d3d3"),
        };

        private int Cell(string run, int at)
        {
            int x = run[at] - 'a', y = run[at + 1] - '1';
            if (x < 0 || y < 0 || x >= Size || y >= Size)
                throw new InvalidOperationException("Waymark outside this bay.");
            return y * Size + x;
        }

        private void Trace(Route route)
        {
            var owner = new int[Ports.Length];
            var incoming = new int[Ports.Length];
            void Course(string course, int source)
            {
                bool main = true;
                foreach (string leg in course.Split('|'))
                {
                    int from = Cell(leg, 0);
                    if (main)
                    {
                        if (owner[from] != 0) throw new InvalidOperationException("Springs must be separate.");
                        owner[from] = Spring[from] = source;
                        Fixed[from] = true;
                    }
                    else if (owner[from] != source) throw new InvalidOperationException("Unattached tributary.");
                    for (int k = 2; k < leg.Length; k += 2)
                    {
                        int to = Cell(leg, k);
                        if (owner[to] != 0) throw new InvalidOperationException("Duplicate waymark.");
                        int d = 0;
                        while (d < 4 && Neighbour(from, d) != to) d++;
                        if (d == 4) throw new InvalidOperationException("Skipped a channel.");
                        Ports[from] |= 1 << d;
                        incoming[to] = Ports[to] = 1 << ((d + 2) % 4);
                        owner[to] = source;
                        from = to;
                    }
                    if (main)
                    {
                        main = false;
                        Beacon[from] = source;
                        Fixed[from] = true;
                    }
                }
            }
            Course(route.MoonRun, Moon);
            Course(route.SunRun, Sun);
            for (int n = 0; n < route.Gates.Length; n += 2)
            {
                int i = Cell(route.Gates, n);
                if (Fixed[i] || Inlet[i] != 0 || (Ports[i] & (Ports[i] - 1)) == 0)
                    throw new InvalidOperationException("A gate must sit inside a canal.");
                Inlet[i] = incoming[i];
                Gates++;
            }
            for (int i = 0; i < Ports.Length; i++)
            {
                if (Ports[i] == 0) throw new InvalidOperationException("Missing island.");
                if (Symmetry(i) == 1) Fixed[i] = true;
            }
            for (int n = 0; n < route.Pairs.Length; n += 4)
            {
                int i = Cell(route.Pairs, n), j = Cell(route.Pairs, n + 2);
                if (Fixed[i] || Fixed[j] || i == j || partners[i] != -1 || partners[j] != -1 ||
                    Symmetry(i) != Symmetry(j) || Pairs == 4)
                    throw new InvalidOperationException("Incompatible signals.");
                partners[i] = j;
                partners[j] = i;
                signals[i] = signals[j] = ++Pairs;
            }
        }

        private int Scatter(Route route)
        {
            var counts = new int[Ports.Length];
            for (int k = 0; k < route.Turns.Length; k += 2)
            {
                int i = Cell(route.Turns, k);
                int pair = partners[i];
                int index = pair < 0 ? i : Math.Min(i, pair);
                if (Fixed[i] || ++counts[index] >= Symmetry(i))
                    throw new InvalidOperationException("Redundant reference move.");
                Spin(i, 3);
            }
            return route.Turns.Length / 2;
        }

        // A queue item is a cell and ONE flag. Propagating both independently
        // prevents queue order from hiding a contaminated branch. Depth measures
        // the earliest arrival. A gate accepts water only through its marked inlet.
        private void FillBothSprings()
        {
            Conflicts = ClosedGates = Lit = 0;
            queue.Clear();
            for (int i = 0; i < Ports.Length; i++)
            {
                Currents[i] = Spring[i];
                Blocked[i] = false;
                Depth[i] = Spring[i] == 0 ? -1 : 0;
                if (Spring[i] != 0) queue.Enqueue(i * 4 + Spring[i]);
            }
            while (queue.Count > 0)
            {
                int item = queue.Dequeue();
                int i = item / 4, flag = item & Mixed;
                for (int d = 0; d < 4; d++)
                {
                    int port = 1 << d;
                    if ((Ports[i] & port) == 0 || Inlet[i] == port) continue;
                    int j = Neighbour(i, d);
                    int opposite = 1 << ((d + 2) % 4);
                    if (j < 0 || (Ports[j] & opposite) == 0 || (Currents[j] & flag) != 0) continue;
                    if (Inlet[j] != 0 && Inlet[j] != opposite)
                    {
                        Blocked[j] = true;
                        continue;
                    }
                    Currents[j] |= flag;
                    if (Depth[j] == -1) Depth[j] = Depth[i] + 1;
                    queue.Enqueue(j * 4 + flag);
                }
            }
            for (int i = 0; i < Ports.Length; i++)
            {
                if (Blocked[i]) ClosedGates++;
                if (Currents[i] == 0) continue;
                Wet[i] = true;
                Connected++;
                if (IsLit(i)) Lit++;
                if (Currents[i] == Mixed || Beacon[i] != 0 && !IsLit(i)) Conflicts++;
                for (int d = 0; d < 4; d++)
                {
                    if ((Ports[i] & (1 << d)) == 0) continue;
                    int j = Neighbour(i, d);
                    if (j < 0 || (Ports[j] & (1 << ((d + 2) % 4))) == 0) Leaks++;
                }
            }
            Conflicts += ClosedGates;
        }
    }
}
