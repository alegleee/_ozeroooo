using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Камни (дают алмазы) и находки (кости, сундуки) зарыты в земле. Положение то же, что в браузерной версии.
    public class Gems : MonoBehaviour
    {
        public static Gems I;
        public static bool AnyStone, AnyFind;
        public TerrainWorld world;
        public Transform player;

        class G { public GameObject o; public float x, z, y, val; public char n; public bool got, cash; }
        readonly List<G> gs = new List<G>();
        long sd = 12345;
        Shader lit, unlit;
        Mesh octa, cylM, cubeM, sphM;

        static string Name(char n)
        {
            switch (n)
            {
                case 'e': return "изумруд";
                case 'r': return "рубин";
                case 'd': return "алмаз";
                case 'b': return "кость динозавра";
                default: return "старинный сундук";
            }
        }

        float Sr() { sd = sd * 16807L % 2147483647L; return sd / 2147483647f; }
        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        static Mesh Octa()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 X = new Vector3(sx, 0, 0), Y = new Vector3(0, sy, 0), Z = new Vector3(0, 0, sz);
                        int b = v.Count;
                        v.Add(X);
                        if (sx * sy * sz > 0) { v.Add(Y); v.Add(Z); } else { v.Add(Z); v.Add(Y); }
                        t.Add(b); t.Add(b + 1); t.Add(b + 2);
                    }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        Material Unlit(int hex) { var m = new Material(unlit); m.SetColor("_BaseColor", Hex(hex)); return m; }
        Material Lit(int hex) { var m = new Material(lit); m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Smoothness", .1f); return m; }

        GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 lp, Vector3 ls, Vector3 euler)
        {
            var g = new GameObject("part");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localEulerAngles = euler; g.transform.localScale = ls;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public void Init(TerrainWorld w)
        {
            I = this; world = w;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            octa = Octa(); cylM = Prim(PrimitiveType.Cylinder); cubeM = Prim(PrimitiveType.Cube); sphM = Prim(PrimitiveType.Sphere);

            for (int i = 0; i < 17; i++) Spawn('e', 0x1fbf6a, 5f, .45f, .62f, false);
            for (int i = 0; i < 12; i++) Spawn('r', 0xe0245e, 8f, .58f, .75f, false);
            for (int i = 0; i < 10; i++) Spawn('d', 0xaef0ff, 15f, .76f, .92f, false);
            for (int i = 0; i < 9; i++) Spawn('b', 0xeae0c8, 500f, .25f, .85f, true);
            for (int i = 0; i < 7; i++) Spawn('c', 0x7a4a24, 1200f, .4f, .9f, true);
        }

        void Spawn(char n, int col, float val, float f0, float f1, bool cash)
        {
            float a = Sr() * 6.283f, r = 3f + Sr() * (CR - 8f);
            float x = CX + r * Mathf.Cos(a), z = CZ + r * Mathf.Sin(a);
            int k = Mathf.RoundToInt(x + OF) * V + Mathf.RoundToInt(z + OF);
            float y = -world.tg[k] * (f0 + Sr() * (f1 - f0));

            var o = new GameObject("Find_" + n);
            o.transform.SetParent(transform, false);
            if (n == 'e') Part(o.transform, octa, Unlit(col), Vector3.zero, new Vector3(.4f, .6f, .4f), Vector3.zero);
            else if (n == 'd') Part(o.transform, octa, Unlit(col), Vector3.zero, new Vector3(.45f, .45f, .45f), Vector3.zero);
            else if (n == 'r') Part(o.transform, sphM, Unlit(col), Vector3.zero, new Vector3(.8f, .8f, .8f), Vector3.zero);
            else if (n == 'b')
            {
                var bone = Lit(col);
                Part(o.transform, cylM, bone, Vector3.zero, new Vector3(.18f, .4f, .18f), new Vector3(0, 0, 90));
                foreach (float sx in new float[] { -.4f, .4f })
                    foreach (float sz in new float[] { -.07f, .07f })
                        Part(o.transform, sphM, bone, new Vector3(sx, 0, sz), new Vector3(.26f, .26f, .26f), Vector3.zero);
            }
            else
            {
                Part(o.transform, cubeM, Lit(0x7a4a24), Vector3.zero, new Vector3(.7f, .4f, .45f), Vector3.zero);
                Part(o.transform, cylM, Lit(0x8a5a34), new Vector3(0, .2f, 0), new Vector3(.44f, .35f, .44f), new Vector3(0, 0, 90));
                Part(o.transform, cubeM, Unlit(0xffd24a), new Vector3(0, .12f, .24f), new Vector3(.1f, .14f, .05f), Vector3.zero);
            }
            o.SetActive(false);
            gs.Add(new G { o = o, x = -x, z = z, y = y, val = val, n = n, cash = cash });   // X зеркалим, как весь мир
        }

        void Update()
        {
            if (player == null || St.shop || St.sleep > 0f || St.ph == "fish" || St.ph == "cut") return;
            float dt = Time.deltaTime, t = Time.time;
            for (int i = 0; i < gs.Count; i++)
            {
                var g = gs[i];
                if (g.got) continue;
                float gh = world.HAt(g.x, g.z);
                if (!g.o.activeSelf)
                {
                    if (gh <= g.y + .25f) g.o.SetActive(true); else continue;
                }
                g.o.transform.position = new Vector3(g.x, gh + .45f + Mathf.Sin(t * 3f + g.x) * .08f, g.z);
                g.o.transform.Rotate(0f, dt * 92f, 0f, Space.World);
                float dx = player.position.x - g.x, dz = player.position.z - g.z;
                if (dx * dx + dz * dz < 5.76f) Collect(g);
            }
        }

        void Collect(G g)
        {
            g.got = true; g.o.SetActive(false);
            Sfx.Play(g.cash ? "sell" : "gem");
            if (g.cash)
            {
                float m = g.val * (1f + .1f * St.lk);
                St.money += m; AnyFind = true;
                St.Say("Найдено: " + Name(g.n) + "! +" + Fm(m), 3f);
                Quests.Add("find", 1);
            }
            else
            {
                St.gm += (int)g.val; AnyStone = true;
                St.Say("Найдено: " + Name(g.n) + "! +" + (int)g.val + " алмаз.", 3f);
                Quests.Add("gem", 1);
            }
            SaveSys.Save();
        }

        // ближайший ещё не показанный камень или находка (для нюха собаки)
        public bool NearestHidden(Vector3 from, out Vector3 pos)
        {
            pos = Vector3.zero; float bd = 1e9f; bool found = false;
            foreach (var g in gs)
            {
                if (g.got || g.o.activeSelf) continue;
                float dx = from.x - g.x, dz = from.z - g.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < bd) { bd = d; pos = new Vector3(g.x, g.y, g.z); found = true; }
            }
            return found;
        }

        public void HideAll() { foreach (var g in gs) g.o.SetActive(false); }

        public bool[] GotArray()
        {
            var a = new bool[gs.Count];
            for (int i = 0; i < a.Length; i++) a[i] = gs[i].got;
            return a;
        }

        public void SetGot(bool[] a)
        {
            AnyStone = AnyFind = false;
            for (int i = 0; i < gs.Count; i++)
            {
                gs[i].got = a != null && i < a.Length && a[i];
                if (gs[i].got) { gs[i].o.SetActive(false); if (gs[i].cash) AnyFind = true; else AnyStone = true; }
            }
        }

        public void ResetAll() { SetGot(null); foreach (var g in gs) g.o.SetActive(false); }
    }
}
