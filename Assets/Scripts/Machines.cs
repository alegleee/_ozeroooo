using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Автоматические экскаваторы: копают сами в свой бункер, пока идёт фаза копания
    public class Machines : MonoBehaviour
    {
        public static Machines I;
        public TerrainWorld world;

        class Ex
        {
            public GameObject g, pf;
            public Transform boom, stick;
            public Material body;
            public Transform model;
            public int modelIndex = -1;
            public float tx, tz, t, ani;
            public bool has, ini;
        }

        readonly Ex[] ex = new Ex[2];
        static readonly string[] MODEL_NAMES = { "machine_0", "machine_1", "machine_2", "machine_3", "machine_4", "machine_5", "machine_6", "machine_7" };
        float autoT;
        Shader lit;
        Mesh cube, sph;
        static readonly int[] ECOL = { 0xf2b705, 0xf28a05, 0xe85d04, 0x2a9d8f, 0x4a7fd6, 0x8a5cd6, 0xd6457a, 0xe8e8e8 };

        // экскаваторы твёрдые, как в браузерной версии
        public static bool Blocks(float x, float z)
        {
            if (I == null) return false;
            for (int i = 0; i < 2; i++)
            {
                var e = I.ex[i];
                if (e == null || !e.g.activeSelf) continue;
                Vector3 p = e.g.transform.position;
                float r = 2.3f * e.g.transform.localScale.x, dx = x - p.x, dz = z - p.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        Material Mat(int hex)
        {
            var m = new Material(lit);
            m.SetColor("_BaseColor", Hex(hex));
            m.SetFloat("_Smoothness", .1f);
            return m;
        }

        GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 lp, Vector3 ls)
        {
            var g = new GameObject("part");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localScale = ls;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public void Init(TerrainWorld w)
        {
            I = this; world = w;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            cube = Prim(PrimitiveType.Cube); sph = Prim(PrimitiveType.Sphere);
            ex[0] = Make(); ex[1] = Make();
        }

        Ex Make()
        {
            var e = new Ex();
            e.g = new GameObject("Excavator");
            e.g.transform.SetParent(transform, false);
            var t = e.g.transform;
            var dark = Mat(0x333333);
            Part(t, cube, dark, new Vector3(-.9f, .25f, 0f), new Vector3(.7f, .5f, 2.8f));
            Part(t, cube, dark, new Vector3(.9f, .25f, 0f), new Vector3(.7f, .5f, 2.8f));
            e.body = Mat(0xf2b705);
            Part(t, cube, e.body, new Vector3(0f, .9f, -.1f), new Vector3(2.2f, .8f, 2.4f));
            Part(t, cube, e.body, new Vector3(.5f, 1.6f, -.4f), new Vector3(1f, .9f, 1.1f));
            Part(t, cube, Mat(0xbfe3f7), new Vector3(.5f, 1.65f, .16f), new Vector3(.8f, .6f, .05f));
            var bp = new GameObject("boom").transform;
            bp.SetParent(t, false); bp.localPosition = new Vector3(0f, 1.4f, .8f);
            Part(bp, cube, e.body, new Vector3(0f, 0f, 1.2f), new Vector3(.35f, .35f, 2.4f));
            var sp = new GameObject("stick").transform;
            sp.SetParent(bp, false); sp.localPosition = new Vector3(0f, 0f, 2.4f);
            Part(sp, cube, e.body, new Vector3(0f, 0f, .9f), new Vector3(.3f, .3f, 1.8f));
            Part(sp, cube, Mat(0x555555), new Vector3(0f, -.2f, 1.9f), new Vector3(.9f, .5f, .5f));
            e.boom = bp; e.stick = sp;
            e.pf = new GameObject("DigMark");
            e.pf.transform.SetParent(transform, false);
            e.pf.AddComponent<MeshFilter>().sharedMesh = sph;
            e.pf.AddComponent<MeshRenderer>().sharedMaterial = Mat(0x8a6a4a);
            e.model = null;
            e.g.SetActive(false); e.pf.SetActive(false);
            return e;
        }

        void PickT(Ex e, int i)
        {
            bool found = false; float bs = -1e9f, bx = 0f, bz = 0f;
            for (int q = 0; q < 40; q++)
            {
                float a = Random.value * 6.283f, rr = CR * Mathf.Sqrt(Random.value);
                float x = CX + rr * Mathf.Cos(a), z = CZ + rr * Mathf.Sin(a);
                float S = world.S5(x, z);
                if (S < .2f) continue;
                float sc = z + (i != 0 ? -1f : 1f) * x * .4f + S * .05f;     // дальняя от дома сторона
                if (sc > bs) { bs = sc; bx = x; bz = z; found = true; }
            }
            if (!found) found = world.MaxRem(out bx, out bz);
            if (found) { e.tx = bx; e.tz = bz; e.has = true; e.t = 0f; }
        }

        void Update()
        {
            int n = St.mc < 0 ? 0 : (St.mc >= 4 ? 2 : 1);
            int mc = Mathf.Clamp(St.mc, 0, MC.Length - 1);
            bool dig = St.ph == "dig";
            bool on = n > 0 && dig && !St.shop && St.sleep <= 0f && !St.con;
            float dt = Time.deltaTime;

            for (int i = 0; i < 2; i++)
            {
                var e = ex[i];
                bool vis = n > 0 && dig && i < n;
                if (e.modelIndex != mc)
                {
                    if (e.model != null) Destroy(e.model.gameObject);
                    e.model = Models.TryFit(MODEL_NAMES[mc], e.g.transform, 2.4f, false, false);
                    e.modelIndex = mc;
                    bool hasModel = e.model != null;
                    foreach (var r in e.g.GetComponentsInChildren<MeshRenderer>(true))
                        if (e.model == null || !r.transform.IsChildOf(e.model)) r.enabled = !hasModel;
                }
                if (e.g.activeSelf != vis) { e.g.SetActive(vis); e.pf.SetActive(vis); }
                if (e.model != null) e.model.gameObject.SetActive(vis);
                if (!vis || !on) continue;

                e.t += dt; e.ani += dt;
                if (!e.has || e.t > 9f || (e.t > 1.2f && world.S5(e.tx, e.tz) < .15f)) PickT(e, i);
                if (!e.has) continue;

                float ux = e.tx - CX, uz = e.tz - CZ, ul = Mathf.Sqrt(ux * ux + uz * uz);
                if (ul < .001f) ul = 1f;
                ux /= ul; uz /= ul;
                float mx = e.tx + ux * 5.5f, mz = e.tz + uz * 5.5f;
                Vector3 p = e.g.transform.position;
                if (!e.ini) { p = new Vector3(mx, 0f, mz); e.ini = true; }
                float ddx = mx - p.x, ddz = mz - p.z, dd = Mathf.Sqrt(ddx * ddx + ddz * ddz), st = Mathf.Min(dd, 4f * dt);
                if (dd > .01f) { p.x += ddx / dd * st; p.z += ddz / dd * st; }
                p.y = world.HAt(p.x, p.z);
                e.g.transform.position = p;
                float tyaw = Mathf.Atan2(e.tx - p.x, e.tz - p.z) * Mathf.Rad2Deg;
                float cyaw = Mathf.LerpAngle(e.g.transform.eulerAngles.y, tyaw, Mathf.Min(1f, dt * 3f));
                e.g.transform.rotation = Quaternion.Euler(0f, cyaw, 0f);

                bool full = St.mb >= St.McCap - .02f;
                if (e.model == null)
                {
                    e.g.transform.localScale = Vector3.one * (.8f + .1f * mc);
                    e.body.SetColor("_BaseColor", Hex(ECOL[mc]));
                }
                else
                {
                    e.g.transform.localScale = Vector3.one;
                }
                e.boom.localRotation = Quaternion.Euler((.25f + (full ? 0f : .2f * Mathf.Sin(e.ani * 3f))) * Mathf.Rad2Deg, 0f, 0f);
                e.stick.localRotation = Quaternion.Euler((.5f + (full ? 0f : .45f * Mathf.Sin(e.ani * 3f + 1.2f))) * Mathf.Rad2Deg, 0f, 0f);
                e.pf.transform.position = new Vector3(e.tx, world.HAt(e.tx, e.tz) + .5f, e.tz);
                float ps = full ? .01f : .5f + .4f * Mathf.Abs(Mathf.Sin(e.ani * 3f));
                e.pf.transform.localScale = new Vector3(ps, ps, ps);
            }

            if (!on) return;
            autoT += dt;
            if (autoT > .25f)
            {
                autoT = 0f;
                if (St.mb >= St.McCap - .02f) return;           // бункер полон: ждём, пока сдадут землю
                for (int i = 0; i < n; i++)
                {
                    if (!ex[i].has) continue;
                    float got = world.DigMachine(ex[i].tx, ex[i].tz, MC[mc].a * .25f / n);
                    if (got < .01f) ex[i].t = 99f;
                }
            }
        }
    }
}
