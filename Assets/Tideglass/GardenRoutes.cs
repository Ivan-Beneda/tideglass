using System;

namespace Tideglass
{
    // A brass flower turns its own quarter and drives the plain pieces in
    // reverse. Other hubs and the two stone end points have independent axles.
    public sealed partial class Canals
    {
        private readonly int[] flowers;
        public int FlowerCount { get; private set; }
        public bool Gardens => Chart == SeaChart.Gardens;
        public int Flower(int i) => Gardens && (uint)i < (uint)Ports.Length ? flowers[i] : 0;
        public int FirstFlower => Gardens ? Array.FindIndex(flowers, f => f != 0) : -1;

        // A garden starts at A1. A vertical bar continues from a planted
        // junction. "b22" means the B2 hub needs two clockwise turns in the
        // reference route. Its four corner contacts are optional.
        private readonly struct Garden
        {
            public readonly string Channel, Wheels, Diagonals;
            public Garden(string channel, string wheels, string diagonals)
            {
                Channel = channel; Wheels = wheels; Diagonals = diagonals;
            }
        }

        private static readonly Garden[] Terraces =
        {
            // 1 · First petal
            new Garden("a1a2b2b1c1c2c3|a2a3b3",
                "b21", ""),
            // 2 · Two wheelers
            new Garden("a1b1b2c2c1|b2a2a3b3c3",
                "b11c22", ""),
            // 3 · Clover
            new Garden("a1b1c1c2b2b3c3|b2a2a3",
                "a22c21b33", ""),
            // 4 · Rills
            new Garden("a1b1b2c2c3d3d4|a1a2a3b3b4a4|b4c4|c2c1d1d2",
                "b22c31d12a33", ""),
            // 5 · Cedar mill
            new Garden("a1a2b2b1c1c2d2d1|d2d3c3b3a3a4b4c4d4",
                "b21c23d31a32c12", ""),
            // 6 · The potter
            new Garden("a1b1c1c2d2d1|b1b2a2a3a4b4b3c3c4d4d3",
                "b12c23a22b31c42d33", ""),
            // 7 · Four corners
            new Garden("a1b1b2a2a3b3b4a4a5b5c5c4d4d5e5|b1c1c2d2d1e1e2e3d3c3|e3e4",
                "b21", "b2"),
            // 8 · Orchid court
            new Garden("a1a2a3b3b2c2c1b1|c2d2d1e1e2e3d3c3c4b4a4a5b5c5d5e5|d5d4e4",
                "b22d22a31c41d51", "b2d2c4"),
            // 9 · Under the orange trees
            new Garden("a1b1c1c2b2a2a3a4b4b3c3c4d4d3e3e2d2d1e1|e3e4e5d5c5b5a5",
                "c12e11a23b32d33c41d41a52", "e1a2c4d4"),
            // 10 · Cascade
            new Garden("a1b1b2a2a3b3b4a4a5b5b6a6|b6c6d6d5c5c4d4d3c3c2d2d1c1|d1e1f1f2e2e3f3f4e4e5f5f6e6",
                "a21b32f21e32e43c11b43e52c41b63e21d62", "f2e3b6e2"),
            // 11 · Irrigation day
            new Garden("a1a2b2b1c1c2d2d1e1e2f2f1|f2f3e3e4f4f5e5e6f6|e6d6d5c5c6b6a6a5b5b4a4a3b3c3c4d4d3",
                "c32a63f11f53a51a41e32d63d52c11c52e21b22f41d33a32", "a4e3c5d3"),
            // 12 · Garden of the tides
            new Garden("a1b1b2a2a3a4b4b3c3c2c1d1d2e2e1f1f2f3e3d3d4e4f4f5f6e6e5d5d6c6c5c4|c5b5a5a6b6",
                "b23a62c53c11d22b43d52e23a41c43b32f43d31e63b63e52e12f31", "b4e2b3e5"),
        };

        // Clockwise from north or north-east. This single stencil drives
        // simulation, previews, descriptions, animation, undo and replay.
        public int Follower(int hub, int direction)
        {
            int type = Flower(hub);
            if (type == 0 || (uint)direction >= 4) return -1;
            int next = Neighbour(hub, direction);
            if (type == 2 && next >= 0) next = Neighbour(next, (direction + 1) & 3);
            return next > 0 && next < Ports.Length - 1 && flowers[next] == 0 && Ports[next] != 15 ? next : -1;
        }

        public int Drives(int hub)
        {
            int n = 0;
            for (int d = 0; d < 4; d++) if (Follower(hub, d) >= 0) n++;
            return n;
        }

        public int Driver(int cell)
        {
            if (!Gardens || cell < 0 || cell >= Ports.Length) return -1;
            if (Flower(cell) != 0) return cell;
            for (int i = 0; i < flowers.Length; i++)
                if (flowers[i] != 0)
                    for (int d = 0; d < 4; d++) if (Follower(i, d) == cell) return i;
            return -1;
        }

        private void Plant(Garden plan)
        {
            foreach (string reach in plan.Channel.Split('|'))
            {
                int from = Cell(reach, 0);
                if (from != 0 && Ports[from] == 0) throw new InvalidOperationException("Detached rill.");
                for (int k = 2; k < reach.Length; k += 2)
                {
                    int to = Cell(reach, k), d = 0;
                    while (d < 4 && Neighbour(from, d) != to) d++;
                    if (d == 4 || Ports[to] != 0) throw new InvalidOperationException("Invalid garden track.");
                    Ports[from] |= 1 << d;
                    Ports[to] = 1 << ((d + 2) & 3);
                    from = to;
                }
            }
            for (int i = 0; i < Ports.Length; i++)
            {
                if (Ports[i] == 0) throw new InvalidOperationException("Unplanted cell.");
                Fixed[i] = true;
            }
            for (int k = 0; k < plan.Wheels.Length; k += 3)
            {
                int hub = Cell(plan.Wheels, k);
                // Each shaft has one unambiguous orientation on the reference path.
                if (hub == 0 || hub == Ports.Length - 1 || flowers[hub] != 0 || Period(Ports[hub]) != 4)
                    throw new InvalidOperationException("Invalid flower.");
                flowers[hub] = 1;
                Fixed[hub] = false;
                FlowerCount++;
            }
            for (int k = 0; k < plan.Diagonals.Length; k += 2)
            {
                int hub = Cell(plan.Diagonals, k);
                if (flowers[hub] != 1) throw new InvalidOperationException("Missing diagonal hub.");
                flowers[hub] = 2;
            }
        }

        private int Wind(Garden plan)
        {
            int count = 0;
            for (int k = 0; k < plan.Wheels.Length; k += 3)
            {
                int hub = Cell(plan.Wheels, k), steps = plan.Wheels[k + 2] - '0';
                if (steps < 1 || steps > 3 || Drives(hub) == 0)
                    throw new InvalidOperationException("A flower must turn a real channel.");
                Spin(hub, 4 - steps);
                count += steps;
            }
            return count;
        }
    }
}
