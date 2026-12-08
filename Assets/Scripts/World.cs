using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Постройки, деревья, горы, ограда, арка и коллизии.
    // Координаты записаны как в браузерной версии, по X зеркалятся, чтобы картинка совпадала с ней.
    public class World : MonoBehaviour
    {
        public Transform player;
        public static TerrainWorld TW;   // для проверки, не закрыта ли вывеска землёй

        static readonly List<Vector4> rockHills = new List<Vector4>();   // x, z, радиус, высота: на камни можно взойти
        public static float RockH(float x, float z)
        {
            float h = 0f;
            for (int i = 0; i < rockHills.Count; i++)
            {
                var k = rockHills[i];
                float dx = x - k.x, dz = z - k.y;
                float d2 = (dx * dx + dz * dz) / (k.z * k.z);
                if (d2 >= 1f) continue;
                float v = k.w * Mathf.Min(1f, (1f - d2) * 1.8f);
                if (v > h) h = v;
            }
            return h;
        }
        static readonly List<Vector4> rects = new List<Vector4>();    // minX, maxX, minZ, maxZ
        static readonly List<Vector3> circles = new List<Vector3>();  // x, z, радиус

        Shader lit, unlit;
        Font font;
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        readonly Dictionary<int, Material> glows = new Dictionary<int, Material>();
        readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();
        Mesh cube, cylM, sphM;
        static readonly List<GameObject> fenceObjs = new List<GameObject>();
        public static void ShowFence(bool v) { foreach (var g in fenceObjs) if (g != null) g.SetActive(v); }
        Transform root, door;
        Light il1, il2;
        float doorAng;
        System.Random rnd;

        // ---------- коллизии ----------
        public static bool Blocked(float x, float z)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                if (x > r.x && x < r.y && z > r.z && z < r.w) return true;
            }
            for (int i = 0; i < circles.Count; i++)
            {
                var c = circles[i];
                float dx = x - c.x, dz = z - c.y;
                if (dx * dx + dz * dz < c.z * c.z) return true;
            }
            return Dyn(x, z);
        }

        static bool WIn(float x, float z, float x0, float x1, float z0, float z1) { return x > -x1 && x < -x0 && z > z0 && z < z1; }
        static bool Circ(float x, float z, float wx, float wz, float r) { float dx = x + wx, dz = z - wz; return dx * dx + dz * dz < r * r; }

        // коллизии купленного: диван, камин, вазы, домики питомцев, фонари
        static bool Dyn(float x, float z)
        {
            if (Machines.Blocks(x, z)) return true;
            if (Fishing.LakeBlock(x, z)) return true;
            if (St.Owns("sofa") && WIn(x, z, 2f, 5.2f, -32.3f, -31.1f)) return true;
            if (St.Owns("fire") && WIn(x, z, 7.6f, 8.8f, -34.1f, -31.9f)) return true;
            if (St.Owns("vase") && (Circ(x, z, -2.6f, -40f, .5f) || Circ(x, z, -7.8f, -31.3f, .5f) || Circ(x, z, 7.8f, -31.3f, .5f))) return true;
            if (St.House("cat") && Circ(x, z, -5.3f, -38.3f, .75f)) return true;
            if (St.House("ham") && WIn(x, z, -5.7f, -4.3f, -32.7f, -31.9f)) return true;
            if (St.House("dog") && WIn(x, z, 12f, 15f, -36.2f, -32.8f)) return true;
            if (St.House("bar") && WIn(x, z, 15.4f, 21.6f, -37f, -32f)) return true;
            if (St.Owns("lamp"))
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f + .9f;
                    if (Circ(x, z, CX + (CR + 2.6f) * Mathf.Cos(a), CZ + (CR + 2.6f) * Mathf.Sin(a), .6f)) return true;
                }
            return false;
        }

        // проверка с учётом "толщины" игрока
        public static bool Hit(float x, float z)
        {
            const float r = .3f;
            return Blocked(x, z) || Blocked(x + r, z) || Blocked(x - r, z) || Blocked(x, z + r) || Blocked(x, z - r);
        }

        // прямоугольник в координатах браузерной версии
        static void WallRect(float x0, float x1, float z0, float z1) { rects.Add(new Vector4(-x1, -x0, z0, z1)); }

        // ---------- помощники ----------
        float R() { return (float)rnd.NextDouble(); }
        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        Material Mat(Color c)
        {
            int key = ((Color32)c).GetHashCode();
            Material m;
            if (!mats.TryGetValue(key, out m))
            {
                m = new Material(lit);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", .1f);
                mats[key] = m;
            }
            return m;
        }
        Material Mat(int hex) { return Mat(Hex(hex)); }

        Material Glow(int hex)
        {
            Material m;
            if (!glows.TryGetValue(hex, out m))
            {
                m = new Material(unlit);
                m.SetColor("_BaseColor", Hex(hex));
                glows[hex] = m;
            }
            return m;
        }

        GameObject Mk(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var g = new GameObject("p");
            var t = g.transform;
            t.SetParent(root, false);
            t.position = pos; t.rotation = rot; t.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // поворот: rx, ry, rz в градусах (как в браузерной версии, знаки для ry и rz меняются из-за зеркала)
        GameObject Box(float w, float h, float d, int c, float x, float y, float z, float rx = 0, float ry = 0, float rz = 0)
        {
            return Mk(cube, Mat(c), new Vector3(-x, y, z), Quaternion.Euler(rx, -ry, -rz), new Vector3(w, h, d));
        }

        GameObject Cyl(float r, float h, int c, float x, float y, float z, float rz = 0)
        {
            return Mk(cylM, Mat(c), new Vector3(-x, y, z), Quaternion.Euler(0, 0, -rz), new Vector3(2 * r, h / 2f, 2 * r));
        }

        GameObject Sph(float r, int c, float x, float y, float z, bool glow = false)
        {
            return Mk(sphM, glow ? Glow(c) : Mat(c), new Vector3(-x, y, z), Quaternion.identity, new Vector3(2 * r, 2 * r, 2 * r));
        }

        GameObject Cone(float r, float h, int seg, int c, float x, float y, float z, float ryDeg = 0)
        {
            return Mk(ConeMesh(seg), Mat(c), new Vector3(-x, y, z), Quaternion.Euler(0, ryDeg, 0), new Vector3(r, h, r));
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

        // вывеска: faceYaw — куда она смотрит (180: на игрока, стоящего с +Z; 0: с -Z; 90: с -X)
        void Sign(string text, float w, float h, float x, float y, float z, string bg, string fg, float faceYaw, bool both = false)
        {
            Color cb, cf;
            ColorUtility.TryParseHtmlString(bg, out cb);
            ColorUtility.TryParseHtmlString(fg, out cf);
            var rot = Quaternion.Euler(0, faceYaw, 0);
            Vector3 p = new Vector3(-x, y, z);
            Mk(cube, Mat(cb), p, rot, new Vector3(w, h, .06f));
            SignText(text, w, h, cf, p + rot * new Vector3(0, 0, -.05f), rot);
            if (both)   // вторая сторона: надпись читается и с обратной стороны
            {
                var rb = rot * Quaternion.Euler(0, 180f, 0);
                SignText(text, w, h, cf, p + rot * new Vector3(0, 0, .05f), rb);
            }
        }

        void SignText(string text, float w, float h, Color cf, Vector3 pos, Quaternion rot)
        {
            var tg = new GameObject("SignText");
            tg.transform.SetParent(root, false);
            tg.transform.position = pos;
            tg.transform.rotation = rot;
            var tm = tg.AddComponent<TextMesh>();
            tm.text = text; tm.font = font; tm.fontSize = 100; tm.characterSize = .1f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = cf;
            var mr = tg.GetComponent<MeshRenderer>();
            if (mr == null) mr = tg.AddComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fit = tg.AddComponent<SignFit>();
            fit.w = w; fit.h = h;
        }

        // ---------- сборка мира ----------
        public void Build()
        {
            rects.Clear(); circles.Clear(); fenceObjs.Clear(); rockHills.Clear();
            rnd = new System.Random(20260101);
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 64);
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);
            root = new GameObject("WorldProps").transform;

            BuildHouse();
            BuildComputer();
            BuildReceiving();
            BuildYard();
            BuildArch();
            BuildFence();
            BuildTrees();
            BuildRocks();
            BuildMountains();
            BuildColliders();
        }

        void BuildHouse()
        {
            // крыша-пирамида
            Cone(14f, 5f, 4, 0x8a3b2e, 0, 10.53f, -36f, 45f);

            // дверь (открывается сама, когда игрок рядом)
            var dp = new GameObject("DoorPivot").transform;
            dp.SetParent(root, false);
            dp.position = new Vector3(1.5f, 0f, -30.2f);
            door = dp;
            Box(3, 5, .25f, 0x6b4a2f, 0, 2.5f, -30.2f).transform.SetParent(dp, true);
            Sph(.12f, 0xe6b422, 1f, 2.4f, -30.02f, true).transform.SetParent(dp, true);

            // окна
            Box(2.5f, 2.5f, .3f, 0xcfe9f7, -6, 4.5f, -29.9f); Box(2.5f, 2.5f, .3f, 0xcfe9f7, 6, 4.5f, -29.9f);
            Box(2.5f, 2.5f, .1f, 0xbfe3f7, -6, 4.5f, -30.45f); Box(2.5f, 2.5f, .1f, 0xbfe3f7, 6, 4.5f, -30.45f);

            // крыльцо и косяк двери
            Box(8, .35f, 1.8f, 0x9a7a56, 0, .17f, -29.1f);
            Box(3.6f, .3f, .6f, 0x4a3220, 0, 5.15f, -29.9f);
            Box(.3f, 5, .5f, 0x4a3220, -1.75f, 2.5f, -29.9f); Box(.3f, 5, .5f, 0x4a3220, 1.75f, 2.5f, -29.9f);
            Sph(.25f, 0xffd166, 2.7f, 4.2f, -29.9f, true);

            // ставни, ящики с цветами
            int[] fc = { 0xe84a5f, 0xffd166, 0xf78fb3, 0xffffff };
            foreach (float sx in new float[] { -6f, 6f })
            {
                Box(3.2f, 3.2f, .15f, 0xf2e6d0, sx, 4.5f, -29.95f);
                Box(.9f, 2.8f, .12f, 0x2f6b3a, sx - 2.2f, 4.5f, -29.9f); Box(.9f, 2.8f, .12f, 0x2f6b3a, sx + 2.2f, 4.5f, -29.9f);
                Box(2.9f, .5f, .6f, 0x7a4a24, sx, 3f, -29.6f);
                for (int i = 0; i < 4; i++) Sph(.2f, fc[i], sx - 1f + i * .66f, 3.35f, -29.6f);
            }

            // труба
            Box(1.5f, 4, 1.5f, 0x8a5a44, 5.2f, 11, -36.8f); Box(1.8f, .3f, 1.8f, 0x5a3a2c, 5.2f, 13.1f, -36.8f);

            // стены
            int wc = 0xd9b88f;
            Box(7.5f, 8, .4f, wc, -5.25f, 4, -30.2f); Box(7.5f, 8, .4f, wc, 5.25f, 4, -30.2f); Box(3, 3, .4f, wc, 0, 6.5f, -30.2f);
            Box(18, 8, .4f, wc, 0, 4, -42f);
            Box(.4f, 8, 12, wc, -9, 4, -36.1f); Box(.4f, 8, 12, wc, 9, 4, -36.1f);

            // пол, потолок, ковёр
            Box(17.6f, .06f, 11.6f, 0xb58b5a, 0, .03f, -36f);
            Box(17.6f, .2f, 11.6f, 0xf2e6d0, 0, 7.9f, -36f);
            Box(5, .05f, 3.4f, 0xc9604a, -2, .09f, -35f);

            // кровать
            Box(3.4f, .6f, 6.4f, 0x7a4a24, 6.5f, .3f, -38.5f); Box(3, .4f, 5.8f, 0xf4ecd8, 6.5f, .8f, -38.5f);
            Box(3.16f, .3f, 3.4f, 0x7aa5d6, 6.5f, 1.07f, -37.7f); Box(2.2f, .3f, 1.1f, 0xffffff, 6.5f, 1.15f, -40.95f);
            Box(3.6f, 2.2f, .3f, 0x5a3a1c, 6.5f, 1.5f, -41.8f);

            // шкаф «Полка находок»
            Box(.3f, 6.4f, 6.4f, 0x6b4a2f, -8.7f, 3.2f, -36f); Box(1.2f, .2f, 6.4f, 0x6b4a2f, -8.2f, 6.5f, -36f);
            for (int i = 0; i < 6; i++) Box(1.1f, .15f, 6, 0x8a5a34, -8.2f, .8f + i, -36f);
            Box(1.2f, 6.4f, .2f, 0x6b4a2f, -8.2f, 3.2f, -39.1f); Box(1.2f, 6.4f, .2f, 0x6b4a2f, -8.2f, 3.2f, -32.9f);
            Sign("ПОЛКА НАХОДОК", 3.6f, .7f, -8.5f, 7.3f, -36f, "#5a3a1c", "#ffe9b0", 90f);

            // тумба с лампой
            Box(1.8f, 1, 1.8f, 0x9b6a3a, -2, .5f, -39.5f); Sph(.2f, 0xfff0b0, -2, 1.3f, -39.5f, true);

            // свет внутри дома
            il1 = MakeLight(new Vector3(-4.5f, 4.5f, -37f));
            il2 = MakeLight(new Vector3(4.5f, 4.5f, -37f));
        }

        Light MakeLight(Vector3 unityPos)
        {
            var g = new GameObject("HouseLight");
            g.transform.SetParent(root, false);
            g.transform.position = unityPos;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.range = 11f; l.color = Hex(0xffe2b0); l.intensity = 1.5f; l.shadows = LightShadows.None;
            return l;
        }

        void BuildComputer()
        {
            foreach (float px in new float[] { -10.9f, -7.1f })
                foreach (float pz in new float[] { -28.3f, -25.7f })
                    Cyl(.09f, 3, 0x4a3220, px, 1.5f, pz);
            Box(3, 1.2f, 1.6f, 0x6b4a2f, -9, .6f, -27f); Box(1.6f, 1.1f, .2f, 0x6ec6ff, -9, 1.8f, -27.4f);
            Box(4.6f, .2f, 3.8f, 0x2b6cb0, -9, 3.1f, -27f); Box(4.8f, .1f, 4, 0x1d4e89, -9, 2.95f, -27f);
            Sign("КОМПЬЮТЕР", 3.4f, .8f, -9, 2.55f, -25.08f, "#143a5c", "#7fe0ff", 180f);
            Box(1.8f, 1.3f, .15f, 0x222222, -9, 1.8f, -27.5f); Box(.25f, .4f, .25f, 0x333333, -9, 1.1f, -27.5f);
            Sign("МАГАЗИН", 1.4f, .9f, -9, 1.8f, -27.29f, "#0b3d62", "#8fe3ff", 180f);
            Box(1.1f, .08f, .4f, 0x333333, -9, 1.25f, -26.5f); Cyl(.45f, .1f, 0x333333, -9.2f, .7f, -25.8f);
            Box(.9f, .9f, .1f, 0x333333, -9.2f, 1.2f, -25.35f); Cyl(.06f, .7f, 0x222222, -9.2f, .35f, -25.8f);
            Cyl(.05f, .6f, 0x222222, -7.8f, 1.5f, -27f); Sph(.18f, 0xfff0b0, -7.8f, 1.9f, -27f, true);
            Cyl(.25f, .4f, 0xb5651d, -10.4f, 1.4f, -27.4f); Sph(.3f, 0x3a9d4a, -10.4f, 1.8f, -27.4f);
            Cyl(.55f, 1.1f, 0x7a4a24, -12, .55f, -26.5f); Cyl(.57f, .1f, 0x333333, -12, .8f, -26.5f);
        }

        void BuildReceiving()
        {
            foreach (float px in new float[] { 7.1f, 10.9f })
                foreach (float pz in new float[] { -28.4f, -25.6f })
                    Cyl(.09f, 3.2f, 0x4a3220, px, 1.6f, pz);
            Box(3, 1.4f, 2.4f, 0x9b6a3a, 9, .7f, -27f); Box(3.2f, .2f, 2.6f, 0xd1432f, 9, 1.5f, -27f);
            for (int i = 0; i < 8; i++) Box(.5f, .12f, 3.6f, i % 2 == 1 ? 0xd1432f : 0xf4ecd8, 7.15f + i * .5f, 3.25f, -27f, 8.6f);
            Sign("ПРИЁМКА ЗЕМЛИ", 3.8f, .8f, 9, 2.6f, -25.05f, "#7a1b10", "#ffe9b0", 180f);
            Cyl(.5f, .12f, 0x777777, 10.1f, 1.66f, -27.2f); Box(.12f, .3f, .12f, 0x555555, 10.1f, 1.55f, -27.2f);
            for (int i = 0; i < 4; i++)
            {
                var sk = Sph(.5f, 0xd9c28f, 11.6f + (i % 2) * .9f, .4f + (i / 2) * .5f, -27.6f);
                sk.transform.localScale = new Vector3(1f, .8f, .9f);
            }
            Cone(1.2f, 1.5f, 8, 0x6b4a2f, 12.5f, .75f, -29f);
            Cyl(.5f, 1, 0x7a4a24, 6.4f, .5f, -26.5f);
        }

        void BuildYard()
        {
            // почтовый ящик
            Cyl(.08f, 1.4f, 0x5a3a1c, -8.5f, .7f, -24f); Box(.6f, .5f, .9f, 0x2b6cb0, -8.5f, 1.5f, -24f);
            // ограда у дороги
            foreach (float sx in new float[] { -1f, 1f })
            {
                if (Models.Has("fence")) { YardLine(sx * 11.5f, -27f, sx * 19.5f, -27f); continue; }
                Box(8, .12f, .12f, 0xf4ecd8, sx * 15.5f, .9f, -27f); Box(8, .12f, .12f, 0xf4ecd8, sx * 15.5f, .45f, -27f);
                for (int i = 0; i < 5; i++) Box(.15f, 1.1f, .15f, 0xf4ecd8, sx * (11.5f + i * 2f), .55f, -27f);
            }
            // брёвна
            for (int i = 0; i < 4; i++) Cyl(.28f, 2.2f, 0x8a5a34, -12.5f, .28f, -33f + i * .56f, 90f);
            for (int i = 0; i < 3; i++) Cyl(.28f, 2.2f, 0x9a6a40, -12.5f, .8f, -32.7f + i * .56f, 90f);
        }

        void BuildArch()
        {
            float az = CZ - CR - .7f;
            Cyl(.15f, 3.8f, 0x6a4a2f, -2.4f, 1.9f, az); Cyl(.15f, 3.8f, 0x6a4a2f, 2.4f, 1.9f, az);
            Box(5.4f, .26f, .35f, 0x6a4a2f, 0, 3.8f, az);
            Sign("ОЗЕРО МЕЧТЫ", 4.2f, .9f, 0, 3.35f, az + .2f, "#5a3a1c", "#ffe9b0", 0f, true);
            circles.Add(new Vector3(2.4f, az, .45f)); circles.Add(new Vector3(-2.4f, az, .45f));
        }

        // ограда вокруг ямы: столбики и верёвка (без коллизии, в яму надо заходить)
        void BuildFence()
        {
            const int FN = 88;
            float FR = CR + .7f;
            var posts = new List<CombineInstance>(); var caps = new List<CombineInstance>(); var ropes = new List<CombineInstance>();
            var P = new Vector2[FN];
            var skip = new bool[FN];
            for (int i = 0; i < FN; i++)
            {
                float a = i / (float)FN * 6.283f;
                P[i] = new Vector2(-(CX + FR * Mathf.Cos(a)), CZ + FR * Mathf.Sin(a));
                if (Mathf.Abs(P[i].x) < 1f && P[i].y < CZ) { skip[i] = true; continue; }   // под аркой столба нет
                posts.Add(new CombineInstance { mesh = cylM, transform = Matrix4x4.TRS(new Vector3(P[i].x, .65f, P[i].y), Quaternion.identity, new Vector3(.2f, .65f, .2f)) });
                caps.Add(new CombineInstance { mesh = sphM, transform = Matrix4x4.TRS(new Vector3(P[i].x, 1.35f, P[i].y), Quaternion.identity, new Vector3(.28f, .28f, .28f)) });
            }
            for (int i = 0; i < FN; i++)
            {
                if (skip[i] || skip[(i + 1) % FN]) continue;
                Vector2 A = P[i], B = P[(i + 1) % FN];
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = Rope(A, B, j / 3f), q = Rope(A, B, (j + 1) / 3f);
                    Vector3 dir = q - p; float len = dir.magnitude;
                    ropes.Add(new CombineInstance { mesh = cylM, transform = Matrix4x4.TRS((p + q) * .5f, Quaternion.FromToRotation(Vector3.up, dir / len), new Vector3(.07f, len / 2f, .07f)) });
                }
            }
            CombineTo("FencePosts", posts, 0x8a5a34); CombineTo("FenceCaps", caps, 0xb98a5a); CombineTo("FenceRope", ropes, 0xd9c28f);
        }

        static Vector3 Rope(Vector2 A, Vector2 B, float t)
        {
            return new Vector3(A.x + (B.x - A.x) * t, 1.2f - .96f * t * (1f - t), A.y + (B.y - A.y) * t);
        }

        void CombineTo(string name, List<CombineInstance> list, int color)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = name };
            m.CombineMeshes(list.ToArray(), true, true);
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
            if (name.StartsWith("Fence")) fenceObjs.Add(g);
        }

        void BuildTrees()
        {
            Debug.Log("[World] новая версия, модели: tree=" + Models.Has("tree") + " fir=" + Models.Has("fir") + " fence=" + Models.Has("fence") + " rock=" + Models.Has("rock"));
            for (int i = 0; i < 80; i++)
            {
                float x = 0, z = 0; int tries = 0; bool bad;
                do
                {
                    if (i < 18) { float a = R() * 6.283f, r = CR + 8f + R() * 60f; x = CX + r * Mathf.Cos(a); z = CZ + r * Mathf.Sin(a); }
                    else if (i < 30) { x = R() * 240f - 120f; z = CZ + CR + 15f + R() * 60f; }
                    else { x = R() * 330f - 165f; z = R() * 330f - 130f; }      // дальняя территория за ямой и по бокам
                    tries++;
                    bad = (x > -18f && x < 18f && z > -50f && z < -18f)
                       || (i >= 30 && (Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ)) < CR + 14f || (z < -12f && Mathf.Abs(x) < 45f)));
                } while (tries < 30 && bad);
                if (bad) continue;
                float sc = .9f + R() * .7f;
                string tk1 = (i % 2 == 0) ? "tree" : "fir", tk2 = (i % 2 == 0) ? "fir" : "tree";
                GameObject tm = Models.Place(tk1, root, new Vector3(-x, 0f, z), R() * 360f, (tk1 == "tree" ? 9f : 10f) * sc);
                if (tm == null) tm = Models.Place(tk2, root, new Vector3(-x, 0f, z), R() * 360f, (tk2 == "tree" ? 9f : 10f) * sc);
                if (tm != null) { circles.Add(new Vector3(-x, z, .7f * sc)); tm.AddComponent<Sway>(); continue; }
                Mk(cylM, Mat(0x6b4a2f), new Vector3(-x, 1.5f * sc, z), Quaternion.identity, new Vector3(.84f * sc, 1.5f * sc, .84f * sc));
                Mk(ConeMesh(7), Mat(0x2f6b3a), new Vector3(-x, 4.6f * sc, z), Quaternion.identity, new Vector3(2.2f * sc, 4.2f * sc, 2.2f * sc));
                Mk(ConeMesh(7), Mat(0x3a7d44), new Vector3(-x, 6.8f * sc, z), Quaternion.identity, new Vector3(1.6f * sc, 3.4f * sc, 1.6f * sc));
                circles.Add(new Vector3(-x, z, .9f * sc));
            }
        }

        // секция забора из готовой модели с коллизией (ограда у дороги)
        void YardLine(float x0, float z0, float x1, float z1)
        {
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
            float seg = len / n;
            float yaw = Mathf.Atan2(-(z1 - z0), x1 - x0) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n;
                Models.Place("fence", root, new Vector3(Mathf.Lerp(x0, x1, t), 0f, Mathf.Lerp(z0, z1, t)), yaw, 1.3f, seg * 1.02f);
            }
            rects.Add(new Vector4(Mathf.Min(x0, x1) - .15f, Mathf.Max(x0, x1) + .15f, Mathf.Min(z0, z1) - .15f, Mathf.Max(z0, z1) + .15f));
        }

        // камни из готовой модели (если она есть): разбросаны по дальней территории
        void BuildRocks()
        {
            if (!Models.Has("rock")) return;
            for (int i = 0; i < 70; i++)
            {
                float x = R() * 320f - 160f, z = R() * 330f - 125f;
                if (Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ)) < CR + 5f) continue;
                if (z < -12f && Mathf.Abs(x) < 45f) continue;
                float hh = .35f + R() * R() * 1.1f;
                var rg = Models.Place("rock", root, new Vector3(-x, -.05f, z), R() * 360f, hh);   // утоплен в землю на 5 см
                if (rg == null) continue;
                var rr = rg.GetComponentsInChildren<Renderer>();
                if (rr.Length == 0) continue;
                Bounds rb = rr[0].bounds;
                for (int q = 1; q < rr.Length; q++) rb.Encapsulate(rr[q].bounds);
                rockHills.Add(new Vector4(rb.center.x, rb.center.z, Mathf.Max(.3f, .5f * Mathf.Max(rb.size.x, rb.size.z) * .85f), Mathf.Max(0f, rb.max.y) * .9f));
            }
        }

        void BuildMountains()
        {
            const float AS = .9f;
            for (int i = 0; i < 64; i++)
            {
                float a = i / 64f * 6.283f + R() * .08f, r = 235f + (CR - 64f) + R() * 43f, h = 66f + R() * 75f, b = 46f + R() * 22f;
                if (Mathf.Abs(a - AS) < .16f) continue;
                float x = CX + r * Mathf.Cos(a), z = CZ + r * Mathf.Sin(a);
                Mk(sphM, Mat(i % 3 != 0 ? 0x9aa3c8 : 0xb3a5b5), new Vector3(-x, -1f, z), Quaternion.identity, new Vector3(2f * b, 2f * h, 2f * b));
                if (h > 100f)
                    Mk(sphM, Mat(0xf7f4ff), new Vector3(-x, h * .62f - 1f, z), Quaternion.identity, new Vector3(2f * b * .74f, 2f * h * .38f, 2f * b * .74f));
                circles.Add(new Vector3(-x, z, b * .95f));
            }
        }

        // прямоугольные коллизии (как в браузерной версии)
        void BuildColliders()
        {
            float[][] w =
            {
                new[]{-9.2f,-1.5f,-30.8f,-29.6f}, new[]{1.5f,9.2f,-30.8f,-29.6f}, new[]{-9.2f,9.2f,-42.4f,-41.6f},
                new[]{-9.2f,-8.8f,-42.4f,-29.6f}, new[]{8.8f,9.2f,-42.4f,-29.6f}, new[]{4.8f,8.2f,-41.8f,-35.2f},
                new[]{-9f,-7.7f,-39f,-33f}, new[]{-2.9f,-1.1f,-40.4f,-38.6f}, new[]{7.1f,10.9f,-28.6f,-25.4f},
                new[]{11.1f,13f,-28.3f,-26.8f}, new[]{11.2f,13.8f,-30.2f,-27.8f}, new[]{5.8f,7f,-27.1f,-25.9f},
                new[]{-11.3f,-6.7f,-28.7f,-26f}, new[]{-9.9f,-8.5f,-26.3f,-25.2f}, new[]{-12.7f,-11.3f,-27.2f,-25.8f},
                new[]{-13.9f,-11.1f,-33.5f,-30.8f}, new[]{-8.9f,-8.1f,-24.4f,-23.6f}, new[]{11.3f,19.7f,-27.3f,-26.7f},
                new[]{-19.7f,-11.3f,-27.3f,-26.7f},
            };
            foreach (var r in w) WallRect(r[0], r[1], r[2], r[3]);
        }

        // отладка коллизий (клавиша F3): рисует линии, включите Gizmos в окне Game
        public static bool DebugCol;

        static void Ring(float x, float z, float r, Color c)
        {
            for (int i = 0; i < 16; i++)
            {
                float a0 = i / 16f * 6.283f, a1 = (i + 1) / 16f * 6.283f;
                Debug.DrawLine(new Vector3(x + Mathf.Cos(a0) * r, .15f, z + Mathf.Sin(a0) * r), new Vector3(x + Mathf.Cos(a1) * r, .15f, z + Mathf.Sin(a1) * r), c);
                Debug.DrawLine(new Vector3(x + Mathf.Cos(a0) * r, 2.5f, z + Mathf.Sin(a0) * r), new Vector3(x + Mathf.Cos(a1) * r, 2.5f, z + Mathf.Sin(a1) * r), c);
            }
        }

        static void DrawCollision()
        {
            foreach (var r in rects)
            {
                Vector3[] c = { new Vector3(r.x, 0, r.z), new Vector3(r.y, 0, r.z), new Vector3(r.y, 0, r.w), new Vector3(r.x, 0, r.w) };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = c[i], b = c[(i + 1) % 4];
                    Debug.DrawLine(a + Vector3.up * .15f, b + Vector3.up * .15f, Color.green);
                    Debug.DrawLine(a + Vector3.up * 2.5f, b + Vector3.up * 2.5f, Color.green);
                    Debug.DrawLine(a + Vector3.up * .15f, a + Vector3.up * 2.5f, Color.green);
                }
            }
            foreach (var c in circles)
                if (c.z < 20f) Ring(c.x, c.y, c.z, Color.yellow);
        }

        void Update()
        {
            if (DebugCol) DrawCollision();
            // дверь открывается, когда игрок рядом
            if (door != null && player != null)
            {
                float dx = player.position.x, dz = player.position.z + 30f;
                float target = Mathf.Sqrt(dx * dx + dz * dz) < 5f ? -97.4f : 0f;
                doorAng += (target - doorAng) * Mathf.Min(1f, Time.deltaTime * 6f);
                door.localRotation = Quaternion.Euler(0f, doorAng, 0f);
            }
            // лампы в доме ярче ночью
            float k = Mathf.Clamp01(Mathf.Sin(St.tm * 6.283f) * 2f + .35f);
            float inten = (.7f + .9f * (1f - k)) * 2f;
            if (il1 != null) il1.intensity = inten;
            if (il2 != null) il2.intensity = inten;
        }
    }
}
