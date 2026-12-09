using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Low-poly травинки по лужайке. При шаге игрока притаптываются и медленно встают.
    public class GrassField : MonoBehaviour
    {
        public static GrassField I;

        struct Blade
        {
            public Transform t;
            public float h0;
            public float flat;
            public float x, z;
        }

        Blade[] blades;
        TerrainWorld world;
        Mesh bladeMesh;
        Material mat;
        float nextRecover;

        public void Init(TerrainWorld w)
        {
            I = this;
            world = w;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(lit);
            mat.SetColor("_BaseColor", new Color(.38f, .52f, .28f, 1f));
            mat.SetFloat("_Smoothness", .05f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);

            bladeMesh = BuildBladeMesh();

            const int COUNT = 900;
            blades = new Blade[COUNT];
            var rnd = new System.Random(42);
            int placed = 0;
            int attempts = 0;
            while (placed < COUNT && attempts < COUNT * 8)
            {
                attempts++;
                float x, z;
                if (rnd.NextDouble() < .65)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float rad = CR + 1.2f + (float)rnd.NextDouble() * 14f;
                    x = CX + Mathf.Cos(ang) * rad;
                    z = CZ + Mathf.Sin(ang) * rad;
                }
                else
                {
                    x = (float)(rnd.NextDouble() * 36.0 - 18.0);
                    z = (float)(rnd.NextDouble() * 18.0 - 42.0);
                }

                float dist = Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ));
                if (dist < CR - 0.8f) continue;
                if (z < -30.5f && z > -42f && Mathf.Abs(x) < 9.2f) continue;

                float h = world != null ? world.HAt(x, z) : 0f;
                if (h < -0.15f) continue;

                float scaleH = 0.18f + (float)rnd.NextDouble() * 0.28f;
                float scaleW = 0.035f + (float)rnd.NextDouble() * 0.03f;
                float yaw = (float)rnd.NextDouble() * 360f;

                var go = new GameObject("g");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, h, z);
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = new Vector3(scaleW, scaleH, scaleW * 0.5f);
                go.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;

                var go2 = new GameObject("g2");
                go2.transform.SetParent(go.transform, false);
                go2.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                go2.transform.localPosition = Vector3.zero;
                go2.transform.localScale = Vector3.one;
                go2.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
                go2.AddComponent<MeshRenderer>().sharedMaterial = mat;

                blades[placed] = new Blade
                {
                    t = go.transform,
                    h0 = scaleH,
                    flat = 0f,
                    x = x,
                    z = z
                };
                placed++;
            }
            if (placed < COUNT)
                System.Array.Resize(ref blades, placed);
        }

        static Mesh BuildBladeMesh()
        {
            var m = new Mesh { name = "GrassBlade" };
            var v = new Vector3[]
            {
                new Vector3(-0.5f, 0f, 0f),
                new Vector3( 0.5f, 0f, 0f),
                new Vector3( 0.5f, 1f, 0f),
                new Vector3(-0.5f, 1f, 0f),
            };
            var n = new Vector3[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            var uv = new Vector2[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
            };
            var t = new int[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public void Trample(Vector3 p)
        {
            if (blades == null) return;
            const float R = 0.85f;
            float r2 = R * R;
            for (int i = 0; i < blades.Length; i++)
            {
                float dx = blades[i].x - p.x, dz = blades[i].z - p.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > r2) continue;
                float w = 1f - Mathf.Sqrt(d2) / R;
                blades[i].flat = Mathf.Min(1f, blades[i].flat + w * 0.85f);
                Apply(i);
            }
        }

        void Apply(int i)
        {
            var b = blades[i];
            if (b.t == null) return;
            float h = Mathf.Lerp(b.h0, b.h0 * 0.12f, b.flat);
            float lean = b.flat * 55f;
            var ls = b.t.localScale;
            b.t.localScale = new Vector3(ls.x, h, ls.z);
            var e = b.t.localEulerAngles;
            b.t.localRotation = Quaternion.Euler(lean, e.y, 0f);
            if (world != null)
                b.t.position = new Vector3(b.x, world.HAt(b.x, b.z), b.z);
        }

        void LateUpdate()
        {
            if (blades == null || Time.unscaledTime < nextRecover) return;
            nextRecover = Time.unscaledTime + 0.08f;
            float dt = 0.08f;
            for (int i = 0; i < blades.Length; i++)
            {
                if (blades[i].flat <= 0.001f) continue;
                blades[i].flat = Mathf.Max(0f, blades[i].flat - dt * 0.18f);
                Apply(i);
            }
        }
    }
}
