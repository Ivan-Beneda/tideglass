using System.Collections.Generic;
using UnityEngine;

namespace Tideglass
{
    // Geometry is batched per moving part. Colours are linear and alpha tags the water.
    public sealed partial class CoastMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector3> normals = new List<Vector3>();
        public static Color Paint(int hex, float effect = 1f)
        {
            var c = new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f).linear;
            c.a = effect;
            return c;
        }
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            int k = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            for (int i = 0; i < 3; i++) { colors.Add(tint); normals.Add(n); }
        }
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            Triangle(a, b, c, tint);
            Triangle(a, c, d, tint);
        }
        // Clockwise in plan view. A separate cap gives hard edges without texture seams.
        private void Extrude(Vector3[] bottom, Vector3[] top, Color tint)
        {
            for (int i = 0; i < bottom.Length; i++)
            {
                int j = (i + 1) % bottom.Length;
                Quad(bottom[i], bottom[j], top[j], top[i], tint);
                if (i > 0 && i < bottom.Length - 1)
                {
                    Triangle(top[0], top[i], top[i + 1], tint);
                    Triangle(bottom[0], bottom[i + 1], bottom[i], tint);
                }
            }
        }
        public void Box(float x, float y, float z, float w, float h, float depth, int col,
            float bevel = 0, float yaw = 0, float effect = 1f)
        {
            float a = w / 2f, b = depth / 2f, r = Mathf.Min(Mathf.Min(a, b) * .94f, bevel);
            Vector3[] pts = r > 0
                ? new[]{ new Vector3(-a+r,0,-b),new Vector3(-a,0,-b+r),new Vector3(-a,0,b-r),new Vector3(-a+r,0,b),
                    new Vector3(a-r,0,b),new Vector3(a,0,b-r),new Vector3(a,0,-b+r),new Vector3(a-r,0,-b)}
                : new[] { new Vector3(-a, 0, -b), new Vector3(-a, 0, b), new Vector3(a, 0, b), new Vector3(a, 0, -b) };
            Vector3[] top = new Vector3[pts.Length];
            Quaternion rot = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < pts.Length; i++)
            {
                pts[i] = rot * pts[i] + new Vector3(x, y - h * .5f, z);
                top[i] = pts[i] + Vector3.up * h;
            }
            Extrude(pts, top, Paint(col, effect));
        }
        public void Cone(float x, float y, float z, float baseRadius, float topRadius, float height, int col, int n = 9)
        {
            var low = new Vector3[n]; var high = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                Vector3 v = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                low[i] = new Vector3(x, y, z) + v * baseRadius;
                high[i] = new Vector3(x, y + height, z) + v * topRadius;
            }
            Extrude(low, high, Paint(col));
        }
        public void Palm(float x, float y, float z, float s)
        {
            for (int i = 0; i < 5; i++) Cone(x + i * .016f * s, y + i * .12f * s, z, .076f * s, .052f * s, .14f * s, i % 2 == 0 ? 0xad692b : 0xc28440, 6);
            Vector3 basePoint = new Vector3(x + .08f * s, y + .65f * s, z);
            for (int i = 0; i < 8; i++)
            {
                Vector3 f = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * s;
                Vector3 q = Vector3.Cross(f, Vector3.up) * .115f;
                Vector3 mid = basePoint + f * .23f + Vector3.up * (i % 2 == 0 ? .14f : .08f) * s;
                Vector3 tip = basePoint + f * (.47f + (i % 3) * .035f) - Vector3.up * .09f * s;
                var c = Paint(i % 2 == 0 ? 0x71ba38 : 0x249553);
                Triangle(basePoint, mid - q, mid, c); Triangle(mid - q, tip, mid, c);
                Triangle(basePoint, mid, mid + q, c); Triangle(mid, tip, mid + q, c);
            }
        }
        public void Lighthouse(float x, float y, float z, float size, int stripe = 0xe5472f)
        {
            Cone(x, y, z, .39f * size, .35f * size, .13f * size, 0x263e52);
            for (int i = 0; i < 4; i++) Cone(x, y + (.13f + .23f * i) * size, z, (.32f - i * .03f) * size, (.29f - i * .03f) * size, .23f * size, i % 2 == 1 ? 0xfef1ce : stripe);
            Cone(x, y + 1.05f * size, z, .3f * size, .3f * size, .07f * size, 0x193955);
            Cone(x, y + 1.12f * size, z, .18f * size, .18f * size, .23f * size, 0xffd350);
            Cone(x, y + 1.35f * size, z, .28f * size, .02f * size, .22f * size, stripe);
            Box(x, y + .31f * size, z - .29f * size, .15f * size, .31f * size, .05f * size, 0x214052);
        }
        // One small ray in the plane of the lagoon. The leading edge flexes
        // ahead of the tips, and nested triangles define the dorsal markings.
        public void Ray()
        {
            Vector3 V(float x, float z, float layer = 0) => new Vector3(x, layer * .006f, z);
            var body = Paint(0x086d7f, .05f);
            var stripe = Paint(0x138195, .05f);
            for (int d = -1; d <= 1; d += 2)
            {
                var brow = V(d * .14f, .38f);
                var cheek = V(d * .26f, .28f);
                var wing = V(d * .71f, .14f);
                var tip = V(d * .99f, -.08f);
                var heel = V(d * .32f, -.16f);
                var basePoint = V(d * .11f, -.35f);
                Quad(V(0, .35f), brow, cheek, V(0, 0), body);
                Quad(V(0, 0), cheek, heel, basePoint, body);
                Quad(cheek, wing, tip, heel, body);
                Triangle(V(0, -.42f), V(0, 0), basePoint, body);
                Triangle(brow, V(d * .12f, .48f), V(d * .22f, .29f), body);
                Triangle(V(d * .13f, .22f, 1), V(d * .76f, .08f, 1), V(d * .23f, .04f, 1), stripe);
            }
            Triangle(V(-.06f, -.26f), V(.06f, -.26f), V(0, -1.02f), body);
        }
        public Transform Make(string name, Transform parent, Material material, bool cast = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65500) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); mesh.SetColors(colors); mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            // The simulation reads the canal graph. The vertex buffers
            // themselves stay on the GPU until the bay is replaced.
            mesh.UploadMeshData(true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!cast) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
