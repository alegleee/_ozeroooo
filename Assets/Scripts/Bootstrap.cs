using UnityEngine;

namespace Ozero
{
    // Запускается сам при нажатии Play, ничего вручную в сцене расставлять не нужно
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindFirstObjectByType<PlayerController>() != null) return;
            Settings.Load();
            St.Reset();
            Quests.Reset();

            // камера
            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = .1f; cam.farClipPlane = 1500f; cam.fieldOfView = Settings.Fov;

            // свет (солнце управляется днём и ночью)
            var light = Object.FindFirstObjectByType<Light>();
            if (light == null)
            {
                var lg = new GameObject("Sun");
                light = lg.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            RenderSettings.sun = light;
            var dn = new GameObject("DayNight").AddComponent<DayNight>();
            dn.sun = light;

            // земля с ямой
            var shader = Resources.Load<Shader>("OzeroTerrain");
            if (shader == null) shader = Shader.Find("Ozero/Terrain");
            var mat = new Material(shader);
            var gtex = MakeTexture();
            mat.mainTexture = gtex;
            var tg = new GameObject("Terrain");
            var world = tg.AddComponent<TerrainWorld>();
            world.Build(mat);

            // большой пол за пределами карты (тот же шейдер/текстура)
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var green = new Color(.46f, .7f, .42f);
            Box("GroundFar", new Vector3(0, -.02f, 0), new Vector3(600, .04f, 600), green, lit, gtex);

            // мир, декор, рыбалка, питомцы и т.д.
            var root = new GameObject("GameRoot");
            var wd = root.AddComponent<World>();
            World.TW = world;
            wd.Build();

            var decor = root.AddComponent<Decor>();
            decor.world = world;
            decor.Build();

            var fish = root.AddComponent<Fishing>();
            fish.world = world;

            var gems = root.AddComponent<Gems>();
            gems.world = world;

            var machines = root.AddComponent<Machines>();
            machines.world = world;

            var pets = root.AddComponent<Pets>();
            pets.Init(world, cam);

            var weather = root.AddComponent<Weather>();
            var finale = root.AddComponent<Finale>();
            var menu = root.AddComponent<MenuUI>();
            root.AddComponent<ConsoleUI>();
            root.AddComponent<Shop>();
            root.AddComponent<Sfx>();
            root.AddComponent<Fx>().world = world;

            var pg = new GameObject("Player");
            pg.transform.position = new Vector3(0, 1.6f, -22f);
            var pc = pg.AddComponent<PlayerController>();
            pc.world = world;
            pc.cam = cam;
            wd.player = pg.transform;
            gems.player = pg.transform;
            finale.pc = pc; finale.player = pg.transform;
            menu.pc = pc;
            weather.Apply(false);
            if (St.ph == "fish") finale.EnterFish(true);
            MenuUI.Open(true);                      // главное меню при запуске
        }

        static void Box(string name, Vector3 pos, Vector3 size, Color c, Shader sh, Texture2D tex = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = size;
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            if (tex != null) { m.mainTexture = tex; m.mainTextureScale = new Vector2(size.x / 6f, size.z / 6f); }
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        // процедурная текстура травы: цветные пятна, «былинки», мелкий шум
        static Texture2D MakeTexture()
        {
            const int S = 256;
            var px = new Color32[S * S];
            // несколько октав value-noise без тяжёлых аллокаций
            float N2(float x, float y)
            {
                float n = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
                return n - Mathf.Floor(n);
            }
            float SmoothN(float x, float y)
            {
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = x - x0, fy = y - y0;
                fx = fx * fx * (3f - 2f * fx);
                fy = fy * fy * (3f - 2f * fy);
                float a = N2(x0, y0), b = N2(x0 + 1, y0), c = N2(x0, y0 + 1), d = N2(x0 + 1, y0 + 1);
                return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
            }
            float Fbm(float x, float y)
            {
                float v = 0f, a = .5f;
                for (int o = 0; o < 4; o++)
                {
                    v += SmoothN(x, y) * a;
                    x *= 2.03f; y *= 2.03f; a *= .5f;
                }
                return v;
            }

            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    // крупные полянки
                    float macro = Fbm(u * 3.5f + 2.1f, v * 3.5f + 0.7f);
                    // средняя пятнистость
                    float mid = Fbm(u * 11f + 5.3f, v * 11f + 1.9f);
                    // мелкая «зернистость» травинок
                    float fine = Fbm(u * 48f, v * 48f);
                    // вытянутый шум — намёк на направление травинок
                    float blade = SmoothN(u * 90f + v * 12f, v * 18f);

                    // базовый сочный зелёный + чуть жёлтого на светлых местах
                    float light = Mathf.Clamp01(.35f + macro * .45f + mid * .25f);
                    float g = .42f + light * .38f + fine * .08f;
                    float r = .22f + light * .22f + blade * .06f;
                    float b = .18f + light * .12f + mid * .05f;

                    // редкие тёмные комочки земли
                    if (fine < .18f && mid < .35f)
                    {
                        r = Mathf.Lerp(r, .38f, .55f);
                        g = Mathf.Lerp(g, .30f, .55f);
                        b = Mathf.Lerp(b, .18f, .55f);
                    }
                    // чуть более жёлто-салатовые «солнечные» пятна
                    if (macro > .72f)
                    {
                        r = Mathf.Min(1f, r + .08f);
                        g = Mathf.Min(1f, g + .06f);
                    }

                    // лёгкая виньетка по тайлу, чтобы швы repeat были мягче
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float seam = Mathf.SmoothStep(0f, .04f, edge);
                    r = Mathf.Lerp(.35f, r, .85f + .15f * seam);
                    g = Mathf.Lerp(.55f, g, .85f + .15f * seam);
                    b = Mathf.Lerp(.28f, b, .85f + .15f * seam);

                    px[y * S + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        255);
                }

            var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
            t.name = "GrassProc";
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 8;
            t.Apply(true, true);
            return t;
        }
    }
}
