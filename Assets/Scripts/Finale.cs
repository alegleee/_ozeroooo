using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Ozero.Cfg;

namespace Ozero
{
    // Насос, наполнение озера, финал с лодкой и переход к рыбалке
    public class Finale : MonoBehaviour
    {
        public static Finale I;
        public TerrainWorld world;
        public Camera cam;
        public PlayerController pc;
        public Transform player;

        GameObject water, boat;
        class Duck { public GameObject g; public float a0, r, ph, sp; }
        readonly List<Duck> ducks = new List<Duck>();
        float cutT;
        Shader lit, unlit;
        Mesh cube, cylM, sphM;
        readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        GUIStyle sBig, sSmall, sBtn;

        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType p)
        {
            var g = GameObject.CreatePrimitive(p);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        Material Mat(int hex)
        {
            Material m;
            if (!mats.TryGetValue(hex, out m))
            {
                m = new Material(lit);
                m.SetColor("_BaseColor", Hex(hex));
                m.SetFloat("_Smoothness", .1f);
                mats[hex] = m;
            }
            return m;
        }

        Mesh ConeMesh(int n)
        {
            Mesh m;
            if (cones.TryGetValue(n, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 A = new Vector3(0, .5f, 0), C = new Vector3(0, -.5f, 0);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 2f * Mathf.PI / n, a1 = (i + 1) * 2f * Mathf.PI / n;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), -.5f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), -.5f, Mathf.Sin(a1));
                int b = v.Count; v.Add(A); v.Add(p1); v.Add(p0); t.Add(b); t.Add(b + 1); t.Add(b + 2);
                b = v.Count; v.Add(C); v.Add(p0); v.Add(p1); t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            cones[n] = m;
            return m;
        }

