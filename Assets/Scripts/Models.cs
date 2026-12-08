using System.Collections.Generic;
using UnityEngine;

namespace Ozero
{
    // Подключение готовых моделей. Модель кладётся в Assets/Resources/Models/ с именем из списка ниже,
    // и игра использует её вместо самодельной. Нет файла - всё работает как раньше.
    // Имена: tree, fir, fence, rock, shovel, hero, pet_cat, pet_dog, pet_bar, pet_ham.
    // Если все предметы лежат в одном файле, назовите его pack: игра найдёт внутри части по названиям
    // (tree, fir/spruce/pine, fence, rock/stone).
    public static class Models
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static Transform hold;
        static Dictionary<int, List<Material>> shovelMats;   // материалы лопат из Resources/Shovels по уровню 0..9
        static readonly Dictionary<string, Material> texMats = new Dictionary<string, Material>();

        static readonly Dictionary<string, string[]> alias = new Dictionary<string, string[]>
        {
            { "tree",  new[] { "tree", "дерев" } },
            { "fir",   new[] { "fir", "spruce", "pine", "ель", "елк", "conifer" } },
            { "fence", new[] { "fence", "забор", "picket" } },
            { "rock",  new[] { "rock", "stone", "камен", "камн", "boulder" } },
            { "dog_house", new[] { "dog_house", "01_Dog_House", "doghouse" } },
            { "cat_bed", new[] { "cat_bed", "04_Cat_Bed", "catbed" } },
            { "hamster_wheel", new[] { "hamster_wheel", "03_Hamster_Wheel", "hamsterwheel" } },
            { "snowleopard_den", new[] { "snowleopard_den", "02_SnowLeopard_Den", "snowleopard", "den" } },
        };

        // сброс при каждом запуске игры (если в Unity отключена перезагрузка домена, статические кэши иначе хранят уничтоженные материалы - отсюда розовый цвет)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); texMats.Clear(); hold = null; shovelMats = null; }

