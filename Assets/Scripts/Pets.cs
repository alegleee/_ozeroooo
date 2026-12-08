using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Питомцы: кот, собака, хомяк, снежный барс. Домики, кормление, на руки (E), гладить (F), имена.
    // Модели пока простые, из примитивов (потом заменим красивыми).
    public class Pets : MonoBehaviour
    {
        public static Pets I;
        public TerrainWorld world;
        public Camera cam;

        class P
        {
            public string k;
            public GameObject g;
            public Transform paw;
            public float x, z, tx, tz, w, a, sp, pt2;
            public bool home, idle, boat;
        }

        readonly Dictionary<string, P> ps = new Dictionary<string, P>();
        readonly Dictionary<string, GameObject> houses = new Dictionary<string, GameObject>();
        // положения домиков (в координатах Unity, X зеркален браузерной версии)
        static readonly Dictionary<string, Vector2> HP = new Dictionary<string, Vector2>
        {
            {"cat", new Vector2(5.3f, -38.3f)}, {"dog", new Vector2(-13.5f, -33.9f)},
            {"ham", new Vector2(5f, -32.3f)}, {"bar", new Vector2(-18.5f, -33f)},
        };

        string carry;
        Transform wheel;
        float wheelAng, hmT, dogT, beamT;
        Vector3 beamPos;
        GameObject beam;
        Shader lit, unlit;
        Mesh cube, cylM, sphM;
        readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();

        public bool Carrying { get { return carry != null; } }

        // ---------- помощники ----------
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

        Material Dark(int hex)
        {
            var m = new Material(unlit);
            m.SetColor("_BaseColor", Hex(hex));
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

        // ---------- сборка ----------
        public void Init(TerrainWorld w, Camera c)
        {
            I = this; world = w; cam = c;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);

            foreach (var d in PETS)
            {
                var p = new P { k = d.k, x = Random.value * 8f - 4f, z = -26f, sp = d.k == "dog" ? 1.2f : d.k == "cat" ? .9f : d.k == "bar" ? 1f : .5f };
                p.tx = p.x; p.tz = p.z;
                p.g = BuildPet(d.k, out p.paw);
                p.g.SetActive(false);
                ps[d.k] = p;
            }
            BuildHouses();

            beam = new GameObject("SniffBeam");
            beam.transform.SetParent(transform, false);
            beam.AddComponent<MeshFilter>().sharedMesh = cylM;
            beam.AddComponent<MeshRenderer>().sharedMaterial = Dark(0x9be7ff);
            beam.transform.localScale = new Vector3(.3f, 3f, .3f);
            beam.SetActive(false);
        }

        GameObject BuildPet(string k, out Transform paw)
        {
            paw = null;
            var g = new GameObject("Pet_" + k);
            g.transform.SetParent(transform, false);
            Transform t = g.transform;
            if (Models.TryFit("pet_" + k, t, k == "dog" ? .85f : k == "cat" ? .75f : k == "bar" ? 1f : .3f) != null) return g;
            GameObject b(float w, float h, float d, int c, float x, float y, float z, float rx = 0f)
            { return Part(t, cube, Mat(c), new Vector3(x, y, z), new Vector3(w, h, d), new Vector3(rx, 0, 0)); }
            GameObject sp2(float r, int c, float x, float y, float z, float sx = 1f, float sy = 1f, float sz = 1f)
            { return Part(t, sphM, Mat(c), new Vector3(x, y, z), new Vector3(2f * r * sx, 2f * r * sy, 2f * r * sz), Vector3.zero); }

            if (k == "cat")
            {
                b(.28f, .26f, .62f, 0xd9893b, 0, .38f, 0); sp2(.17f, 0xd9893b, 0, .52f, .4f);
                b(.06f, .1f, .04f, 0xd9893b, -.09f, .7f, .4f); b(.06f, .1f, .04f, 0xd9893b, .09f, .7f, .4f);
                b(.05f, .05f, .5f, 0xd9893b, 0, .5f, -.5f, -28.6f);
                foreach (float x in new float[] { -.09f, .09f }) foreach (float z in new float[] { -.2f, .22f }) b(.07f, .25f, .07f, 0xc77b30, x, .13f, z);
                b(.03f, .03f, .02f, 0x222222, -.06f, .55f, .55f); b(.03f, .03f, .02f, 0x222222, .06f, .55f, .55f);
            }
            else if (k == "dog")
            {
                b(.36f, .34f, .8f, 0x8a5a34, 0, .5f, 0); b(.28f, .26f, .32f, 0x8a5a34, 0, .72f, .5f); b(.14f, .1f, .1f, 0x333333, 0, .7f, .7f);
                b(.08f, .2f, .1f, 0x5a3a1c, -.17f, .72f, .45f); b(.08f, .2f, .1f, 0x5a3a1c, .17f, .72f, .45f);
                b(.06f, .06f, .4f, 0x8a5a34, 0, .65f, -.55f, -40f);
                foreach (float x in new float[] { -.12f, .12f }) foreach (float z in new float[] { -.28f, .28f }) b(.09f, .34f, .09f, 0x7a4a24, x, .17f, z);
            }
            else if (k == "bar")
            {
                b(.42f, .4f, .95f, 0xeeeef2, 0, .5f, 0); sp2(.24f, 0xeeeef2, 0, .72f, .55f, 1f, .9f, .95f);
                b(.07f, .1f, .04f, 0xcfcfd6, -.13f, .95f, .5f); b(.07f, .1f, .04f, 0xcfcfd6, .13f, .95f, .5f);
                sp2(.04f, 0x1a1a1a, -.09f, .76f, .76f); sp2(.04f, 0x1a1a1a, .09f, .76f, .76f); sp2(.035f, 0x2a2a2a, 0, .68f, .8f);
                b(.12f, .12f, 1f, 0xe2e2e8, 0, .55f, -.95f, 14.3f);
                foreach (float z in new float[] { -.7f, -.9f, -1.1f }) b(.13f, .13f, .05f, 0x2a2a2a, 0, .6f + (-z - .7f) * .1f, z - .05f);
                foreach (float x in new float[] { -.12f, .12f }) b(.11f, .34f, .11f, 0xe4e4ea, x, .17f, -.3f);
                b(.11f, .34f, .11f, 0xe4e4ea, -.12f, .17f, .3f);
                var pw = new GameObject("paw").transform;                    // поднятая лапа (машет, когда на руках)
                pw.SetParent(t, false); pw.localPosition = new Vector3(.12f, .5f, .38f);
                Part(pw, cube, Mat(0xe4e4ea), new Vector3(0, -.17f, 0), new Vector3(.11f, .36f, .11f), Vector3.zero);
                Part(pw, sphM, Mat(0xf4f4f8), new Vector3(0, -.36f, 0), new Vector3(.18f, .18f, .18f), Vector3.zero);
                paw = pw;
                var rnd = new System.Random(5);
                for (int i = 0; i < 9; i++) sp2(.045f, 0x2a2a2e, ((float)rnd.NextDouble() - .5f) * .38f, .52f + (float)rnd.NextDouble() * .2f, ((float)rnd.NextDouble() - .5f) * .8f, 1.4f, .5f, 1f);
            }
            else
            {
                sp2(.15f, 0xe6c08a, 0, .15f, 0, 1f, .85f, 1.25f); sp2(.09f, 0xe6c08a, 0, .18f, .2f);
                sp2(.04f, 0xf3a6a6, -.06f, .27f, .18f); sp2(.04f, 0xf3a6a6, .06f, .27f, .18f);
                sp2(.015f, 0x222222, -.04f, .2f, .28f); sp2(.015f, 0x222222, .04f, .2f, .28f);
            }
            return g;
        }

        void BuildHouses()
        {
            // Новые модели домиков/лежанок/колеса. Если модель не импортировалась,
            // оставляем старый процедурный вариант как безопасный fallback.
            var dog = new GameObject("House_dog"); dog.transform.SetParent(transform, false);
            dog.transform.position = new Vector3(-13.5f, 0, -34.5f);
            if (Models.TryFit("dog_house", dog.transform, 1.95f) == null)
            {
                Part(dog.transform, cube, Mat(0xb5651d), new Vector3(0, .55f, 0), new Vector3(1.8f, 1.1f, 1.8f), Vector3.zero);
                Part(dog.transform, ConeMesh(4), Mat(0x8a3b2e), new Vector3(0, 1.55f, 0), new Vector3(1.5f, .9f, 1.5f), new Vector3(0, 45f, 0));
                Part(dog.transform, cube, Dark(0x1c120a), new Vector3(0, .45f, .91f), new Vector3(.7f, .8f, .06f), Vector3.zero);
                Part(dog.transform, cube, Mat(0xd9b88f), new Vector3(-.2f, .06f, 1.35f), new Vector3(.5f, .12f, .3f), Vector3.zero);
            }
            houses["dog"] = dog;

            var cat = new GameObject("House_cat"); cat.transform.SetParent(transform, false);
            cat.transform.position = new Vector3(5.3f, 0, -38.3f);
            if (Models.TryFit("cat_bed", cat.transform, .62f) == null)
            {
                Part(cat.transform, cylM, Mat(0xe8a0b4), new Vector3(0, .15f, 0), new Vector3(1.3f, .15f, 1.3f), Vector3.zero);
                Part(cat.transform, cylM, Mat(0xf6d1dc), new Vector3(0, .3f, 0), new Vector3(.92f, .04f, .92f), Vector3.zero);
                Part(cat.transform, sphM, Mat(0x6ec6ff), new Vector3(-.8f, .07f, .3f), new Vector3(.43f, .17f, .17f), Vector3.zero);
            }
            houses["cat"] = cat;

            var ham = new GameObject("House_ham"); ham.transform.SetParent(transform, false);
            ham.transform.position = new Vector3(5f, 0, -32.3f);
            var hamModel = Models.TryFit("hamster_wheel", ham.transform, 1.30f);
            if (hamModel != null)
            {
                wheel = hamModel;
                wheel.localPosition = new Vector3(0f, .02f, 0f);
            }
            else
            {
                wheel = new GameObject("wheel").transform;
                wheel.SetParent(ham.transform, false); wheel.localPosition = new Vector3(0, .58f, 0);
                foreach (float z in new float[] { -.24f, .24f })
                    for (int i = 0; i < 3; i++)
                        Part(wheel, cube, Mat(0xb8c4cc), new Vector3(0, 0, z), new Vector3(1f, .025f, .025f), new Vector3(0, 0, i * 60f));
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * 6.283f;
                    Part(wheel, cylM, Mat(0xb8c4cc), new Vector3(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f, 0), new Vector3(.036f, .24f, .036f), new Vector3(90f, 0, 0));
                }
                Part(ham.transform, cube, Mat(0x6b4a2f), new Vector3(0, .03f, 0), new Vector3(1.1f, .05f, .5f), Vector3.zero);
                Part(ham.transform, cube, Mat(0x6b4a2f), new Vector3(-.45f, .3f, 0), new Vector3(.05f, .55f, .05f), Vector3.zero);
                Part(ham.transform, cube, Mat(0x6b4a2f), new Vector3(.45f, .3f, 0), new Vector3(.05f, .55f, .05f), Vector3.zero);
            }
            houses["ham"] = ham;

            var bar = new GameObject("House_bar"); bar.transform.SetParent(transform, false);
            bar.transform.position = new Vector3(-18.5f, 0, -34.5f);
            if (Models.TryFit("snowleopard_den", bar.transform, 1.75f) == null)
            {
                var rnd = new System.Random(11);
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * 6.283f + .3f;
                    if (Mathf.Abs(Mathf.Sin(a * .5f - .4f)) < .12f && i == 0) continue;
                    float r = 2.1f + (float)rnd.NextDouble() * .5f, s = 1.1f + (float)rnd.NextDouble() * .9f;
                    Part(bar.transform, sphM, Mat(i % 2 == 0 ? 0x8a8f99 : 0x9aa0aa), new Vector3(Mathf.Cos(a) * r, s * .35f, Mathf.Sin(a) * r), new Vector3(s * 1.6f, s * .9f, s * 1.5f), new Vector3(0, i * 40f, 0));
                }
                Part(bar.transform, sphM, Mat(0xf2f6fb), new Vector3(0, .12f, 0), new Vector3(3.6f, .25f, 3.2f), Vector3.zero);
                Part(bar.transform, cube, Dark(0x140c06), new Vector3(0, .6f, 1.9f), new Vector3(1.2f, 1f, .05f), Vector3.zero);
            }
            houses["bar"] = bar;
            foreach (var h in houses.Values) h.SetActive(false);
        }

        // финал: питомцы едут на лодке
        public void AttachBoat(Transform boat)
        {
            ForceDrop();
            foreach (var d in PETS)
            {
                var pd = St.Pet(d.k);
                if (!pd.own) continue;
                var p = ps[d.k];
                float bx = d.k == "cat" ? .3f : d.k == "dog" ? -.3f : 0f, bz = d.k == "cat" ? .55f : d.k == "dog" ? .5f : d.k == "ham" ? -.85f : .8f;
                float sc = d.k == "cat" ? .7f : d.k == "ham" ? 1f : .5f;
                p.boat = true; p.home = false;
                p.g.SetActive(true);
                var t = p.g.transform;
                t.SetParent(boat, false);
                t.localPosition = new Vector3(bx, .17f, bz); t.localRotation = Quaternion.identity; t.localScale = Vector3.one * sc;
            }
        }

        public void ReleaseBoat()
        {
            foreach (var p in ps.Values)
            {
                if (!p.boat) continue;
                p.boat = false; p.home = false;
                p.g.transform.SetParent(transform, false);
                p.g.transform.localScale = Vector3.one;
                p.x = Random.value * 8f - 4f; p.z = -26f; p.tx = p.x; p.tz = p.z;
            }
        }

        // ---------- логика ----------
        bool CanPutAt(string k, Vector3 pp)
        {
            if (!St.House(k)) return false;
            Vector2 h = HP[k];
            float dx = pp.x - h.x, dz = pp.z - h.y;
            return dx * dx + dz * dz < 3.8f * 3.8f;
        }

        public bool CanPut(Vector3 pp) { return carry != null && CanPutAt(carry, pp); }

        public string NearPet(Vector3 pp, Vector3 fwd)
        {
            string best = null; float bd = 2.4f;
            foreach (var kv in ps)
            {
                var p = kv.Value;
                if (!St.Pet(p.k).own || p.k == carry) continue;
                Vector3 pos = p.g.transform.position;
                float dx = pos.x - pp.x, dz = pos.z - pp.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < .001f) d = .001f;
                float fw = (fwd.x * dx + fwd.z * dz) / d;
                if (d < bd && (d < .9f || fw > .5f)) { bd = d; best = p.k; }
            }
            return best;
        }

        public string Hint(Vector3 pp, Vector3 fwd)
        {
            if (carry != null)
                return CanPut(pp) ? "E — посадить в домик · F — погладить" : "E — отпустить · F — погладить";
            var k = NearPet(pp, fwd);
            return k != null ? "E — взять на руки: " + St.PetName(k) : null;
        }

        void Hold(P p)
        {
            var t = p.g.transform;
            bool dg = p.k == "dog" || p.k == "bar";
            if (PlayerController.Third && PlayerController.AvatarT != null)
            {
                t.SetParent(PlayerController.AvatarT, false);
                t.localPosition = new Vector3(0f, 1.1f, .5f);
                t.localRotation = Quaternion.Euler(0, p.k == "bar" ? 180f : 0f, 0);
            }
            else
            {
                t.SetParent(cam.transform, false);
                t.localPosition = new Vector3(-.95f, -.8f, 1.5f);
                t.localRotation = Quaternion.Euler(0, p.k == "bar" ? 160f : 45f, 0);
            }
            t.localScale = Vector3.one * (dg ? .5f : .65f);
        }

        public void Take(string k)
        {
            var p = ps[k];
            carry = k; p.home = false;
            Sfx.Voice(k);
            Hold(p);
        }

        // сменился вид (V): перевешиваем питомца на руках
        public void Rehold() { if (carry != null) Hold(ps[carry]); }

        public void Drop(Vector3 pp, Vector3 fwd)
        {
            if (carry == null) return;
            var p = ps[carry];
            var t = p.g.transform;
            t.SetParent(transform, false);
            t.localScale = Vector3.one;
            p.home = false;
            p.x = pp.x + fwd.x * 1.4f; p.z = pp.z + fwd.z * 1.4f;
            p.tx = p.x; p.tz = p.z; p.idle = false; p.w = 0f;
            t.rotation = Quaternion.Euler(0, Random.value * 360f, 0);
            t.position = new Vector3(p.x, world.HAt(p.x, p.z), p.z);
            carry = null;
        }

        public void ForceDrop()
        {
            if (carry == null) return;
            Vector3 pp = cam != null ? cam.transform.position : Vector3.zero;
            Drop(pp, cam != null ? cam.transform.forward : Vector3.forward);
        }

        public void Put()
        {
            if (carry == null) return;
            var k = carry; var p = ps[k]; var t = p.g.transform;
            t.SetParent(transform, false);
            p.home = true; p.a = 0f;
            Vector2 h = HP[k];
            p.x = h.x; p.z = h.y; p.tx = p.x; p.tz = p.z;
            t.rotation = Quaternion.Euler(0, k == "cat" ? -45.8f : k == "ham" ? -90f : 0f, 0);
            t.position = new Vector3(h.x, k == "cat" ? .34f : k == "ham" ? .18f : 0f, h.y);
            t.localScale = k == "ham" ? Vector3.one : new Vector3(.65f, .6f, .65f);
            carry = null;
        }

        public void Stroke()
        {
            if (carry == null) return;
            var p = ps[carry];
            string what = carry == "dog" ? " виляет хвостом" : carry == "ham" ? " пищит от радости" : " довольно мурлычет";
            St.Say(St.PetName(carry) + what, 2f);
            Sfx.Voice(carry);
            if (Time.time - p.pt2 > 20f) { p.pt2 = Time.time; St.xp += 2f; }
        }

        public static void Buy(string k)
        {
            var p = St.Pet(k);
            p.own = true; p.house = true; p.since = St.day; p.need = false; p.fed = true;
            SaveSys.Save();
        }

        public static void BuyAll() { foreach (var d in PETS) if (!St.Pet(d.k).own) Buy(d.k); }

        // новый день: сытые остаются, голодные уходят
        public static void NewDay()
        {
            var lost = new List<string>(); var need = new List<string>();
            foreach (var d in PETS)
            {
                var p = St.Pet(d.k);
                if (!p.own) continue;
                if (p.need && !p.fed)
                {
                    lost.Add(d.n + " " + d.v);
                    p.own = false;
                    if (I != null && I.carry == d.k) I.ForceDrop();
                }
                else
                {
                    p.need = St.day > p.since; p.fed = false;
                    if (p.need) need.Add(d.n.ToLower());
                }
            }
            if (lost.Count > 0) St.Say(string.Join(", ", lost.ToArray()) + " :(", 7f);
            else if (need.Count > 0) St.Say("Нужно покормить: " + string.Join(", ", need.ToArray()), 7f);
        }

        // команда: name кот Мурзик
        public static string NameCmd(string raw)
        {
            var parts = raw.Trim().Split(new[] { ' ' }, 3, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) return "Формат: name кот Мурзик (питомец должен быть у вас)";
            string w = parts[1].ToLowerInvariant(), k = null;
            if (w == "кот" || w == "кошка" || w == "cat") k = "cat";
            else if (w == "собака" || w == "пёс" || w == "пес" || w == "dog") k = "dog";
            else if (w == "хомяк" || w == "ham") k = "ham";
            else if (w == "барс" || w == "bar") k = "bar";
            if (k == null) return "Питомцы: кот, собака, хомяк, барс";
            var p = St.Pet(k);
            if (!p.own) return "Этого питомца у вас нет";
            string nm = parts[2].Trim();
            if (nm.Length > 16) nm = nm.Substring(0, 16);
            p.name = nm;
            SaveSys.Save();
            return "Питомца зовут " + nm;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (St.shop || St.con) dt = 0f;

            foreach (var kv in ps)
            {
                var p = kv.Value; var pd = St.Pet(p.k);
                if (p.g.activeSelf != pd.own)
                {
                    if (!pd.own && carry == p.k) ForceDrop();
                    p.g.SetActive(pd.own);
                    if (!pd.own) { p.home = false; p.g.transform.localScale = Vector3.one; }
                }
                GameObject h;
                if (houses.TryGetValue(p.k, out h) && h.activeSelf != pd.house) h.SetActive(pd.house);
                if (!pd.own) continue;
                if (p.boat) continue;

                if (carry == p.k)
                {
                    if (p.paw != null) p.paw.localRotation = Quaternion.Euler((-1.3f + Mathf.Sin(Time.time * 4f) * .12f) * Mathf.Rad2Deg, 0, 0);
                    continue;
                }
                p.a += dt;
                if (p.paw != null) p.paw.localRotation = Quaternion.identity;

                if (p.home)
                {
                    Vector2 hp = HP[p.k];
                    if (p.k == "ham")
                    {
                        wheelAng += dt * 7f * Mathf.Rad2Deg;
                        if (wheel != null) wheel.localRotation = Quaternion.Euler(0, 0, -wheelAng);
                        p.g.transform.position = new Vector3(hp.x, .18f + Mathf.Abs(Mathf.Sin(p.a * 14f)) * .05f, hp.y);
                        p.g.transform.rotation = Quaternion.Euler(0, -90f + Mathf.Sin(p.a * 14f) * 4.6f, 0);
                    }
                    else p.g.transform.localScale = new Vector3(.65f, .6f * (.97f + .03f * Mathf.Sin(p.a * 2f)), .65f);
                    continue;
                }

                // бродит по двору перед домом
                p.w -= dt;
                float dx = p.tx - p.x, dz = p.tz - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < .2f)
                {
                    if (!p.idle) { p.idle = true; p.w = 1f + Random.value * 3f; }
                    else if (p.w <= 0f) { p.tx = Random.value * 12f - 6f; p.tz = -28.6f + Random.value * 6f; p.idle = false; }
                }
                else
                {
                    p.x += dx / d * p.sp * dt; p.z += dz / d * p.sp * dt;
                    float tyaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    p.g.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(p.g.transform.eulerAngles.y, tyaw, Mathf.Min(1f, dt * 6f)), 0);
                }
                p.g.transform.position = new Vector3(p.x, world.HAt(p.x, p.z) + (d > .2f ? Mathf.Abs(Mathf.Sin(p.a * 8f)) * .04f : 0f), p.z);
            }

            // способности
            if (St.Pet("ham").own) { hmT += dt; if (hmT > 70f) { hmT = 0f; St.money += 10f; Sfx.Play("coin"); St.Say("Хомяк нашёл монетку: " + Fm(10), 3f); } }
            if (St.Pet("dog").own)
            {
                dogT += dt;
                Vector3 gp;
                if (dogT > 25f)
                {
                    dogT = 0f;
                    if (Gems.I != null && Gems.I.NearestHidden(cam.transform.position, out gp))
                    { beamPos = gp; beamT = 6f; St.Say("Собака что-то учуяла: ищите столб света", 4f); }
                }
            }
            if (beamT > 0f)
            {
                beamT -= dt;
                beam.SetActive(true);
                beam.transform.position = new Vector3(beamPos.x, world.HAt(beamPos.x, beamPos.z) + 1.5f, beamPos.z);
            }
            else if (beam.activeSelf) beam.SetActive(false);
        }
    }
}