        static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 lp, Vector3 ls, Vector3 euler)
        {
            var g = new GameObject("part");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localEulerAngles = euler; g.transform.localScale = ls;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // круглая вода: кольца и сектора, чтобы можно было добавить волны
        static Mesh DiscMesh(float R, int rings, int segs)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            v.Add(Vector3.zero);
            for (int r = 1; r <= rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    float a = s / (float)segs * 6.2832f, rr = R * r / rings;
                    v.Add(new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr));
                }
            for (int s = 0; s < segs; s++) { tri.Add(0); tri.Add(1 + (s + 1) % segs); tri.Add(1 + s); }
            for (int r = 1; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a0 = 1 + (r - 1) * segs + s, a1 = 1 + (r - 1) * segs + (s + 1) % segs;
                    int b0 = 1 + r * segs + s, b1 = 1 + r * segs + (s + 1) % segs;
                    tri.Add(a0); tri.Add(a1); tri.Add(b0);
                    tri.Add(a1); tri.Add(b1); tri.Add(b0);
                }
            var m = new Mesh { name = "Water" };
            m.SetVertices(v); m.SetTriangles(tri, 0);
            m.bounds = new Bounds(Vector3.zero, new Vector3(R * 2f, 4f, R * 2f));
            return m;
        }

        public void Init(TerrainWorld w, Camera c)
        {
            I = this; world = w; cam = c;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);

            // вода
            var ws = Resources.Load<Shader>("OzeroWater");
            if (ws == null) ws = Shader.Find("Ozero/Water");
            var wm = new Material(ws);
            water = new GameObject("Water");
            water.transform.SetParent(transform, false);
            water.AddComponent<MeshFilter>().sharedMesh = DiscMesh(CR + 1.5f, 24, 72);
            water.AddComponent<MeshRenderer>().sharedMaterial = wm;
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            water.SetActive(false);

            BuildBoat();
            BuildDucks();
        }

        void BuildBoat()
        {
            boat = new GameObject("Boat");
            boat.transform.SetParent(transform, false);
            Transform t = boat.transform;
            void B(float w, float h, float d, int c, float x, float y, float z, float ry = 0f) { Part(t, cube, Mat(c), new Vector3(x, y, z), new Vector3(w, h, d), new Vector3(0, ry, 0)); }
            B(1.1f, .1f, 2.2f, 0x7a4a24, 0, .12f, 0); B(.1f, .4f, 2.4f, 0x8a5a34, -.6f, .3f, 0); B(.1f, .4f, 2.4f, 0x8a5a34, .6f, .3f, 0);
            B(1.1f, .4f, .1f, 0x8a5a34, 0, .3f, -1.15f); B(.8f, .4f, .1f, 0x8a5a34, 0, .3f, 1.1f); B(1f, .08f, .3f, 0x6a4a2a, 0, .45f, -.1f);
            Part(t, cylM, Mat(0x2b6cb0), new Vector3(0, .8f, -.1f), new Vector3(.46f, .3f, .46f), Vector3.zero);          // человек
            Part(t, sphM, Mat(0xf0c9a0), new Vector3(0, 1.28f, -.1f), new Vector3(.36f, .36f, .36f), Vector3.zero);
            Part(t, cylM, Mat(0xc9a227), new Vector3(0, 1.42f, -.1f), new Vector3(.6f, .02f, .6f), Vector3.zero);
            B(.06f, .06f, 1.6f, 0x5a3a1c, -.8f, .7f, -.1f, -23f); B(.06f, .06f, 1.6f, 0x5a3a1c, .8f, .7f, -.1f, 23f);        // вёсла
            boat.SetActive(false);
        }

        void BuildDucks()
        {
            // 3 белые, 3 кряквы, 3 жёлтых утёнка
            int[][] dt =
            {
                new[]{0xffffff,0xffffff,0xeeeeee}, new[]{0xffffff,0xffffff,0xeeeeee}, new[]{0xffffff,0xffffff,0xeeeeee},
                new[]{0x8a6a4a,0x2e7d4f,0x6b4a2f}, new[]{0x8a6a4a,0x2e7d4f,0x6b4a2f}, new[]{0x8a6a4a,0x2e7d4f,0x6b4a2f},
                new[]{0xf5d547,0xf5d547,0xe8bf30}, new[]{0xf5d547,0xf5d547,0xe8bf30}, new[]{0xf5d547,0xf5d547,0xe8bf30},
            };
            for (int i = 0; i < dt.Length; i++)
            {
                var g = new GameObject("Duck");
                g.transform.SetParent(transform, false);
                Transform t = g.transform;
                Part(t, sphM, Mat(dt[i][0]), new Vector3(0, .2f, 0), new Vector3(.64f, .51f, .83f), Vector3.zero);
                Part(t, sphM, Mat(dt[i][1]), new Vector3(0, .55f, .3f), new Vector3(.4f, .4f, .4f), Vector3.zero);
                Part(t, sphM, Mat(0x222222), new Vector3(-.1f, .6f, .45f), new Vector3(.1f, .1f, .1f), Vector3.zero);
                Part(t, sphM, Mat(0x222222), new Vector3(.1f, .6f, .45f), new Vector3(.1f, .1f, .1f), Vector3.zero);
                Part(t, sphM, Mat(dt[i][2]), new Vector3(0, .28f, -.38f), new Vector3(.2f, .17f, .31f), new Vector3(-23f, 0, 0));
                Part(t, ConeMesh(6), Mat(0xf28a05), new Vector3(0, .52f, .5f), new Vector3(.14f, .2f, .14f), new Vector3(90f, 0, 0));
                g.transform.localScale = Vector3.one * (i < 6 ? .85f : .5f);
                g.SetActive(false);
                ducks.Add(new Duck { g = g, a0 = .9f + (Random.value - .5f) * (i < 6 ? 1.6f : 2.4f), r = 14f + Random.value * 34f, ph = Random.value * 6f, sp = .5f + Random.value });
            }
        }

        // ---------- насос и наполнение ----------
        public static void StartFill() { if (I != null) I.DoFill(); }

        void DoFill()
        {
            St.ph = "fill";
            Sfx.Play("pump");
            world.FinishPit();
            water.transform.position = new Vector3(0f, -CD, CZ);
            water.SetActive(true);
            St.Say("Насос запущен: озеро наполняется…", 6f);
        }

        void BeginCut()
        {
            St.ph = "cut"; cutT = 0f;
            SaveSys.StashFish();
            boat.SetActive(true);
            if (Pets.I != null) Pets.I.AttachBoat(boat.transform);
            foreach (var d in ducks) d.g.SetActive(St.Owns("duck"));
            World.ShowFence(false);
            cam.transform.SetParent(null);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void CutUpdate()
        {
            cutT += Time.deltaTime;
            float t = cutT, AS = .9f;
            float tx = -Mathf.Cos(AS), tz = Mathf.Sin(AS);
            float sw = Mathf.Sin(t * .4f) * .8f, dd = -8f + 14f * (1f - Mathf.Exp(-t / 14f));
            float bx = CX + tx * dd - tz * sw, bz = CZ + tz * dd + tx * sw;
            boat.transform.position = new Vector3(bx, POOL + Mathf.Sin(t * 1.3f) * .04f, bz);
            boat.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(tx, tz) * Mathf.Rad2Deg + Mathf.Sin(t * .4f) * 3f, Mathf.Sin(t * 1.1f) * 1.7f);
            cam.transform.position = new Vector3(bx - tx * 6.5f, POOL + 2.4f, bz - tz * 6.5f);
            cam.transform.LookAt(new Vector3(bx + tx * 25f, POOL + 7f, bz + tz * 25f));
        }

        void Update()
        {
            if (St.ph == "fill")
            {
                var p = water.transform.position;
                p.y = Mathf.Min(POOL, p.y + Time.deltaTime * (CD + POOL) / 10f);
                water.transform.position = p;
                if (p.y >= POOL) BeginCut();
            }
            else if (St.ph == "cut") CutUpdate();

            if (St.ph == "cut" || St.ph == "fish")
            {
                float t = Time.time;
                foreach (var d in ducks)
                {
                    if (!d.g.activeSelf) continue;
                    float u = t * .12f * d.sp + d.ph, a = d.a0 + Mathf.Sin(u) * .3f, sg = Mathf.Sign(Mathf.Cos(u));
                    if (sg == 0f) sg = 1f;
                    d.g.transform.position = new Vector3(-(CX + d.r * Mathf.Cos(a)), POOL + .04f + Mathf.Sin(t * 2f * d.sp + d.ph) * .03f, CZ + d.r * Mathf.Sin(a));
                    d.g.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(Mathf.Sin(a) * sg, Mathf.Cos(a) * sg) * Mathf.Rad2Deg, 0f);
                }
            }
        }

        void OnGUI()
        {
            if (St.ph != "cut") return;
            float u = Ui;
            if (sBig == null)
            {
                sBig = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                sSmall = new GUIStyle(sBig);
                sBtn = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            }
            sBig.fontSize = Mathf.RoundToInt(56 * u); sSmall.fontSize = Mathf.RoundToInt(20 * u); sBtn.fontSize = Mathf.RoundToInt(22 * u);
            sBig.normal.textColor = Color.white; sSmall.normal.textColor = new Color(1f, 1f, 1f, .92f);
            if (cutT > 3f)
            {
                GUI.Label(new Rect(0, Screen.height * .28f, Screen.width, 80f * u), "Мечта сбылась!", sBig);
                GUI.Label(new Rect(0, Screen.height * .28f + 70f * u, Screen.width, 40f * u), "Вы выкопали озеро и вышли в первое плавание", sSmall);
            }
            if (cutT > 18f && GUI.Button(new Rect(Screen.width / 2f - 160f * u, Screen.height - 130f * u, 320f * u, 60f * u), "Начать рыбалку", sBtn))
                EnterFish(false);
        }

        // ---------- рыбалка ----------
        public void EnterFish(bool loaded)
        {
            St.ph = "fish";
            water.transform.position = new Vector3(0f, POOL, CZ);
            water.SetActive(true);
            boat.SetActive(false);
            if (Pets.I != null) Pets.I.ReleaseBoat();
            World.ShowFence(false);
            if (Gems.I != null) Gems.I.HideAll();
            foreach (var d in ducks) d.g.SetActive(St.Owns("duck"));

            cam.transform.SetParent(player, false);
            cam.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            cam.transform.localRotation = Quaternion.identity;
            if (pc != null) pc.ResetView();

            if (!loaded)
            {
                St.money = 500f; St.fn = 0; St.fv = 0f;
                St.hun = Mathf.Max(St.hun, 60f); St.thi = Mathf.Max(St.thi, 60f);
                Quests.list.Clear();
            }
            else Quests.list.RemoveAll(q => !(q.t == "fcatch" || q.t == "frare" || q.t == "fsell"));
            Quests.Refill();
            if (Fishing.I != null) Fishing.I.EnterFish();

            if (!loaded)
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                St.Say("Озеро готово! У вас " + Fm(500) + ": купите удочку на компьютере (E). Рыбу сдавайте на приёмке, пирс у арки", 10f);
                SaveSys.Save();
            }
        }

        // новая игра (F8): всё возвращаем как было
        public void ResetAll()
        {
            water.SetActive(false); boat.SetActive(false);
            foreach (var d in ducks) d.g.SetActive(false);
            World.ShowFence(true);
            if (Pets.I != null) Pets.I.ReleaseBoat();
            if (cam != null && player != null && cam.transform.parent != player)
            {
                cam.transform.SetParent(player, false);
                cam.transform.localPosition = new Vector3(0f, 1.7f, 0f);
                cam.transform.localRotation = Quaternion.identity;
            }
        }
    }
}
