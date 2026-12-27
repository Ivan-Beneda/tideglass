using UnityEngine;

namespace Tideglass
{
    // One batch of scenery. Only mechanisms, animals and playable pieces move.
    public sealed class Islands
    {
        public const float Spacing = 2.06f;
        readonly Canals board;
        readonly Material mat;
        readonly Transform root, boat, wake, marker, partnerMarker;
        readonly Transform wheel;
        private readonly Transform[] pennants = new Transform[4];
        public void SetPennants(int raised)
        {
            if (!board.Keepers) return;
            for (int k = 0; k < pennants.Length; k++)
                pennants[k].gameObject.SetActive((raised & (1 << k)) != 0);
        }
        private readonly Transform[] gulls = new Transform[3];
        private readonly Transform[] rays = new Transform[3];
        readonly Transform[] tiles, streams;
        readonly float[] target, angle, fillAt;
        readonly MeshRenderer[] surfaces;
        readonly MaterialPropertyBlock water = new MaterialPropertyBlock();
        static readonly int Current = Shader.PropertyToID("_Current"), Course = Shader.PropertyToID("_Course");
        readonly Transform[] lanterns;
        private bool still, overhead;
        public void SetView(bool top)
        {
            overhead = top;
            camera.transform.rotation = top ? Quaternion.Euler(86f, 0, 0) : Quaternion.Euler(54f, -22f, 0);
            camera.transform.position = Vector3.up * .27f - camera.transform.forward * 34;
        }
        public void SetStill(bool value)
        {
            still = value;
            mat.SetVector("_Reef", new Vector4(radius, board.Tide ? 1 : board.Keepers ? .38f : 0, board.Level, value ? 1 : 0));
            if (value) Refresh(true);
        }
        private bool flowing;
        readonly Camera camera;
        readonly float radius;
        public Islands(Canals board, Material mat, Camera camera)
        {
            this.board = board;
            this.mat = mat;
            this.camera = camera;
            radius = board.Size * Spacing * .5f;
            SetStill(false);
            root = new GameObject("Tideglass bay").transform;
            camera.orthographic = true;
            SetView(false);
            var sea = new CoastMesh();
            sea.Box(0, -.415f, 0, 90, .07f, 90, 0x098ead, 0, 0, .2f);
            sea.Make("Lagoon", root, mat, false);
            var cliffs = new CoastMesh();
            float k = radius;
            Reef(cliffs, -k - 2.25f, 1.05f * k, 1.22f, false);
            Reef(cliffs, k + 2.55f, -k * .68f, 1.32f, true);
            Reef(cliffs, k + 2.9f, k + 2.2f, .74f, false);
            float millX = -k - 2.01f, millZ = -k - 1.47f;
            cliffs.Cone(millX, -.74f, millZ, .99f, .726f, .826f, 0xd69555, 11);
            cliffs.Cone(millX, .079f, millZ, .74f, .63f, .12f, 0xffdc93, 10);
            cliffs.Mill(millX, millZ);
            cliffs.Quay(-k - 2.15f, k * 1.05f - .95f);
            var mill = new CoastMesh(); mill.Wheel();
            wheel = mill.Make("Tide wheel", root, mat);
            wheel.localPosition = new Vector3(millX, .179f, millZ - .776f);
            var seabird = new CoastMesh(); seabird.Gull();
            for (int j = 0; j < gulls.Length; j++)
            {
                gulls[j] = seabird.Make("Tern " + (j + 1), root, mat, false);
                gulls[j].localScale = Vector3.one * (j == 0 ? .78f : j == 1 ? .57f : .45f);
            }
            for (int i = 0; i < 42; i++)
            {
                float a = i * 2.39996f, r = radius * 1.52f + 1.6f + Mathf.Sin(i * .51f) * .7f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r * .9f;
                if (Mathf.Abs(x) < k + .55f && Mathf.Abs(z) < k + .55f) continue;
                cliffs.Cone(x, -.45f, z, .13f + .09f * (i % 4), .072f, .21f + .05f * (i % 6), i % 2 == 0 ? 0xc38d5a : 0x96a2a3, 5);
            }
            if (board.Keepers)
            {
                float x = radius + 3.18f, z = -radius * .68f - .4f;
                cliffs.Cone(x,.11f,z,.056f,.032f,1.96f,0x714026,6);
                cliffs.Cone(x,2.025f,z,.072f,.032f,.13f,0xffcb43,6);
                for (int n = 0; n < pennants.Length; n++)
                {
                    var pennant = new CoastMesh(); pennant.Pennant(n);
                    pennants[n] = pennant.Make("Delivery " + (n+1), root, mat, false);
                    pennants[n].localPosition = new Vector3(x,1.86f-.36f*n,z);
                    pennants[n].gameObject.SetActive(false);
                }
            }
            cliffs.Make("Palms, sand and watchtower", root, mat);
            var vessel = new CoastMesh();
            vessel.Cutter();
            boat = vessel.Make("Two-sail cutter", root, mat);
            var foam = new CoastMesh();
            for (int d = -1; d <= 1; d += 2)
                for (int j = 0; j < 5; j++)
                    foam.Box(d * (.215f + .076f * j), 0, -.22f * j, .046f - .006f * j, .008f,
                        .22f - j * .014f, j < 3 ? 0x9fe5db : 0x70cfc9, 0, -d * 18, .66f);
            wake = foam.Make("Wake", root, mat, false);
            if (board.Tide)
            {
                var school = new CoastMesh();
                school.Ray();
                for (int i = 0; i < rays.Length; i++)
                {
                    rays[i] = school.Make("Eagle ray " + i, root, mat, false);
                    rays[i].localScale = Vector3.one * (i == 0 ? .9f : i == 1 ? .55f : .45f);
                }
            }
            tiles = new Transform[board.Ports.Length];
            streams = new Transform[tiles.Length];
            target = new float[tiles.Length];
            angle = new float[tiles.Length];
            surfaces = new MeshRenderer[tiles.Length];
            lanterns = new Transform[tiles.Length];
            fillAt = new float[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) CreateTile(i);
            var frame = new CoastMesh();
            for (int i = 0; i < 4; i++)
            {
                var a = Quaternion.Euler(0, i * 90, 0) * Vector3.forward * .93f;
                frame.Box(a.x, .411f, a.z, 1.99f, .072f, .165f, 0x85421a, 0, i * 90, .58f);
                frame.Box(a.x, .469f, a.z, 1.98f, .062f, .113f, 0xffe128, 0, i * 90, .58f);
            }
            marker = frame.Make("Selected island", root, mat, false);
            if (board.Pairs > 0) partnerMarker = frame.Make("Linked island", root, mat, false);
            Refresh(true);
        }
        static void Reef(CoastMesh m, float x, float z, float r, bool tower)
        {
            m.Cone(x, -.65f, z, 1.35f * r, .96f * r, .66f, 0xebbb76, 11);
            m.Cone(x, -.03f, z, 1.02f * r, .9f * r, .11f, 0xffd88f, 11);
            m.Cone(x, .065f, z, .72f * r, .59f * r, .11f, 0x83ba40, 10);
            if (tower) m.Lighthouse(x, .16f, z, 1.28f * r);
            else { m.Palm(x, .17f, z, 1.53f * r); m.Palm(x - .4f * r, .11f, z - .22f * r, .91f * r); }
            m.Palm(x + .49f * r, .115f, z + .22f * r, .92f * r);
            for (int i = 0; i < 5; i++) m.Cone(x + .3f * i * r - .6f * r, .03f, z - .62f * r, .13f * r, .08f * r, .13f + .08f * (i % 3), 0xba8357, 6);
        }
        Vector3 Pos(int cell)
        {
            float mid = (board.Size - 1) * .5f;
            return new Vector3((cell % board.Size - mid) * Spacing, 0, (mid - cell / board.Size) * Spacing);
        }
        void CreateTile(int i)
        {
            var deck = new CoastMesh();
            deck.Box(0, -.16f, 0, 1.96f, .66f, 1.96f, 0xb27047, .18f);
            deck.Box(0, .1f, 0, 1.99f, .21f, 1.99f, 0xe29d5e, .15f);
            deck.Box(0, .224f, 0, 1.99f, .184f, 1.99f, 0xffda8b, .13f);
            int grass = board.Keepers ? i % 3 == 0 ? 0x79b578 : 0x60b47b : i % 3 == 0 ? 0x9aca49 : 0x88bf44;
            deck.Box(0, .32f, 0, 1.92f, .075f, 1.92f, grass, .11f);
            var wet = new CoastMesh();
            deck.Box(0, .38f, 0, .63f, .109f, .63f, 0x7f522d, .07f);
            deck.Box(0, .434f, 0, .47f, .017f, .47f, 0x493935);
            wet.Box(0, .453f, 0, .464f, .03f, .464f, 0x00d7f0, 0, 0, .5f);
            int ports = board.Ports[i];
            for (int d = 0; d < 4; d++)
            {
                Quaternion q = Quaternion.Euler(0, 90 * d, 0);
                if ((ports & (1 << d)) != 0)
                {
                    Vector3 a = q * Vector3.forward * .62f;
                    deck.Box(a.x, .395f, a.z, .6f, .09f, .765f, 0x895739, 0, 90 * d);
                    deck.Box(a.x, .441f, a.z, .47f, .012f, .808f, 0x493935, 0, 90 * d);
                    wet.Box(a.x, .453f, a.z, .46f, .03f, .812f, 0x05d9f6, 0, 90 * d, .6f);
                    for (int j = 0; j < 2; j++)
                    {
                        Vector3 b = a + q * Vector3.right * (.276f * (2 * j - 1));
                        deck.Box(b.x, .456f, b.z, .095f, .075f, .781f, 0xf6c57f, .017f, 90 * d);
                    }
                }
                else
                {
                    Vector3 end = q * Vector3.forward * .268f;
                    deck.Box(end.x, .462f, end.z, .6f, .09f, .099f, 0xe5ae65, 0, 90 * d);
                }
                Vector3 corner = q * new Vector3(.66f, .355f, .66f);
                if (board.Keepers && board.Inlet[i] == 1 << d) deck.Sluice(d);
                if (d == 3 && (board.Keepers ? board.Spring[i] != 0 : i == 0))
                {
                    deck.Cone(corner.x, .35f, corner.z, .29f, .22f, .13f, 0x496a6d);
                    int colour = board.Keepers && board.Spring[i] == Canals.Sun ? 0xff9519 : 0x07bddd;
                    deck.Cone(corner.x, .48f, corner.z, .22f, .16f, .32f, colour);
                    deck.Cone(corner.x, .8f, corner.z, .17f, .01f, .25f, 0xc0ffff);
                }
                else if (d == 1 && (board.Keepers ? board.Beacon[i] != 0 : i == tiles.Length - 1))
                {
                    bool solar = board.Keepers && board.Beacon[i] == Canals.Sun;
                    deck.Lighthouse(corner.x, .35f, corner.z, .72f,
                        board.Keepers ? solar ? 0xf98b21 : 0x178bb3 : 0xe5472f);
                    var lamp = new CoastMesh();
                    lamp.Cone(corner.x, 1.456f, corner.z, .11f, .036f, .195f, solar ? 0xffb93a : 0x73fafb, 8);
                    lamp.Cone(corner.x, 1.635f, corner.z, .053f, .019f, .06f, 0xfffdd8, 8);
                    lanterns[i] = lamp.Make("Beacon", root, mat, false);
                    lanterns[i].localPosition = Pos(i);
                }
                else if (board.Fixed[i]) deck.Cone(corner.x, .348f, corner.z, .105f, .084f, .09f, 0x657077, 6);
                else if ((i * 3 + d) % 7 == 0) deck.Palm(corner.x, .353f, corner.z, .52f);
                else
                {
                    deck.Cone(corner.x, .355f, corner.z, .143f, .09f, .095f, 0x4ea042, 6);
                    if ((i + d) % 4 == 0) deck.Cone(corner.x - .09f, .39f, corner.z, .06f, .045f, .084f, 0xff9f30, 6);
                }
            }
            tiles[i] = deck.Make("Canal " + (i + 1), root, mat);
            tiles[i].localPosition = Pos(i);
            streams[i] = wet.Make("Water", tiles[i], mat, false);
            surfaces[i] = streams[i].GetComponent<MeshRenderer>();
        }
        private void Surface(int i)
        {
            if (lanterns[i])
                lanterns[i].gameObject.SetActive(board.Keepers ? board.IsLit(i) : board.Wet[i]);
            if (!board.Wet[i]) return;
            Vector3 from = Vector3.zero;
            for (int d = 0; d < 4; d++)
            {
                int j = board.Neighbour(i, d);
                if (j < 0 || !board.Wet[j] || board.Depth[j] != board.Depth[i] - 1) continue;
                if ((board.Ports[i] & (1 << d)) == 0 || (board.Ports[j] & (1 << ((d + 2) % 4))) == 0) continue;
                if (board.Keepers && board.Inlet[i] != 0 && board.Inlet[i] != 1 << d) continue;
                from = (Pos(j) - Pos(i)) * .5f;
                break;
            }
            Vector3 centre = Pos(i);
            water.SetVector(Course, new Vector4(centre.x, centre.z, from.x, from.z));
            water.SetFloat(Current, board.Keepers ? board.Currents[i] : 0);
            surfaces[i].SetPropertyBlock(water);
        }

