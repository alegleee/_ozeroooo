using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Ozero.Cfg;

namespace Ozero
{
    // Жизнь после озера: пирс, удочка, поплавок и мини-игра в стиле osu!
    // Чем дешевле рыба, тем легче игра: круги крупнее, медленнее и их меньше. Редкая рыба требует хорошей удочки и наживки.
    public class Fishing : MonoBehaviour
    {
        public static Fishing I;
        public static bool Busy { get { return I != null && I.fg != null; } }
        public static string State { get { return I != null ? I.st : "idle"; } }

        public TerrainWorld world;
        public Camera cam;

        string st = "idle";
        float t, wt, bw, fx, fz, sw;
        int fi, bait;
        Transform rodG, rodTip;
        int rodLook = -9;
        GameObject bob;
        LineRenderer line;
        readonly List<GameObject> pier = new List<GameObject>();
        bool lockedPrev;
        Shader lit, unlit;
        Mesh cube, cylM, sphM;
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();

        class Circ { public float x, y, T, rt; public int done, i; public string txt; }
        class Mini
        {
            public Cfg.Fish f; public int fi;
            public float k, r, A, W, t, hp, dr, pen, et;
            public int combo, maxc, pf, gd, ms, sz, pr;
            public bool end, win, full;
            public Vector2 mp;
            public List<Circ> cs;
            public bool rewarded;
        }
        Mini fg;
        Texture2D disc, ring;
        GUIStyle sTxt;
        float styleK = -1f;

        // ---------- пирс и ограничение берега ----------
        public static bool OnPier(float x, float z)
        {
            return (Mathf.Abs(x) < 1.15f && z > -21f && z < -6f) || (Mathf.Abs(x) < 2.4f && z >= -6f && z < -1f);
        }

        public static float Gnd(TerrainWorld w, float x, float z)
        {
            return St.ph == "fish" && OnPier(x, z) ? .12f : w.HAt(x, z) + World.RockH(x, z);
        }

        public static bool LakeBlock(float x, float z)
        {
            if (St.ph != "fish") return false;
            float dx = x - CX, dz = z - CZ;
            return dx * dx + dz * dz < (CR + .3f) * (CR + .3f) && !OnPier(x, z);
        }

        // ---------- помощники ----------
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

        static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 lp, Vector3 ls, Vector3 euler)
        {
            var g = new GameObject("part");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localEulerAngles = euler; g.transform.localScale = ls;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public void Init(TerrainWorld w, Camera c)
        {
            I = this; world = w; cam = c;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);
            BuildPier(); BuildRod(); BuildBobber(); MakeTextures();
        }

        void BuildPier()
        {
            const int WD = 0x9a7040, DK = 0x5a3d22;
            Transform root = new GameObject("Pier").transform;
            root.SetParent(transform, false);
            GameObject B(float w, float h, float d, int c, float x, float y, float z) { var g = Part(root, cube, Mat(c), new Vector3(x, y, z), new Vector3(w, h, d), Vector3.zero); pier.Add(g); return g; }
            GameObject Cy(float r, float h, int c, float x, float y, float z) { var g = Part(root, cylM, Mat(c), new Vector3(x, y, z), new Vector3(2 * r, h / 2f, 2 * r), Vector3.zero); pier.Add(g); return g; }
            B(2.3f, .14f, 15.2f, WD, 0, .05f, -13.4f); B(4.8f, .14f, 5.2f, WD, 0, .05f, -3.6f);
            for (float z = -20.6f; z < -1f; z += .9f) B(z < -6f ? 2.34f : 4.84f, .02f, .05f, DK, 0, .13f, z);
            foreach (float z in new float[] { -18f, -14f, -10f, -6.6f }) foreach (float x in new float[] { -1.05f, 1.05f }) Cy(.1f, 6f, DK, x, -2.9f, z);
            foreach (float x in new float[] { -2.3f, 2.3f }) foreach (float z in new float[] { -1.3f, -5.2f }) Cy(.12f, 6f, DK, x, -2.9f, z);
            foreach (float x in new float[] { -1.1f, 1.1f })
            {
                B(.08f, .08f, 15.2f, 0x6b4a2a, x, .95f, -13.4f);
                for (float z = -20.5f; z < -6f; z += 3f) B(.08f, .9f, .08f, 0x6b4a2a, x, .5f, z);
            }
            foreach (var g in pier) g.SetActive(false);
        }

