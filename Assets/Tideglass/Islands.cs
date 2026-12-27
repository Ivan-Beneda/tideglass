using UnityEngine;

namespace Tideglass
{
    // One batch of scenery. Only mechanisms, animals and playable pieces move.
    public sealed class Islands
    {
        public const float Spacing = 2.06f;
        Canals board;
        readonly Material mat;
        readonly Transform root, boat, wake, marker, partnerMarker;
        readonly Transform wheel;
        private readonly Transform[] contacts = new Transform[4];
        private readonly Transform[] dials;
        private Transform lily, bud;
        private float growth;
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
            camera.transform.rotation = top ? Quaternion.Euler(86f, 0, 0) : Quaternion.Euler(57f, -17f, 0);
            camera.transform.position = Vector3.up * .27f - camera.transform.forward * 34;
        }
        public void SetStill(bool value)
        {
            still = value;
            mat.SetVector("_Reef", new Vector4(radius, (int)board.Chart, board.Level, value ? 1 : 0));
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
            cliffs.HarbourGarden(radius, board.Chart, board.Level);
            float millX = -k - 2.01f, millZ = -k - 1.47f;
            var mill = new CoastMesh(); mill.Wheel();
            wheel = mill.Make("Tide wheel", root, mat);
            wheel.localPosition = new Vector3(millX, .179f, millZ - .776f);
            var seabird = new CoastMesh(); seabird.Gull();
            for (int j = 0; j < gulls.Length; j++)
            {
                gulls[j] = seabird.Make("Tern " + (j + 1), root, mat, false);
                gulls[j].localScale = Vector3.one * (j == 0 ? .78f : j == 1 ? .57f : .45f);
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
            cliffs.Make("The glazed terraces", root, mat);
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
            dials = new Transform[tiles.Length];
            streams = new Transform[tiles.Length];
            target = new float[tiles.Length];
            angle = new float[tiles.Length];
            surfaces = new MeshRenderer[tiles.Length];
            lanterns = new Transform[tiles.Length];
            fillAt = new float[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) CreateTile(i);
            var frame = new CoastMesh(); frame.Selection(false);
            marker = frame.Make("Selected island", root, mat, false);
            var neighbour = new CoastMesh(); neighbour.Selection(true);
            if (board.Pairs > 0) partnerMarker = neighbour.Make("Linked island", root, mat, false);
            if (board.Gardens)
            {
                for (int d = 0; d < 4; ++d)
                    contacts[d] = neighbour.Make("Gear contact " + (d+1), root, mat, false);
            }
            Refresh(true);
            Tick(Time.time,-1);
        }

        Vector3 Pos(int cell)
        {
            float mid = (board.Size - 1) * .5f;
            return new Vector3((cell % board.Size - mid) * Spacing, 0, (mid - cell / board.Size) * Spacing);
        }
        void CreateTile(int i)
        {
            var deck = new CoastMesh();
            var wet = new CoastMesh();
            bool anchored = board.Fixed[i] && (!board.Gardens || board.Driver(i) < 0);
            int tint = board.Gardens ? 0x167978 : board.Keepers ? 0x1e5191 : board.Tide ? 0x2867ac : 0x187b9a;
            deck.Plinth(anchored,tint);
            deck.Carve(wet,board.Ports[i],tint);
            for (int d = 0; d < 4; d++)
            {
                var corner = Quaternion.Euler(0,90*d,0) * new Vector3(.641f,.37f,.641f);
                if (board.Keepers && board.Inlet[i] == 1 << d) deck.Sluice(d);
                if (d == 3 && (board.Keepers ? board.Spring[i] != 0 : i == 0))
                {
                    bool solar = board.Keepers && board.Spring[i] == Canals.Sun;
                    deck.Source(corner,solar ? 0xff9519 : 0x07bddd);
                }
                else if (d == 1 && (board.Keepers ? board.Beacon[i] != 0 : i == tiles.Length - 1))
                {
                    if (board.Gardens)
                    {
                        deck.Cone(corner.x,.37f,corner.z,.301f,.261f,.083f,0x195d70,18);
                        deck.Cone(corner.x,.452f,corner.z,.261f,.294f,.046f,0xf5b84f,18);
                        var bloom = new CoastMesh();
                        bloom.WaterLily(board.Level);
                        lily = bloom.Make("Lotus",root,mat);
                        lily.localPosition = Pos(i)+corner+Vector3.up*.121f;
                        var seed = new CoastMesh();
                        seed.Cone(0,0,0,.098f,.14f,.138f,0x377c67);
                        seed.Cone(0,.138f,0,.14f,.035f,.138f,0xe87692);
                        bud = seed.Make("Lotus bud",root,mat);
                        bud.localPosition = lily.localPosition;
                    }
                    else
                    {
                        bool solar = board.Keepers && board.Beacon[i] == Canals.Sun;
                        deck.Lighthouse(corner.x,.37f,corner.z,.72f,
                            board.Keepers ? solar ? 0xf98b21 : 0x178bb3 : 0xe5472f);
                        var lamp = new CoastMesh();
                        lamp.Cone(corner.x,1.479f,corner.z,.11f,.036f,.195f,solar ? 0xffb93a : 0x73fafb,8);
                        lamp.Cone(corner.x,1.658f,corner.z,.053f,.019f,.06f,0xfffdd8,8);
                        lanterns[i] = lamp.Make("Beacon",root,mat,false);
                        lanterns[i].localPosition = Pos(i);
                    }
                }
                else deck.Sprig(d,i+d+board.Level,anchored,tint);
            }
            tiles[i] = deck.Make("Canal " + (i + 1), root, mat);
            tiles[i].localPosition = Pos(i);
            streams[i] = wet.Make("Water", tiles[i], mat, false);
            surfaces[i] = streams[i].GetComponent<MeshRenderer>();
            if (board.Flower(i) != 0)
            {
                var dial = new CoastMesh(); dial.Dial(board.Flower(i));
                dials[i] = dial.Make("Flower " + (i+1), root, mat);
                dials[i].localPosition = Pos(i)+new Vector3(-.642f,.471f,.643f);
            }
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
        public void Preview(Canals pose, int cell, int sign)
        {
            if (pose == null || pose.Chart != board.Chart || pose.Level != board.Level)
                throw new System.ArgumentException("A forecast must stay on the same island.");
            board = pose;
            Turn(cell, sign);
        }

        public void Turn(int cell, int sign)
        {
            target[cell] += 90f * sign;
            int other = board.Partner(cell);
            if (other >= 0) target[other] += 90f * sign;
            for (int d = 0; d < 4; d++)
            {
                int driven = board.Follower(cell, d);
                if (driven >= 0) target[driven] -= 90f * sign;
            }
            Refresh(still);
        }
        public Vector2 SignalPosition(int cell)
        {
            // The gear bearings stay on the north-west corner as the tray turns.
            var point = camera.WorldToScreenPoint(Pos(cell) + new Vector3(-.642f, board.Gardens ? .643f : .522f, .643f));
            return new Vector2(point.x, Screen.height - point.y);
        }
        public Vector2 FocusPosition(int cell)
        {
            var point=camera.WorldToScreenPoint(Pos(cell)+new Vector3(.595f,.684f,.631f));
            return new Vector2(point.x,Screen.height-point.y);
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
            // Fit the projected corners, not a hard-coded board width. The
            // control area can change for a handheld display, replay or win.
            float extentY = (overhead ? 1f : 1.056f) * radius + .336f;
            float extentX = (overhead ? 1.041f : 1.304f) * radius + .223f;
            float free = Mathf.Max(.416f, 1 - (header + footer) / Mathf.Max(1,Screen.height));
            float half = Mathf.Max(extentY/free, extentX/camera.aspect);
            camera.orthographicSize = half;
            float slack = .5f * Screen.height * (1 - extentY / half);
            float lift = Mathf.Max(0, footer - slack) - Mathf.Max(0, header - slack);
            camera.transform.position = Vector3.up * .37f - camera.transform.forward * 34
                - camera.transform.up * (lift * 2 * half / Mathf.Max(1,Screen.height));
            if (still) time = 0;
            if (board.Keepers)
                for (int k = 0; k < pennants.Length; k++)
                    pennants[k].localRotation = Quaternion.Euler(0, -25 + Mathf.Sin(time*4f+k*.82f)*9f, 0);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (angle[i] == target[i]) continue;
                angle[i] = still ? target[i] : Mathf.MoveTowards(angle[i], target[i], 490f * Time.deltaTime);
                tiles[i].localRotation = Quaternion.Euler(0, angle[i], 0);
                if (dials[i]) dials[i].localRotation = tiles[i].localRotation;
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
            if (board.Gardens)
            {
                for (int d = 0; d < contacts.Length; d++)
                {
                    int driven = board.Follower(marked,d);
                    contacts[d].gameObject.SetActive(driven >= 0 && !board.Solved);
                    if (driven >= 0) contacts[d].localPosition = Pos(driven)+Vector3.up*.082f;
                }
                float want = board.Wet[tiles.Length-1] ? 1 : 0;
                growth = still ? want : Mathf.MoveTowards(growth,want,Time.deltaTime*2.7f);
                bud.gameObject.SetActive(growth < .42f);
                lily.gameObject.SetActive(growth > .38f);
                lily.localScale = new Vector3(growth,1,growth);
                lily.localRotation = Quaternion.Euler(0,-38*(1-growth),0);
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
            root.gameObject.SetActive(false);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true)) if (filter && filter.sharedMesh) Object.Destroy(filter.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