        static GameObject Template(string name)
        {
            GameObject t;
            if (cache.TryGetValue(name, out t)) return t;
            t = Resources.Load<GameObject>("Models/" + name);
            if (t == null && alias.ContainsKey(name))
            {
                var pack = Resources.Load<GameObject>("Models/pack");
                if (pack != null)
                {
                    var inst = Object.Instantiate(pack);
                    Transform found = null;
                    foreach (var tr in inst.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr == inst.transform) continue;
                        string n = tr.name.ToLowerInvariant();
                        if (name == "tree" && ContainsAny(n, alias["fir"])) continue;
                        if (ContainsAny(n, alias[name])) { found = tr; break; }
                    }
                    if (found != null)
                    {
                        if (hold == null) { var h = new GameObject("ModelTemplates"); h.SetActive(false); hold = h.transform; }
                        found.SetParent(hold, true);
                        t = found.gameObject;
                    }
                    Object.Destroy(inst);
                }
            }
            cache[name] = t;
            Debug.Log("[Models] " + name + ": " + (t != null ? "найдена (" + t.name + ")" : "не найдена"));
            if (t != null)
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    foreach (var mt in r.sharedMaterials)
                        if (mt != null)
                            Debug.Log("[Models]   " + name + " материал " + mt.name + ", шейдер " + mt.shader.name + ", текстура: "
                                + ((mt.HasProperty("_BaseMap") && mt.GetTexture("_BaseMap") != null) || (mt.HasProperty("_MainTex") && mt.GetTexture("_MainTex") != null)));
            return t;
        }

        static bool ContainsAny(string s, string[] keys)
        {
            foreach (var k in keys) if (s.Contains(k)) return true;
            return false;
        }

        public static bool Has(string name) { return Template(name) != null; }

        // Простая подстановка (лопата, герой, питомцы): модель как есть, без подгонки размера
        public static Transform Try(string name, Transform parent)
        {
            var t = Template(name);
            if (t == null) return null;
            var g = Object.Instantiate(t, parent, false);
            g.name = name; g.SetActive(true);
            Prep(g, name);
            return g.transform;
        }

        // Подставляет модель с автоматической подгонкой размера (лопата, герой, питомцы).
        // size = высота модели (или длина, если byLength); центр по X и Z; основание на нуле (или центр по Y, если centerY).
        // Модель должна смотреть вперёд вдоль +Z; лопата - лезвием вниз.
        public static Transform TryFit(string name, Transform parent, float size, bool byLength = false, bool centerY = false)
        {
            var t = Template(name);
            if (t == null) return null;
            var pivot = new GameObject(name + "_fit").transform;
            pivot.SetParent(parent, false);
            var g = Object.Instantiate(t, pivot, false);
            g.name = name; g.SetActive(true);
            Prep(g, name);
            ApplyShovelMats(g, name);
            FixDogHouseGeometry(g, name);
            g.transform.localPosition = Vector3.zero;
            Bounds b = MeasureIn(pivot, g);
            if (byLength)
            {
                if (b.size.x >= b.size.y && b.size.x >= b.size.z) g.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                else if (b.size.z >= b.size.y && b.size.z >= b.size.x) g.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                b = MeasureIn(pivot, g);
            }
            if (b.size.y < .0001f) { Debug.LogWarning("[Models] " + name + ": у модели нет мешей"); Object.Destroy(pivot.gameObject); return null; }
            pivot.localScale = Vector3.one * (size / b.size.y);
            g.transform.localPosition = new Vector3(-b.center.x, centerY ? -b.center.y : -b.min.y, -b.center.z);
            return pivot;
        }

        // Rebuild dog-house roof and base at runtime. The source OBJ contains
        // crossed diagonal roof beams and overlapping base/porch slabs; merely
        // mirroring those vertices cannot produce a proper gable roof.
        static void FixDogHouseGeometry(GameObject g, string key)
        {
            if (key != "dog_house") return;

            Material roofMat = null;
            Material ridgeMat = null;
            Material baseMat = null;

            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = mf.sharedMesh;
                var renderer = mf.GetComponent<Renderer>();
                if (source == null || renderer == null) continue;

                var mats = renderer.sharedMaterials;
                var mesh = Object.Instantiate(source);
                mesh.name = source.name + "_doghouse_clean";
                bool changed = false;

                for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                {
                    var mat = mats[sub];
                    string matName = mat != null ? mat.name.Replace(" (Instance)", "").ToLowerInvariant() : "";
                    if (matName.Contains("roof2"))
                    {
                        if (roofMat == null) roofMat = mat;
                        mesh.SetTriangles(new int[0], sub, false);
                        changed = true;
                    }
                    else if (matName == "roof")
                    {
                        if (ridgeMat == null) ridgeMat = mat;
                        mesh.SetTriangles(new int[0], sub, false);
                        changed = true;
                    }
                    else if (matName == "wood")
                    {
                        if (baseMat == null) baseMat = mat;
                        mesh.SetTriangles(new int[0], sub, false);
                        changed = true;
                    }
                    else if (matName == "cream")
                    {
                        // The original cream porch intersects the wooden base slab.
                        mesh.SetTriangles(new int[0], sub, false);
                        changed = true;
                    }
                }

                if (changed)
                {
                    mesh.RecalculateBounds();
                    mf.sharedMesh = mesh;
                }
                else Object.Destroy(mesh);
            }

            if (roofMat == null || baseMat == null) return;

            // One continuous base platform: no coplanar/intersecting porch slabs.
            AddDogHouseBox(g.transform, "DogHouse_Base_Clean",
                new Vector3(-0.78f, -0.03f, -0.65f),
                new Vector3( 0.78f,  0.065f, 0.95f), baseMat);

            // Two solid pitched roof panels. Ridge runs along the front/back axis (+/- Z).
            AddDogHouseRoofPanel(g.transform, "DogHouse_Roof_Left", true, roofMat);
            AddDogHouseRoofPanel(g.transform, "DogHouse_Roof_Right", false, roofMat);

            // Ridge cap hides the join between the two roof slopes.
            if (ridgeMat == null) ridgeMat = roofMat;
            AddDogHouseBox(g.transform, "DogHouse_Ridge",
                new Vector3(-0.10f, 1.65f, -0.77f),
                new Vector3( 0.10f, 1.79f,  0.77f), ridgeMat);
        }

        static void AddDogHouseBox(Transform parent, string objectName, Vector3 min, Vector3 max, Material material)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh();
            mesh.name = objectName + "_Mesh";
            mesh.vertices = new Vector3[]
            {
                new Vector3(min.x,min.y,min.z), new Vector3(max.x,min.y,min.z),
                new Vector3(max.x,max.y,min.z), new Vector3(min.x,max.y,min.z),
                new Vector3(min.x,min.y,max.z), new Vector3(max.x,min.y,max.z),
                new Vector3(max.x,max.y,max.z), new Vector3(min.x,max.y,max.z)
            };
            mesh.triangles = new int[]
            {
                0,2,1, 0,3,2, 4,5,6, 4,6,7,
                0,1,5, 0,5,4, 1,2,6, 1,6,5,
                2,3,7, 2,7,6, 3,0,4, 3,4,7
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void AddDogHouseRoofPanel(Transform parent, string objectName, bool left, Material material)
        {
            float eaveX = left ? -0.96f : 0.96f;
            float eaveY = 1.07f;
            float ridgeY = 1.70f;
            float ridgeX = 0f;
            float z0 = -0.77f, z1 = 0.77f;
            float thickness = 0.075f;

            Vector3 a, b, c, d;
            if (left)
            {
                a = new Vector3(eaveX, eaveY, z0);
                b = new Vector3(ridgeX, ridgeY, z0);
                c = new Vector3(ridgeX, ridgeY, z1);
                d = new Vector3(eaveX, eaveY, z1);
            }
            else
            {
                a = new Vector3(ridgeX, ridgeY, z0);
                b = new Vector3(eaveX, eaveY, z0);
                c = new Vector3(eaveX, eaveY, z1);
                d = new Vector3(ridgeX, ridgeY, z1);
            }

            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh();
            mesh.name = objectName + "_Mesh";
            mesh.vertices = new Vector3[]
            {
                a,b,c,d,
                a - Vector3.up * thickness,
                b - Vector3.up * thickness,
                c - Vector3.up * thickness,
                d - Vector3.up * thickness
            };
            mesh.triangles = new int[]
            {
                0,1,2, 0,2,3,
                4,6,5, 4,7,6,
                0,4,5, 0,5,1,
                1,5,6, 1,6,2,
                2,6,7, 2,7,3,
                3,7,4, 3,4,0
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Bounds MeasureIn(Transform space, GameObject g)
        {
            bool any = false; Bounds b = new Bounds();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) Enc(ref b, ref any, space, mf.transform, mf.sharedMesh.bounds);
            foreach (var sk in g.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (sk.sharedMesh != null) Enc(ref b, ref any, space, sk.transform, sk.sharedMesh.bounds);
            return b;
        }

        static void Enc(ref Bounds b, ref bool any, Transform space, Transform t, Bounds mb)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 p = space.InverseTransformPoint(t.TransformPoint(c));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }

        // Ставит модель в мир: подгоняет высоту, ставит основанием на землю, центрирует.
        // width > 0 растягивает длинную сторону под заданную ширину (секция забора).
        public static GameObject Place(string name, Transform parent, Vector3 pos, float yaw, float height, float width = 0f)
        {
            var t = Template(name);
            if (t == null) return null;
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var pivot = new GameObject("fit").transform;
            pivot.SetParent(holder.transform, false);
            var g = Object.Instantiate(t, pivot, false);
            g.SetActive(true);
            Prep(g, name);
            g.transform.localPosition = Vector3.zero;
            if (width > 0f)
            {
                Bounds b0 = Measure(g);
                if (b0.size.z > b0.size.x) g.transform.localRotation = Quaternion.Euler(0, 90f, 0);   // длинная сторона вдоль X
            }
            Bounds b = Measure(g);
            if (b.size.y < .0001f) { Debug.LogWarning("[Models] " + name + ": у модели нет видимых мешей, пропускаю"); Object.Destroy(holder); return null; }
            float s = height / b.size.y;
            pivot.localScale = new Vector3(width > 0f && b.size.x > .0001f ? width / b.size.x : s, s, s);
            g.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            holder.transform.position = pos;
            holder.transform.rotation = Quaternion.Euler(0, yaw, 0);
            return holder;
        }

        // Материалы лопат: папка Resources/Shovels, в названии материала цифра уровня (shovel_3, Shovel 3, Wood_3 ...).
        // Нумерация 0-9 или 1-10 определяется сама. Несколько материалов одного уровня раздаются по частям модели по порядку названий.
        // Если в названиях материалов нет цифр: подбор по ключевым словам (часть названия).
        // Порядок = порядок слотов материалов в модели (обычно сначала лезвие, потом черенок). "Carbon#1" = второй по алфавиту материал с таким словом.
        static readonly string[][] SMAP =
        {
            new[] { "Kids_Bl", "Kids_Y" },        // 0 Детская лопатка
            new[] { "Garden", "Wood" },           // 1 Садовая
            new[] { "Steel_D", "Wood" },          // 2 Штыковая
            new[] { "Steel_L", "Steel_D" },       // 3 Стальная
            new[] { "Reinfor", "Wood" },          // 4 Усиленная
            new[] { "Pro_Gold", "Steel_D" },      // 5 Профессиональная
            new[] { "Titanium", "Steel_D" },      // 6 Титановая
            new[] { "Carbon#0", "Carbon#1" },     // 7 Карбоновая
            new[] { "Diamond", "Steel_L" },       // 8 Алмазная
            new[] { "Plasma", "Carbon#0" },       // 9 Плазменная
        };

        static Material FindByKey(Material[] all, string key)
        {
            int n = 0; string k = key;
            int h = key.IndexOf('#');
            if (h >= 0) { k = key.Substring(0, h); int.TryParse(key.Substring(h + 1), out n); }
            var hit = new List<Material>();
            foreach (var mt in all) if (mt.name.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) hit.Add(mt);
            if (hit.Count == 0) return null;
            hit.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return hit[Mathf.Min(n, hit.Count - 1)];
        }

        static void LoadShovelMats()
        {
            shovelMats = new Dictionary<int, List<Material>>();
            var all = Resources.LoadAll<Material>("Shovels");
            if (all.Length == 0) return;
            var parsed = new List<KeyValuePair<int, Material>>();
            int max = -1;
            foreach (var mt in all)
            {
                var rx = System.Text.RegularExpressions.Regex.Match(mt.name, @"\d+");
                if (!rx.Success) continue;
                int n = int.Parse(rx.Value);
                parsed.Add(new KeyValuePair<int, Material>(n, mt));
                if (n > max) max = n;
            }
            if (parsed.Count == 0)
            {
                for (int lvl = 0; lvl < SMAP.Length; lvl++)
                {
                    var L = new List<Material>();
                    foreach (var key in SMAP[lvl]) { var f = FindByKey(all, key); if (f != null) L.Add(f); }
                    if (L.Count > 0) shovelMats[lvl] = L;
                }
                if (shovelMats.Count > 0) return;
            }
            int shift = max >= 10 ? 1 : 0;
            foreach (var kv in parsed)
            {
                int lvl = kv.Key - shift;
                if (lvl < 0 || lvl > 9) continue;
                if (!shovelMats.ContainsKey(lvl)) shovelMats[lvl] = new List<Material>();
                shovelMats[lvl].Add(kv.Value);
            }
            foreach (var l in shovelMats.Values) l.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (parsed.Count == 0 && all.Length == 10)
            {
                var sorted = new List<Material>(all);
                sorted.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                for (int i = 0; i < 10; i++) shovelMats[i] = new List<Material> { sorted[i] };
            }
        }

        static void ApplyShovelMats(GameObject g, string name)
        {
            if (!name.StartsWith("shovel_")) return;
            int lvl;
            if (!int.TryParse(name.Substring(7), out lvl)) return;
            if (shovelMats == null) LoadShovelMats();
            List<Material> L;
            if (!shovelMats.TryGetValue(lvl, out L) || L.Count == 0) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                var slotNames = new List<string>();
                foreach (var sm in ms) slotNames.Add(sm != null ? sm.name : "null");
                Debug.Log("[Models] " + name + " слоты материалов (" + r.name + "): " + string.Join(", ", slotNames));
                for (int i = 0; i < ms.Length; i++)
                {
                    string sn = ms[i] != null ? ms[i].name.Replace(" (Instance)", "") : "";
                    Material pick = null;
                    foreach (var cand in L) if (sn.Length > 0 && string.Equals(cand.name, sn, System.StringComparison.OrdinalIgnoreCase)) { pick = cand; break; }
                    if (pick == null) pick = L[Mathf.Min(i, L.Count - 1)];
                    ms[i] = ToUrp(pick, lit);
                }
                r.sharedMaterials = ms;
            }
            Debug.Log("[Models] " + name + ": материалы из Shovels: " + L.Count);
        }

        static Material ToUrp(Material m, Shader lit)
        {
            if (lit == null || m == null) return m;
            string sn = m.shader != null ? m.shader.name : "";
            if (sn.StartsWith("Universal Render Pipeline") || sn.StartsWith("Shader Graphs/")) return m;
            var n = new Material(lit); n.name = m.name;
            n.SetColor("_BaseColor", m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
            if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) n.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
            n.SetFloat("_Smoothness", .3f);
            return n;
        }

        // Цвета из .mtl: Unity не загружает .mtl из Resources, поэтому файл надо переименовать в имя.mtl.txt
        static Dictionary<string, Color> Mtl(string key)
        {
            // Unity imports .mtl as a model-material file, not a TextAsset.
            // Keep the readable palette beside the model as .mtl.txt.
            var ta = Resources.Load<TextAsset>("Models/" + key + ".mtl");
            if (ta == null) ta = Resources.Load<TextAsset>("Models/" + key + ".mtl.txt");
            if (ta == null) return null;
            var d = new Dictionary<string, Color>();
            string cur = null;
            foreach (var raw in ta.text.Split('\n'))
            {
                string ln = raw.Trim();
                if (ln.StartsWith("newmtl ")) cur = ln.Substring(7).Trim();
                else if (cur != null && ln.StartsWith("Kd "))
                {
                    var p = ln.Substring(3).Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                    float r, g, b;
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    if (p.Length >= 3 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, ci, out r)
                        && float.TryParse(p[1], System.Globalization.NumberStyles.Float, ci, out g)
                        && float.TryParse(p[2], System.Globalization.NumberStyles.Float, ci, out b))
                        d[cur] = new Color(r, g, b, 1f);
                }
            }
            return d;
        }

        static Bounds Measure(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        // Текстура-палитра: положите её в Resources/Models с именем tex_tree, tex_fence или tex_rock
        static void Prep(GameObject g, string key)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return;
            string tk = key == "fir" ? "tree" : key;
            var ext = Resources.Load<Texture>("Models/tex_" + tk);
            if (ext == null && tk.StartsWith("shovel_")) ext = Resources.Load<Texture>("Models/tex_shovel");   // общая текстура для всех лопат
            if (ext != null)
            {
                Material em;
                if (!texMats.TryGetValue(tk, out em) || em == null)
                {
                    em = new Material(lit); em.name = "tex_" + tk;
                    em.SetTexture("_BaseMap", ext);
                    em.SetColor("_BaseColor", Color.white);
                    em.SetFloat("_Smoothness", .05f);
                    texMats[tk] = em;
                }
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < arr.Length; i++) arr[i] = em;
                    r.sharedMaterials = arr;
                }
                return;
            }
            var mtl = Mtl(key);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m == null) continue;
                    Color kd;
                    if (mtl != null && mtl.TryGetValue(m.name.Replace(" (Instance)", ""), out kd))
                    {
                        var km = new Material(lit); km.name = m.name;
                        km.SetColor("_BaseColor", kd);
                        km.SetFloat("_Smoothness", .3f);
                        ms[i] = km; ch = true;
                        continue;
                    }
                    string sn = m.shader != null ? m.shader.name : "";
                    if (sn.StartsWith("Universal Render Pipeline") || sn.StartsWith("Shader Graphs/")) continue;
                    var n = new Material(lit); n.name = m.name;
                    n.SetColor("_BaseColor", m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                    if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) n.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                    n.SetFloat("_Smoothness", .1f);
                    ms[i] = n; ch = true;
                }
                if (ch) r.sharedMaterials = ms;
            }
            // OBJ-модели домиков содержат плоскости с непоследовательным winding.
            // Делаем их двусторонними, чтобы стенки не исчезали при смене угла камеры.
            if (key == "dog_house" || key == "cat_bed" || key == "hamster_wheel" || key == "snowleopard_den")
            {
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            }
        }
    }
}
