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
            var green = new Color(.46f, .7f, .42f);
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

        // небольшая процедурная текстура земли/травы
        static Texture2D MakeTexture()
        {
            const int S = 128;
            var px = new Color32[S * S];
            var rnd = new System.Random(7);
            float[] v = new float[S * S];
            for (int i = 0; i < v.Length; i++) v[i] = .82f;
            for (int b = 0; b < 70; b++)
            {
                float cx = (float)rnd.NextDouble() * S, cy = (float)rnd.NextDouble() * S;
                float rr = 4f + (float)rnd.NextDouble() * 12f, val = .55f + (float)rnd.NextDouble() * .4f;
                for (int y = -(int)rr; y <= (int)rr; y++)
                    for (int x = -(int)rr; x <= (int)rr; x++)
                    {
                        float d = Mathf.Sqrt(x * x + y * y) / rr;
                        if (d > 1f) continue;
                        int ix = ((int)cx + x + S) % S, iy = ((int)cy + y + S) % S;
                        float a = (1f - d) * .5f;
                        v[iy * S + ix] = Mathf.Lerp(v[iy * S + ix], val, a);
                    }
            }
            for (int i = 0; i < v.Length; i++)
            {
                byte g = (byte)Mathf.Clamp(v[i] * 255f, 0, 255);
                px[i] = new Color32(g, g, g, 255);
            }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.Apply(true);
            return t;
        }
    }
}
