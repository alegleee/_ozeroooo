using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    public class GrassField : MonoBehaviour
    {
        public static GrassField I;

        struct Blade
        {
            public Transform t;
            public float h0, w0;
            public float flat;
            public float x, z;
            public float yaw;
        }

        Blade[] blades;
        TerrainWorld world;
        Mesh bladeMesh;
        Material[] mats;
        float nextRecover;

        public void Init(TerrainWorld w)
        {
            I = this;
            world = w;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Color[] cols = {
                new Color(.42f, .72f, .28f, 1f),
                new Color(.36f, .62f, .24f, 1f),
                new Color(.48f, .78f, .32f, 1f),
                new Color(.30f, .55f, .22f, 1f),
            };
            mats = new Material[cols.Length];
            for (int i = 0; i < cols.Length; i++)
            {
                mats[i] = new Material(lit);
                mats[i].SetColor("_BaseColor", cols[i]);
                mats[i].SetFloat("_Smoothness", .04f);
                if (mats[i].HasProperty("_Cull")) mats[i].SetFloat("_Cull", 0f);
            }

            bladeMesh = BuildBladeMesh();

            const int CLUMPS = 420;
            const int PER = 4;
            blades = new Blade[CLUMPS * PER];
            var rnd = new System.Random(42);
            int placed = 0;
            int attempts = 0;
            while (placed < blades.Length && attempts < blades.Length * 10)
            {
                attempts++;
                float cx, cz;
                float roll = (float)rnd.NextDouble();
                if (roll < .55f)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float rad = CR + 0.9f + (float)rnd.NextDouble() * 22f;
                    cx = CX + Mathf.Cos(ang) * rad;
                    cz = CZ + Mathf.Sin(ang) * rad;
                }
                else if (roll < .85f)
                {
                    cx = (float)(rnd.NextDouble() * 28.0 - 14.0);
                    cz = (float)(rnd.NextDouble() * 22.0 - 38.0);
                }
                else
                {
                    cx = (float)(rnd.NextDouble() * 50.0 - 25.0);
                    cz = (float)(rnd.NextDouble() * 50.0 - 20.0);
                }

                float dist = Mathf.Sqrt((cx - CX) * (cx - CX) + (cz - CZ) * (cz - CZ));
                if (dist < CR - 0.5f) continue;
                if (cz < -29.5f && cz > -43f && Mathf.Abs(cx) < 9.5f) continue;

                float h = world != null ? world.HAt(cx, cz) : 0f;
                if (h < -0.12f) continue;

                int per = Mathf.Min(PER, blades.Length - placed);
                for (int k = 0; k < per; k++)
                {
                    float ox = ((float)rnd.NextDouble() - .5f) * .35f;
                    float oz = ((float)rnd.NextDouble() - .5f) * .35f;
                    float x = cx + ox, z = cz + oz;
                    float scaleH = 0.28f + (float)rnd.NextDouble() * 0.42f;
                    float scaleW = 0.04f + (float)rnd.NextDouble() * 0.05f;
                    float yaw = (float)rnd.NextDouble() * 360f;

                    var go = new GameObject("g");
                    go.transform.SetParent(transform, false);
                    float yh = world != null ? world.HAt(x, z) : h;
                    go.transform.position = new Vector3(x, yh, z);
                    go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    go.transform.localScale = new Vector3(scaleW, scaleH, scaleW * .6f);
                    go.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = mats[rnd.Next(mats.Length)];

                    blades[placed++] = new Blade
                    {
                        t = go.transform,
                        h0 = scaleH,
                        w0 = scaleW,
                        flat = 0f,
                        x = x,
                        z = z,
                        yaw = yaw
                    };
                }
            }
            if (placed < blades.Length)
            {
                var nb = new Blade[placed];
                System.Array.Copy(blades, nb, placed);
                blades = nb;
            }
        }

        static Mesh BuildBladeMesh()
        {
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            void Leaf(float yawDeg)
            {
                float a = yawDeg * Mathf.Deg2Rad;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                int b = v.Count;
                v.Add(new Vector3(-.45f * c, 0f, -.45f * s));
                v.Add(new Vector3(.45f * c, 0f, .45f * s));
                v.Add(new Vector3(-.05f * s, 1f, .05f * c));
                n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 1);
            }
            Leaf(0f); Leaf(55f); Leaf(-55f);
            var m = new Mesh { name = "Blade" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public void Trample(Vector3 p)
        {
            if (blades == null) return;
            const float R = 1.15f;
            float r2 = R * R;
            for (int i = 0; i < blades.Length; i++)
            {
                float dx = blades[i].x - p.x, dz = blades[i].z - p.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > r2) continue;
                float w = 1f - Mathf.Sqrt(d2) / R;
                blades[i].flat = Mathf.Min(1f, blades[i].flat + w * 0.95f);
                Apply(i);
            }
        }

        void Apply(int i)
        {
            var b = blades[i];
            if (b.t == null) return;
            float h = Mathf.Lerp(b.h0, b.h0 * 0.08f, b.flat);
            float lean = b.flat * 70f;
            b.t.localScale = new Vector3(b.w0 * (1f + b.flat * .4f), h, b.w0 * .6f);
            b.t.localRotation = Quaternion.Euler(lean, b.yaw, lean * .3f);
            if (world != null)
                b.t.position = new Vector3(b.x, world.HAt(b.x, b.z), b.z);
        }

        void LateUpdate()
        {
            if (blades == null || Time.unscaledTime < nextRecover) return;
            nextRecover = Time.unscaledTime + 0.06f;
            float dt = 0.06f;
            for (int i = 0; i < blades.Length; i++)
            {
                if (blades[i].flat <= 0.001f) continue;
                blades[i].flat = Mathf.Max(0f, blades[i].flat - dt * 0.22f);
                Apply(i);
            }
        }
    }
}