        // Propagate the visual wave by graph distance. Gameplay never waits
        // for the wave, so a quick undo cannot leave a dry channel filled.
        private void Refresh(bool instant)
        {
            int front = int.MaxValue;
            for (int i = 0; i < streams.Length; i++)
                if (board.Wet[i] && !streams[i].gameObject.activeSelf) front = Mathf.Min(front, board.Depth[i]);
            flowing = false;
            for (int i = 0; i < streams.Length; i++)
            {
                Surface(i);
                bool wasWet = streams[i].gameObject.activeSelf;
                if (instant || !board.Wet[i] || wasWet)
                {
                    if (wasWet != board.Wet[i]) streams[i].gameObject.SetActive(board.Wet[i]);
                    fillAt[i] = 0;
                    streams[i].localScale = Vector3.one;
                    continue;
                }
                fillAt[i] = Time.time + .04f + Mathf.Min(.41f, .036f * (board.Depth[i] - front));
                flowing = true;
            }
        }
        public void Turn(int cell, int sign)
        {
            target[cell] += 90f * sign;
            int other = board.Partner(cell);
            if (other >= 0) target[other] += 90f * sign;
            Refresh(still);
        }
        public Vector2 SignalPosition(int cell)
        {
            // Fixed on the grassy NW corner, away from the centre of a rotating canal.
            var point = camera.WorldToScreenPoint(Pos(cell) + new Vector3(-.655f, .48f, .625f));
            return new Vector2(point.x, Screen.height - point.y);
        }
        public Vector2 ChannelPosition(int cell, bool lighthouse = false)
        {
            var point = camera.WorldToScreenPoint(Pos(cell) + (lighthouse ?
                new Vector3(.654f, 1.219f, -.637f) : new Vector3(0, .57f, 0)));
            return new Vector2(point.x, Screen.height - point.y);
        }
        public Vector2 GatePosition(int cell, out Vector2 direction)
        {
            int dir = board.Inlet[cell] == 1 ? 0 : board.Inlet[cell] == 2 ? 1 : board.Inlet[cell] == 4 ? 2 : 3;
            Vector3 outward = Quaternion.Euler(0, 90 * dir + angle[cell] - target[cell], 0) * Vector3.forward;
            var centre = tiles[cell].localPosition + Vector3.up * .55f;
            Vector2 start = camera.WorldToScreenPoint(centre + outward * (.606f * tiles[cell].localScale.x));
            Vector2 end = camera.WorldToScreenPoint(centre);
            direction = new Vector2(end.x - start.x, start.y - end.y).normalized;
            return new Vector2(start.x, Screen.height - start.y);
        }
        public int Pick(Vector2 screen)
        {
            Ray ray = camera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, -.4f);
            if (!plane.Raycast(ray, out float distance)) return -1;
            var p = ray.GetPoint(distance);
            int x = Mathf.FloorToInt((p.x + radius) / Spacing), y = Mathf.FloorToInt((radius - p.z) / Spacing);
            return x < 0 || x >= board.Size || y < 0 || y >= board.Size ? -1 : y * board.Size + x;
        }
        public void Tick(float time, int marked, float header = 0, float footer = 0)
        {
            camera.orthographicSize = overhead
                ? Mathf.Max(radius * 1.615f + .54f, (radius * 1.065f + .185f) / camera.aspect)
                : Mathf.Max(radius * 1.41f + 1.06f, (radius * 1.43f + .59f) / camera.aspect);
            // The centre of every playable tile must remain clear of both
            // control bars, including the two-line header on square viewports.
            float half = camera.orthographicSize;
            float ext = (overhead ? 1f : 1.055f) * radius + .22f;
            float free = Mathf.Max(.48f, 1 - (header + footer) / Screen.height);
            half = Mathf.Max(half, ext / free);
            camera.orthographicSize = half;
            float slack = .5f * Screen.height * (1 - ext / half);
            float lift = Mathf.Max(0, footer - slack) - Mathf.Max(0, header - slack);
            camera.transform.position = Vector3.up * .27f - camera.transform.forward * 34
                - camera.transform.up * (lift * 2 * half / Screen.height);
            if (still) time = 0;
            if (board.Keepers)
                for (int k = 0; k < pennants.Length; k++)
                    pennants[k].localRotation = Quaternion.Euler(0, -25 + Mathf.Sin(time*4f+k*.82f)*9f, 0);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (angle[i] == target[i]) continue;
                angle[i] = still ? target[i] : Mathf.MoveTowards(angle[i], target[i], 490f * Time.deltaTime);
                tiles[i].localRotation = Quaternion.Euler(0, angle[i], 0);
                float midTurn = angle[i] == target[i] ? 0 : Mathf.Abs(Mathf.Sin(angle[i] * 2f * Mathf.Deg2Rad));
                float fit = 1 - .27f * midTurn;
                tiles[i].localScale = new Vector3(fit, 1, fit);
                tiles[i].localPosition = Pos(i) + Vector3.up * (.239f * midTurn);
            }
            if (flowing)
            {
                flowing = false;
                for (int i = 0; i < streams.Length; i++)
                {
                    if (fillAt[i] <= 0) continue;
                    float progress = Mathf.Clamp01((time - fillAt[i]) / .12f);
                    if (progress >= 1) fillAt[i] = 0;
                    else flowing = true;
                    if (progress <= 0) continue;
                    if (!streams[i].gameObject.activeSelf) streams[i].gameObject.SetActive(true);
                    streams[i].localScale = new Vector3(progress, 1, progress);
                }
            }
            if (partnerMarker)
            {
                int j = board.Partner(marked);
                partnerMarker.gameObject.SetActive(j >= 0 && !board.Solved);
                if (j >= 0) partnerMarker.localPosition = Pos(j) + Vector3.up * (.14f + .065f * Mathf.Sin(5 * time));
            }
            marker.gameObject.SetActive(marked >= 0 && !board.Solved);
            if (marked >= 0) marker.localPosition = Pos(marked) + Vector3.up * (.14f + .065f * Mathf.Sin(5 * time));
            if (still) wheel.localRotation = Quaternion.identity;
            else wheel.Rotate(0, 0, Time.deltaTime * (8f + 32f * board.Connected / board.Ports.Length));
            for (int i = 0; i < gulls.Length; i++)
            {
                // A fixed bank along the west shoal keeps the birds off playable tiles.
                float a = time * .194f + 1.23f - .162f * i + board.Level * .43f;
                float run = radius * .95f;
                float reach = .53f + .116f * i;
                float yawBird = Mathf.Atan2(-reach * Mathf.Sin(a), run * Mathf.Cos(a)) * Mathf.Rad2Deg;
                gulls[i].localPosition = new Vector3(-radius - 2.31f + reach * Mathf.Cos(a) - .29f * i,
                    1.632f + .205f * Mathf.Cos(2*a) + .086f*i, run * Mathf.Sin(a) - 1.31f);
                gulls[i].localRotation = Quaternion.Euler(0, yawBird, -13f * Mathf.Sin(a));
            }
            float t = time * .24f;
            float yaw = Mathf.Atan2(-.64f * Mathf.Sin(t), .9f * Mathf.Cos(t)) * Mathf.Rad2Deg;
            boat.localPosition = new Vector3(radius + 1.57f + .64f * Mathf.Cos(t),
                -.264f + .029f * Mathf.Sin(time * 1.6f), radius * .70f + .9f * Mathf.Sin(t));
            boat.localRotation = Quaternion.Euler(3 * Mathf.Cos(time * 1.4f), yaw, 5 * Mathf.Sin(time * 2));
            wake.localPosition = new Vector3(boat.localPosition.x, -.357f, boat.localPosition.z);
            wake.localRotation = Quaternion.Euler(0, yaw, 0);
            wake.localScale = new Vector3(1 + .09f * Mathf.Sin(time * 1.2f), 1, .95f + .13f * Mathf.Cos(time * 2));
            if (board.Tide)
            {
                // Three trajectories are tangent to an ellipse below the south coast.
                for (int i = 0; i < rays.Length; i++)
                {
                    float a = time * .122f + .4f - .28f * i + board.Level * .24f;
                    float x = radius * 1.05f + (i == 1 ? .35f : 0);
                    float z = .5f + .1f * i;
                    rays[i].localPosition = new Vector3(x * Mathf.Sin(a), -.369f,
                        -radius - 1.76f + z * Mathf.Cos(a) + (i == 1 ? .42f : i == 2 ? -.38f : 0));
                    rays[i].localRotation = Quaternion.Euler(0,
                        Mathf.Atan2(x * Mathf.Cos(a), -z * Mathf.Sin(a)) * Mathf.Rad2Deg, 0);
                }
            }
        }
        public void Dispose()
        {
            // During shutdown Unity can unload the island hierarchy before the camera.
            if (!root) return;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true)) if (filter && filter.sharedMesh) Object.Destroy(filter.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