        public void ShowPier(bool v) { foreach (var g in pier) g.SetActive(v); }

        void BuildRod()
        {
            rodG = new GameObject("Rod").transform;
            rodG.SetParent(cam.transform, false);
            rodG.localPosition = new Vector3(.35f, -.32f, .45f);
            rodG.localRotation = Quaternion.Euler(-28.6f, 0f, 0f);
            rodTip = new GameObject("tip").transform;
            rodTip.SetParent(rodG, false);
            rodTip.localPosition = new Vector3(0f, 0f, 1.9f);
            rodG.gameObject.SetActive(false);
        }

        void RebuildRod(int tier)
        {
            var kill = new List<GameObject>();
            foreach (Transform c in rodG) if (c != rodTip) kill.Add(c.gameObject);
            foreach (var g in kill) Destroy(g);
            int[] cs = { 0xc9a15a, 0x8a5a2b, 0x3fa58f, 0x2b2f36, 0x15181c, 0xffc83d };
            Part(rodG, cylM, Mat(cs[Mathf.Clamp(tier, 0, 5)]), new Vector3(0, 0, .95f), new Vector3(.032f, .95f, .032f), new Vector3(90, 0, 0));
            Part(rodG, cylM, Mat(0x3a2a1c), new Vector3(0, 0, .1f), new Vector3(.06f, .15f, .06f), new Vector3(90, 0, 0));
            Part(rodG, cylM, Mat(0x888e96), new Vector3(.04f, -.04f, .3f), new Vector3(.1f, .025f, .1f), new Vector3(0, 0, 90));
        }

        void BuildBobber()
        {
            bob = new GameObject("Bobber");
            bob.transform.SetParent(transform, false);
            var red = new Material(unlit); red.SetColor("_BaseColor", Hex(0xff3b30));
            var wht = new Material(unlit); wht.SetColor("_BaseColor", Color.white);
            Part(bob.transform, sphM, red, new Vector3(0, .03f, 0), new Vector3(.24f, .24f, .24f), Vector3.zero);
            Part(bob.transform, sphM, wht, new Vector3(0, -.05f, 0), new Vector3(.2f, .2f, .2f), Vector3.zero);
            Part(bob.transform, cylM, red, new Vector3(0, .2f, 0), new Vector3(.03f, .15f, .03f), Vector3.zero);
            bob.SetActive(false);
            var lg = new GameObject("Line");
            lg.transform.SetParent(transform, false);
            line = lg.AddComponent<LineRenderer>();
            line.positionCount = 2; line.startWidth = .012f; line.endWidth = .012f; line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lm = new Material(unlit); lm.SetColor("_BaseColor", Color.white);
            line.material = lm;
            line.enabled = false;
        }

