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
                new Color(.40f, .68f, .26f, 1f),
                new Color(.34f, .58f, .22f, 1f),
                new Color(.46f, .72f, .30f, 1f),
                new Color(.28f, .50f, .20f, 1f),
                new Color(.38f, .64f, .24f, 1f),
            };
            mats = new Material[cols.Length];
            for (int i = 0; i < cols.Length; i++)
            {
                mats[i] = new Material(lit);
                mats[i].SetColor("_BaseColor", cols[i]);
                mats[i].SetFloat("_Smoothness", .02f);
                if (mats[i].HasProperty("_Cull")) mats[i].SetFloat("_Cull", 0f);
            }

            bladeMesh = BuildBladeMesh();

            const int COUNT = 4500;
            blades = new Blade[COUNT];
            var rnd = new System.Random(42);
            int placed = 0;
            int attempts = 0;
            while (placed < COUNT && attempts < COUNT * 12)
            {
                attempts++;
                float x, z;
                float roll = (float)rnd.NextDouble();
                if (roll < .50f)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float rad = CR + 0.6f + (float)rnd.NextDouble() * 28f;
                    x = CX + Mathf.Cos(ang) * rad;
                    z = CZ + Mathf.Sin(ang) * rad;
                }
                else if (roll < .80f)
                {
                    x = (float)(rnd.NextDouble() * 40.0 - 20.0);
                    z = (float)(rnd.NextDouble() * 28.0 - 42.0);
                }
                else
                {
                    x = (float)(rnd.NextDouble() * 70.0 - 35.0);
                    z = (float)(rnd.NextDouble() * 70.0 - 25.0);
                }

                float dist = Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ));
                if (dist < CR - 0.4f) continue;
                if (z < -29.5f && z > -43f && Mathf.Abs(x) < 9.5f) continue;

                float h = world != null ? world.HAt(x, z) : 0f;
                if (h < -0.12f) continue;

                float scaleH = 0.22f + (float)rnd.NextDouble() * 0.38f;
                float scaleW = 0.05f + (float)rnd.NextDouble() * 0.07f;
                float yaw = (float)rnd.NextDouble() * 360f;

                var go = new GameObject("g");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, h, z);
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = new Vector3(scaleW, scaleH, scaleW * .5f);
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
            if (placed < blades.Length)
            {
                var nb = new Blade[placed];
                System.Array.Copy(blades, nb, placed);
                blades = nb;
            }
        }

        static Mesh BuildBladeMesh()
        {
            var v = new Vector3[]
            {
                new Vector3(-.5f, 0f, 0f),
                new Vector3(.5f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
            };
            var n = new Vector3[] { Vector3.forward, Vector3.forward, Vector3.forward };
            var t = new int[] { 0, 1, 2, 0, 2, 1 };
            var m = new Mesh { name = "BladeSimple" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public void Trample(Vector3 p)
        {
            if (blades == null) return;
            const float R = 1.6f;
            float r2 = R * R;
            for (int i = 0; i < blades.Length; i++)
            {
                float dx = blades[i].x - p.x, dz = blades[i].z - p.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > r2) continue;
                float w = 1f - Mathf.Sqrt(d2) / R;
                blades[i].flat = Mathf.Min(1f, blades[i].flat + w * 1.35f);
                Apply(i);
            }
        }

        void Apply(int i)
        {
            var b = blades[i];
            if (b.t == null) return;
            float h = Mathf.Lerp(b.h0, b.h0 * 0.05f, b.flat);
            float lean = b.flat * 78f;
            b.t.localScale = new Vector3(b.w0 * (1f + b.flat * .5f), h, b.w0 * .5f);
            b.t.localRotation = Quaternion.Euler(lean, b.yaw, lean * .25f);
            if (world != null)
                b.t.position = new Vector3(b.x, world.HAt(b.x, b.z), b.z);
        }

        void LateUpdate()
        {
            if (blades == null || Time.unscaledTime < nextRecover) return;
            nextRecover = Time.unscaledTime + 0.07f;
            float dt = 0.07f;
            for (int i = 0; i < blades.Length; i++)
            {
                if (blades[i].flat <= 0.001f) continue;
                blades[i].flat = Mathf.Max(0f, blades[i].flat - dt * 0.12f);
                Apply(i);
            }
        }
    }
}
