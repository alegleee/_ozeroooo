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
            var gems = new GameObject("Gems").AddComponent<Gems>();
            gems.Init(world);
            var mach = new GameObject("Machines").AddComponent<Machines>();
            mach.Init(world);
            var pets = new GameObject("Pets").AddComponent<Pets>();
            pets.Init(world, cam);
            var decor = new GameObject("Decor").AddComponent<Decor>();
            decor.Init();
            var fishing = new GameObject("Fishing").AddComponent<Fishing>();
            fishing.Init(world, cam);
            var finale = new GameObject("Finale").AddComponent<Finale>();
            finale.Init(world, cam);
            var sfx = new GameObject("Sfx").AddComponent<Sfx>();
            var weather = new GameObject("Weather").AddComponent<Weather>();
            weather.Init(cam);
            var menu = new GameObject("Menu").AddComponent<MenuUI>();
            menu.cam = cam;
            var con = new GameObject("Console").AddComponent<ConsoleUI>();
            con.world = world;
            SaveSys.world = world;
            SaveSys.gems = gems;
            SaveSys.Load();
            Quests.Refill();

            // трава вокруг карты (кольцом, чтобы не закрыть яму)
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var green = new Color(.85f, .95f, .78f);  // почти белый tint — цвет даёт текстура
            Box("GrassN", new Vector3(0, -.05f, Cfg.OF + 190f), new Vector3(1000, .1f, 380), green, lit, gtex);
            Box("GrassS", new Vector3(0, -.05f, -Cfg.OF - 190f), new Vector3(1000, .1f, 380), green, lit, gtex);
            Box("GrassE", new Vector3(Cfg.OF + 190f, -.05f, 0), new Vector3(380, .1f, 2f * Cfg.OF), green, lit, gtex);
            Box("GrassW", new Vector3(-Cfg.OF - 190f, -.05f, 0), new Vector3(380, .1f, 2f * Cfg.OF), green, lit, gtex);

            // постройки, деревья, горы, ограда, арка и коллизии
            var wg = new GameObject("World");
            var wd = wg.AddComponent<World>();
            World.TW = world;
            wd.Build();

            // игрок и сервисы
            var sg = new GameObject("Shop");
            sg.AddComponent<Shop>();
            var pg = new GameObject("Player");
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
                    float macro = Fbm(u * 3.5f + 2.1f, v * 3.5f + 0.7f);
                    float mid = Fbm(u * 11f + 5.3f, v * 11f + 1.9f);
                    float fine = Fbm(u * 48f, v * 48f);
                    float blade = SmoothN(u * 90f + v * 12f, v * 18f);

                    float light = Mathf.Clamp01(.35f + macro * .45f + mid * .25f);
                    float g = .42f + light * .38f + fine * .08f;
                    float r = .22f + light * .22f + blade * .06f;
                    float b = .18f + light * .12f + mid * .05f;

                    if (fine < .18f && mid < .35f)
                    {
                        r = Mathf.Lerp(r, .38f, .55f);
                        g = Mathf.Lerp(g, .30f, .55f);
                        b = Mathf.Lerp(b, .18f, .55f);
                    }
                    if (macro > .72f)
                    {
                        r = Mathf.Min(1f, r + .08f);
                        g = Mathf.Min(1f, g + .06f);
                    }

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