        void MakeTextures()
        {
            const int S = 128;
            disc = new Texture2D(S, S, TextureFormat.RGBA32, true); ring = new Texture2D(S, S, TextureFormat.RGBA32, true);
            var pd = new Color[S * S]; var pr = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + .5f - S / 2f) / (S / 2f), dy = (y + .5f - S / 2f) / (S / 2f), d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01((1f - d) * (S / 2f) / 1.5f);
                    pd[y * S + x] = new Color(1, 1, 1, edge);
                    pr[y * S + x] = new Color(1, 1, 1, edge * Mathf.Clamp01((d - .9f) * (S / 2f) / 1.5f));
                }
            disc.SetPixels(pd); ring.SetPixels(pr);
            disc.wrapMode = ring.wrapMode = TextureWrapMode.Clamp;
            disc.Apply(); ring.Apply();
        }

        // ---------- выход в рыбалку / сброс ----------
        public void EnterFish()
        {
            ShowPier(true);
            st = "idle"; fg = null; bob.SetActive(false); line.enabled = false;
        }

        public void ResetAll()
        {
            fg = null; st = "idle";
            if (bob != null) bob.SetActive(false);
            if (line != null) line.enabled = false;
            ShowPier(false);
            if (rodG != null) rodG.gameObject.SetActive(false);
            rodLook = -9;
        }

        // ---------- выбор рыбы ----------
        int PickFish(int b)
        {
            float tot = 0f; var ws = new float[FISH.Length];
            for (int i = 0; i < FISH.Length; i++)
            {
                var f = FISH[i];
                if (f.b > b || f.r > St.rod) continue;
                ws[i] = f.w * (f.b == b ? 4f : Mathf.Pow(.4f, b - f.b)) * (1f + .1f * St.lk * f.b);
                tot += ws[i];
            }
            float u = Random.value * tot;
            for (int i = 0; i < ws.Length; i++) if (ws[i] > 0f) { u -= ws[i]; if (u <= 0f) return i; }
            return 0;
        }

        static void Say(string s, float d = 3f) { St.Say(s, d); }

        // ---------- подсказки и интерфейс ----------
        public static string Msg()
        {
            if (St.rod < 0) return "У вас нет удочки: купите её на компьютере (E) — " + Fm(RODS[0].c);
            string s = State;
            if (s == "idle") return "ЛКМ — забросить удочку · наживка: " + BAIT[St.bs].n + (St.bs > 0 ? " ×" + St.bt[St.bs] : "");
            if (s == "wait") return "Ждём поклёвку… (ЛКМ — смотать)";
            if (s == "bite") return "Клюёт! ЛКМ — подсечь!";
            return "";
        }

        public static string Hud()
        {
            return (St.cheat ? "∞" : Fm(St.money)) + "    Опыт: " + St.xp.ToString("0") + "    Алмазы: " + (St.cheat ? "∞" : St.gm.ToString())
                + "    Улов: " + St.fn + (St.fn > 0 ? " (" + Fm(St.fv * St.Pm) + ")" : "");
        }

        public static string Hud2()
        {
            return (St.rod >= 0 ? RODS[St.rod].n : "нет удочки") + "   Наживка: " + BAIT[St.bs].n + (St.bs > 0 ? " ×" + St.bt[St.bs] : "");
        }

        public static void SellFish()
        {
            if (St.fn <= 0) { Say("Улов пуст: забросьте удочку", 2f); return; }
            float g = Mathf.Round(St.fv * St.Pm);
            St.money += g; St.earn += g;
            Quests.Add("fsell", Mathf.Round(g / 100f));
            Sfx.Play("sell");
            Say("Продано рыбы: " + St.fn + " шт., +" + Fm(g));
            St.fn = 0; St.fv = 0f;
            SaveSys.Save();
        }

        // ---------- магазин (вкладка «Рыбалка») ----------
        static bool B(string text, bool en, GUIStyle s, float u)
        {
            GUI.enabled = en;
            bool r = GUILayout.Button(text, s, GUILayout.MinHeight(38f * u));
            GUI.enabled = true;
            if (r) Sfx.Play("buy");
            return r;
        }

        static string RodDesc(int i)
        {
            var names = new List<string>();
            foreach (var f in FISH) if (f.r == i) names.Add(f.n);
            return "Круги крупнее на " + 7 * i + "%, больше времени на попадание · заброс до " + (12 + 4 * i) + " м · открывает: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "—");
        }

        public static void ShopUI(GUIStyle btn, GUIStyle lab, GUIStyle head, float u)
        {
            GUILayout.Label("Удочка: " + (St.rod >= 0 ? RODS[St.rod].n + " (ур. " + (St.rod + 1) + ")" : "нет"), lab);
            if (St.rod + 1 < RODS.Length)
            {
                var r2 = RODS[St.rod + 1];
                if (B((St.rod < 0 ? "Купить первую удочку: " : "Улучшить: ") + r2.n + " — " + Fm(r2.c) + "\n" + RodDesc(St.rod + 1), St.cheat || St.money >= r2.c, btn, u))
                { if (!St.cheat) St.money -= r2.c; St.rod++; SaveSys.Save(); }
            }
            else GUILayout.Label("Лучшая удочка куплена", lab);

            GUILayout.Space(8f * u);
            GUILayout.Label("Наживка (выбрана: " + BAIT[St.bs].n + ")", head);
            if (B((St.bs == 0 ? "> " : "") + "Без наживки — бесплатно, для мелкой рыбы. Дорогая и редкая рыба клюёт на лучшую наживку", true, btn, u)) St.bs = 0;
            for (int i = 1; i < BAIT.Length; i++)
            {
                GUILayout.BeginHorizontal();
                if (B((St.bs == i ? "> " : "") + BAIT[i].n + " ×" + St.bt[i], true, btn, u)) St.bs = i;
                int cost = BAIT[i].c * 10;
                if (B("Купить 10 — " + Fm(cost), St.cheat || St.money >= cost, btn, u))
                { if (!St.cheat) St.money -= cost; St.bt[i] += 10; St.bs = i; SaveSys.Save(); }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f * u);
            int got = 0;
            for (int i = 0; i < FISH.Length; i++) if (St.fc[i] > 0) got++;
            GUILayout.Label("Журнал улова (" + got + "/" + FISH.Length + ")", head);
            for (int i = 0; i < FISH.Length; i++)
                GUILayout.Label(St.fc[i] > 0
                    ? FISH[i].n + " ×" + St.fc[i] + ", рекорд " + St.fz[i] + " см"
                    : "??? · нужна наживка: " + BAIT[FISH[i].b].n + ", удочка ур. " + (FISH[i].r + 1), lab);
        }

        // ---------- заброс и поклёвка ----------
        Vector3 Origin()
        {
            if (rodG.gameObject.activeInHierarchy) return rodTip.position;
            return PlayerController.Third ? PlayerController.HandPos : cam.transform.position + cam.transform.forward * .6f;
        }

        void Click()
        {
            if (St.rod < 0) { Say("Сначала купите удочку на компьютере (E): " + Fm(RODS[0].c), 4f); return; }
            if (st == "idle") Cast();
            else if (st == "wait")
            {
                if (bait > 0) St.bt[bait]++;
                st = "idle"; bob.SetActive(false); line.enabled = false; sw = .6f;
                Say("Леска смотана, наживка цела", 2f);
            }
            else if (st == "bite") MiniStart();
        }

        void Cast()
        {
            float pit = cam.transform.localEulerAngles.x; if (pit > 180f) pit -= 360f;
            float webPitch = -pit * Mathf.Deg2Rad;                              // вверх положительно
            float d = Mathf.Max(4f, Mathf.Min(12f + 4f * St.rod, 10f + (webPitch + .15f) * 35f));
            Vector3 f = cam.transform.forward; f.y = 0f;
            if (f.sqrMagnitude < .0001f) f = Vector3.forward;
            f.Normalize();
            Vector3 p0 = cam.transform.parent != null ? cam.transform.parent.position : cam.transform.position;
            float x = 0f, z = 0f; bool ok = false;
            for (; d >= 3f; d -= 1.5f)
            {
                x = p0.x + f.x * d; z = p0.z + f.z * d;
                float dx = x - CX, dz = z - CZ;
                if (Mathf.Sqrt(dx * dx + dz * dz) < CR - 2f) { ok = true; break; }
            }
            if (!ok) { Say("Забросить можно только в воду: встаньте на пирс у арки и смотрите на озеро", 4f); return; }
            int b = St.bs;
            if (b > 0 && St.bt[b] <= 0) { b = 0; Say("Наживка закончилась: ловим без неё"); }
            if (b > 0) St.bt[b]--;
            bait = b; fi = PickFish(b); fx = x; fz = z;
            st = "fly"; t = 0f; sw = 1f;
            wt = (2f + Random.value * 5f) * (1f - .05f * St.rod) * (St.wx == 1 ? .75f : 1f);
            bob.SetActive(true); line.enabled = true;
            Sfx.Play("cast");
        }

        void Splash(float x, float z)
        {
            Sfx.Play("splash");
        }

        void Update()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null || ms == null || rodG == null) return;
            bool fish = St.ph == "fish";
            if (!fish) { lockedPrev = Cursor.lockState == CursorLockMode.Locked; return; }

            float dt = Mathf.Min(.1f, Time.deltaTime);
            if (rodLook != St.rod) { rodLook = St.rod; if (St.rod >= 0) RebuildRod(St.rod); }
            rodG.gameObject.SetActive(St.rod >= 0 && !PlayerController.Third);

            if (fg != null) { MiniUpdate(dt, kb, ms); }
            else if (!St.shop && !St.con && !St.menu && St.sleep <= 0f)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                if (locked && lockedPrev && ms.leftButton.wasPressedThisFrame) Click();
                lockedPrev = locked;
            }
            else lockedPrev = false;

            // анимация удилища и состояния
            sw = Mathf.Max(0f, sw - dt * 2.2f);
            rodG.localRotation = Quaternion.Euler(-28.6f + 46f * sw, 0f, 0f);
            if (st == "fly")
            {
                t += dt; float u = Mathf.Min(1f, t / .7f); Vector3 o = Origin();
                bob.transform.position = new Vector3(o.x + (fx - o.x) * u, o.y + (POOL + .05f - o.y) * u + Mathf.Sin(u * Mathf.PI) * 3.2f, o.z + (fz - o.z) * u);
                if (u >= 1f) { st = "wait"; t = 0f; Splash(fx, fz); }
            }
            else if (st == "wait")
            {
                t += dt;
                bob.transform.position = new Vector3(fx, POOL + .03f + Mathf.Sin(Time.time * 2.2f) * .025f, fz);
                if (t >= wt)
                {
                    st = "bite"; t = 0f;
                    Sfx.Play("bite");
                    bw = Mathf.Max(.8f, 1.5f - .05f * FISH[fi].d) * (1f + .05f * St.rod);
                    Splash(fx, fz);
                }
            }
            else if (st == "bite")
            {
                t += dt;
                bob.transform.position = new Vector3(fx, POOL - .07f + Mathf.Sin(Time.time * 30f) * .05f, fz);
                if (t > bw) { st = "idle"; bob.SetActive(false); line.enabled = false; Say("Рыба сорвалась: поклёвку нужно подсекать сразу"); }
            }
            if (line.enabled)
            {
                line.SetPosition(0, Origin());
                line.SetPosition(1, bob.transform.position + Vector3.up * .1f);
            }
        }

        // ---------- мини-игра ----------
        List<Vector2> Gen(int n, float r, float k, float d)
        {
            float W = Screen.width, H = Screen.height, m = r + 24f * k, top = 95f * k + r * .4f, bot = Mathf.Max(top + 40f, H - r - 50f * k);
            float x = W / 2f, y = H / 2f;
            var outp = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    float dist = (2f + Random.value * 2f + d * .15f) * r; bool ok = false;
                    for (int q = 0; q < 12 && !ok; q++)
                    {
                        float a = Random.value * 6.283f, nx = x + Mathf.Cos(a) * dist, ny = y + Mathf.Sin(a) * dist;
                        if (nx > m && nx < W - m && ny > top && ny < bot) { x = nx; y = ny; ok = true; }
                    }
                    if (!ok) { x = m + Random.value * Mathf.Max(1f, W - 2f * m); y = top + Random.value * (bot - top); }
                }
                outp.Add(new Vector2(x, y));
            }
            return outp;
        }

        void MiniStart()
        {
            var f = FISH[fi]; int rt = Mathf.Max(0, St.rod); float d = f.d;
            float k = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) / 750f, .7f, 1.4f);
            float r = Mathf.Max(30f, 60f - 3.4f * d) * (1f + .07f * rt) * k;
            float A = Mathf.Max(.5f, 1.45f - .09f * d) * (1f + .04f * rt);
            float gap = Mathf.Max(.4f, 1.05f - .07f * d);
            int n = Mathf.RoundToInt(5f + d * 1.5f);
            float W = Mathf.Max(.13f, .4f - .026f * d) * (1f + .06f * rt);
            var ps = Gen(n, r, k, d);
            fg = new Mini { f = f, fi = fi, k = k, r = r, A = A, W = W, hp = 55f, dr = d * .35f, pen = (10f + d * 1.5f) * (1f - .05f * rt), cs = new List<Circ>() };
            for (int i = 0; i < n; i++) fg.cs.Add(new Circ { x = ps[i].x, y = ps[i].y, T = .9f + i * gap, i = i });
            st = "game";
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void MMiss(Circ c, string txt)
        {
            c.done = 3; c.rt = fg.t; c.txt = txt; fg.combo = 0; fg.ms++; fg.hp -= fg.pen;
        }

        void MClick(Vector2 p)
        {
            var g = fg; if (g == null || g.end) return;
            Circ c = null;
            foreach (var q in g.cs) if (q.done == 0) { c = q; break; }
            if (c == null) return;
            float dt = g.t - c.T;
            if (Vector2.Distance(p, new Vector2(c.x, c.y)) > g.r * 1.08f) return;
            if (dt < -g.W * 2.2f) return;
            if (dt < -g.W) { MMiss(c, "Рано"); return; }
            if (dt > g.W) return;
            bool pf = Mathf.Abs(dt) < g.W * .45f;
            c.done = pf ? 1 : 2; c.rt = g.t; c.txt = pf ? "Отлично" : "Хорошо";
            g.combo++; g.maxc = Mathf.Max(g.maxc, g.combo);
            Sfx.Ping(pf ? 900f + Mathf.Min(g.combo, 20) * 14f : 640f);
            if (pf) g.pf++; else g.gd++;
            g.hp = Mathf.Min(100f, g.hp + (pf ? 5f : 3f));
        }

        void MReward()
        {
            var g = fg; var f = g.f; int n = g.cs.Count;
            float acc = (g.pf + g.gd * .6f) / n; bool full = g.ms == 0;
            int sz = Mathf.RoundToInt(f.a + (f.z - f.a) * Mathf.Min(1f, .12f + .88f * Mathf.Pow(Random.value, 1.6f) * (.55f + .45f * acc)));
            float rel = (sz - f.a) / Mathf.Max(1f, f.z - f.a);
            int pr = Mathf.Max(1, Mathf.RoundToInt(f.p * (.6f + .8f * rel) * (.8f + .35f * acc) * (full ? 1.15f : 1f)));
            St.fn++; St.fv += pr; St.fc[g.fi]++; St.fz[g.fi] = Mathf.Max(St.fz[g.fi], sz);
            St.xp += Mathf.Max(1, Mathf.RoundToInt(f.d * 1.5f));
            if (f.g > 0) St.gm += f.g;
            Quests.Add("fcatch", 1);
            if (f.b >= 2) Quests.Add("frare", 1);
            g.sz = sz; g.pr = pr; g.full = full; g.rewarded = true;
        }

        void MiniUpdate(float dt, Keyboard kb, Mouse ms)
        {
            var g = fg;
            Vector2 mp = ms.position.ReadValue();
            g.mp = new Vector2(mp.x, Screen.height - mp.y);
            if (ms.leftButton.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) MClick(g.mp);
            if (kb.escapeKey.wasPressedThisFrame) { MFinish(false, true); return; }
            g.t += dt;
            if (!g.end)
            {
                g.hp -= g.dr * dt;
                foreach (var c in g.cs) if (c.done == 0 && g.t > c.T + g.W) MMiss(c, "Мимо");
                bool all = true;
                foreach (var c in g.cs) if (c.done == 0) all = false;
                if (g.hp <= 0f) { g.hp = 0f; g.end = true; g.win = false; g.et = g.t; }
                else if (all) { g.end = true; g.win = true; g.et = g.t; MReward(); }
            }
            else if (g.t > g.et + 2.1f) MFinish(g.win, false);
        }

        void MFinish(bool win, bool esc)
        {
            var g = fg; fg = null;
            st = "idle"; bob.SetActive(false); line.enabled = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            Sfx.Play(win ? "catch" : "fail");
            if (!win) Say(esc ? "Вы отпустили рыбу" : "Рыба сорвалась: попробуйте ещё раз");
            else if (g != null && g.rewarded) Say("Улов: " + g.f.n + ", " + g.sz + " см · " + Fm(g.pr) + (g.f.g > 0 ? " и +" + g.f.g + " алмаз." : ""), 4f);
            SaveSys.Save();
        }

        // ---------- рисование мини-игры (IMGUI) ----------
        void Styles(float k)
        {
            if (sTxt != null && Mathf.Abs(k - styleK) < .001f) return;
            styleK = k;
            sTxt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            sTxt.normal.textColor = Color.white;
        }

        void Txt(string s, float cx, float cy, int size, Color c)
        {
            sTxt.fontSize = size; sTxt.normal.textColor = c;
            GUI.Label(new Rect(cx - 500f, cy - size, 1000f, size * 2f), s, sTxt);
        }

        void Disc(float x, float y, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x - r, y - r, 2f * r, 2f * r), disc); GUI.color = Color.white; }
        void Ring(float x, float y, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x - r, y - r, 2f * r, 2f * r), ring); GUI.color = Color.white; }

        void OnGUI()
        {
            if (fg == null) return;
            GUI.depth = -10;
            var g = fg; float W = Screen.width, H = Screen.height, k = g.k;
            Styles(k);
            Color fc = Hex(g.f.col);

            GUI.color = new Color(.03f, .09f, .17f, .35f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = Color.white;
            int stars = Mathf.CeilToInt(g.f.d / 2f);
            Txt(g.f.n + "   сложность " + stars + "/5", W / 2f, 30f * k, Mathf.RoundToInt(20f * k), Color.white);
            float bw2 = Mathf.Min(360f * k, W * .6f), bx = W / 2f - bw2 / 2f, by = 46f * k;
            GUI.color = new Color(0, 0, 0, .45f); GUI.DrawTexture(new Rect(bx, by, bw2, 10f * k), Texture2D.whiteTexture);
            GUI.color = g.hp > 35f ? new Color(.37f, .88f, .54f) : g.hp > 18f ? new Color(1f, .82f, .4f) : new Color(1f, .36f, .36f);
            GUI.DrawTexture(new Rect(bx, by, bw2 * Mathf.Max(0f, g.hp) / 100f, 10f * k), Texture2D.whiteTexture); GUI.color = Color.white;
            Txt("Натяжение лески", W / 2f, by + 26f * k, Mathf.RoundToInt(12f * k), Color.white);

            for (int i = g.cs.Count - 1; i >= 0; i--)
            {
                var q = g.cs[i];
                if (q.done == 0)
                {
                    float ap = q.T - g.A;
                    if (g.t < ap) continue;
                    float u = Mathf.Max(0f, (q.T - g.t) / g.A), al = Mathf.Min(1f, (g.t - ap) / .2f);
                    Disc(q.x, q.y, g.r, new Color(fc.r, fc.g, fc.b, al * .4f));
                    Ring(q.x, q.y, g.r, new Color(1, 1, 1, al));
                    Ring(q.x, q.y, g.r * (1f + 2.4f * u), new Color(1, 1, 1, al * .9f));
                    Txt((q.i + 1).ToString(), q.x, q.y, Mathf.RoundToInt(g.r * .7f), new Color(1, 1, 1, al));
                }
                else
                {
                    float a = g.t - q.rt;
                    if (a >= .45f) continue;
                    float al = 1f - a / .45f;
                    if (q.done == 3)
                    {
                        Txt("x", q.x, q.y, Mathf.RoundToInt(g.r * .9f), new Color(1f, .42f, .42f, al));
                        Txt(q.txt, q.x, q.y - g.r - 8f * k, Mathf.RoundToInt(14f * k), new Color(1f, .42f, .42f, al));
                    }
                    else
                    {
                        Color c = q.done == 1 ? new Color(1f, .82f, .4f, al) : new Color(1, 1, 1, al);
                        Ring(q.x, q.y, g.r * (1f + .5f * a / .45f), c);
                        Txt(q.txt, q.x, q.y - g.r - 8f * k, Mathf.RoundToInt(14f * k), c);
                    }
                }
            }
            Txt("x" + g.combo, 60f * k, H - 30f * k, Mathf.RoundToInt(28f * k), Color.white);

            if (g.end)
            {
                float bw3 = Mathf.Min(420f * k, W - 40f);
                GUI.color = new Color(.04f, .08f, .13f, .85f); GUI.DrawTexture(new Rect(W / 2f - bw3 / 2f, H / 2f - 70f * k, bw3, 140f * k), Texture2D.whiteTexture); GUI.color = Color.white;
                Txt(g.win ? "Поймана рыба!" : "Рыба сорвалась…", W / 2f, H / 2f - 30f * k, Mathf.RoundToInt(26f * k), g.win ? new Color(.49f, 1f, .69f) : new Color(1f, .54f, .54f));
                if (g.win && g.rewarded)
                {
                    Txt(g.f.n + " · " + g.sz + " см · " + Fm(g.pr), W / 2f, H / 2f + 8f * k, Mathf.RoundToInt(17f * k), Color.white);
                    Txt((g.full ? "Идеально, без промахов! +15%" : "Промахов: " + g.ms) + (g.f.g > 0 ? " · +" + g.f.g + " алмаз." : ""), W / 2f, H / 2f + 38f * k, Mathf.RoundToInt(15f * k), Color.white);
                }
                else Txt("Леска не выдержала. Попробуйте ещё раз", W / 2f, H / 2f + 12f * k, Mathf.RoundToInt(16f * k), Color.white);
            }
        }
    }
}
