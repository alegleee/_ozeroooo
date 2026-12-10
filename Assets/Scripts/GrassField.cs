using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // 2D low-poly grass: cross-quads, shared Ozero/Grass shader (wind + trample).
    public class GrassField : MonoBehaviour
    {
        public static GrassField I;

        struct Blade
        {
            public Transform t;
            public float h0, w0;
            public float x, z, yaw;
        }

        Blade[] blades;
        TerrainWorld world;
        Mesh bladeMesh;
        Material mat;
        float nextBillboard;

        public void Init(TerrainWorld w)
        {
            I = this;
            world = w;

            var sh = Shader.Find("Ozero/Grass");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(sh);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(.34f, .58f, .22f, 1f));
            if (mat.HasProperty("_TipColor"))
                mat.SetColor("_TipColor", new Color(.52f, .76f, .30f, 1f));
            if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", .14f);
            if (mat.HasProperty("_WindSpeed")) mat.SetFloat("_WindSpeed", 1.5f);
            if (mat.HasProperty("_TrampleRadius")) mat.SetFloat("_TrampleRadius", 1.7f);
            if (mat.HasProperty("_TrampleStrength")) mat.SetFloat("_TrampleStrength", .9f);

            bladeMesh = BuildCrossMesh();

            const int COUNT = 6000;
            blades = new Blade[COUNT];
            var rnd = new System.Random(42);
            int placed = 0, attempts = 0;
            while (placed < COUNT && attempts < COUNT * 14)
            {
                attempts++;
                float x, z;
                float roll = (float)rnd.NextDouble();
                if (roll < .55f)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float rad = CR + 0.5f + (float)rnd.NextDouble() * 32f;
                    x = CX + Mathf.Cos(ang) * rad;
                    z = CZ + Mathf.Sin(ang) * rad;
                }
                else if (roll < .82f)
                {
                    x = (float)(rnd.NextDouble() * 44.0 - 22.0);
                    z = (float)(rnd.NextDouble() * 30.0 - 44.0);
                }
                else
                {
                    x = (float)(rnd.NextDouble() * 80.0 - 40.0);
                    z = (float)(rnd.NextDouble() * 80.0 - 30.0);
                }

                float dist = Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ));
                if (dist < CR - 0.3f) continue;
                if (z < -29.5f && z > -44f && Mathf.Abs(x) < 11f) continue;

                float h = world != null ? world.HAt(x, z) : 0f;
                if (h < -0.12f) continue;

                float scaleH = 0.28f + (float)rnd.NextDouble() * 0.42f;
                float scaleW = 0.18f + (float)rnd.NextDouble() * 0.16f;
                float yaw = (float)rnd.NextDouble() * 360f;

                var go = new GameObject("g");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, h, z);
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = new Vector3(scaleW, scaleH, scaleW);
                go.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var block = new MaterialPropertyBlock();
                float tint = 0.85f + (float)rnd.NextDouble() * 0.3f;
                block.SetColor("_BaseColor", new Color(.30f * tint, .55f * tint, .20f * tint, 1f));
                block.SetColor("_TipColor", new Color(.48f * tint, .74f * tint, .28f * tint, 1f));
                mr.SetPropertyBlock(block);

                blades[placed++] = new Blade
                {
                    t = go.transform,
                    h0 = scaleH,
                    w0 = scaleW,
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

        static Mesh BuildCrossMesh()
        {
            var v = new Vector3[]
            {
                new Vector3(-.5f, 0f, 0f), new Vector3(.5f, 0f, 0f),
                new Vector3(.5f, 1f, 0f),  new Vector3(-.5f, 1f, 0f),
                new Vector3(0f, 0f, -.5f), new Vector3(0f, 0f, .5f),
                new Vector3(0f, 1f, .5f),  new Vector3(0f, 1f, -.5f),
            };
            var uv = new Vector2[]
            {
                new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1),
                new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1),
            };
            var col = new Color[]
            {
                Color.white, Color.white, Color.white, Color.white,
                Color.white, Color.white, Color.white, Color.white,
            };
            var t = new int[]
            {
                0,1,2, 0,2,3, 0,2,1, 0,3,2,
                4,5,6, 4,6,7, 4,6,5, 4,7,6,
            };
            var m = new Mesh { name = "GrassCross2D" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(col);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            m.RecalculateNormals();
            return m;
        }

        public void Trample(Vector3 p)
        {
            Shader.SetGlobalVector("_PlayerPosition", p);
        }

        void LateUpdate() { }
    }
}
