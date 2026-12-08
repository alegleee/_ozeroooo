using System.Collections.Generic;
using UnityEngine;

namespace Ozero
{
    [System.Serializable]
    public class PetS
    {
        public string k, name;
        public bool own, house, need, fed;
        public int since;
    }

    // Константы мира и таблицы (перенесены из браузерной версии)
    public static class Cfg
    {
        public const int N = 360, OF = 180, V = N + 1;       // сетка карты высот
        public const float CX = 0f, CZ = 72f;               // центр ямы
        public const float CR = 90f, RB = 40f, CD = 60f;    // верхний радиус, радиус дна, глубина
        public const float SL = 6f;                         // метров на один уровень глубины
        public const float DayLen = 907f;                   // длина игрового дня, секунд
        public const float POOL = -.6f;                     // уровень воды в озере
        public const int MID = 4;                           // с какой лопаты открывается техника

        public struct Shovel { public string n; public float A, R; public int c; }
        public struct Bag { public string n; public float cap; public int c; }

        public static readonly Shovel[] SH =
        {
            new Shovel{n="Детская лопатка",A=.12f,R=1f,c=0},
            new Shovel{n="Садовая лопата",A=.2f,R=1.3f,c=60},
            new Shovel{n="Штыковая лопата",A=.3f,R=1.6f,c=200},
            new Shovel{n="Стальная лопата",A=.45f,R=2f,c=500},
            new Shovel{n="Усиленная лопата",A=.6f,R=2.4f,c=1100},
            new Shovel{n="Профессиональная лопата",A=.8f,R=2.8f,c=2200},
            new Shovel{n="Титановая лопата",A=1f,R=3.2f,c=4500},
            new Shovel{n="Карбоновая лопата",A=1.3f,R=3.6f,c=9000},
            new Shovel{n="Алмазная лопата",A=1.7f,R=4f,c=16000},
            new Shovel{n="Плазменная лопата",A=2.2f,R=4.6f,c=28000},
        };

        public static readonly Bag[] BG =
        {
            new Bag{n="Карманы",cap=8,c=0},
            new Bag{n="Маленький рюкзак",cap=20,c=50},
            new Bag{n="Рюкзак",cap=45,c=180},
            new Bag{n="Туристический рюкзак",cap=90,c=450},
            new Bag{n="Большой рюкзак",cap=170,c=1000},
            new Bag{n="Садовая тележка",cap=320,c=2000},
            new Bag{n="Прицеп",cap=600,c=4000},
            new Bag{n="Грузовая тележка",cap=1100,c=8000},
            new Bag{n="Грузовик",cap=2000,c=15000},
            new Bag{n="Самосвал",cap=3600,c=26000},
            new Bag{n="Вагонетка",cap=6500,c=42000},
            new Bag{n="Карьерный самосвал",cap=12000,c=70000},
        };

        public struct Mach { public string n; public float a; public int c; }
        public static readonly Mach[] MC =
        {
            new Mach{n="Мини-экскаватор",a=6,c=1200},
            new Mach{n="Экскаватор",a=18,c=3000},
            new Mach{n="Гусеничный экскаватор",a=40,c=6000},
            new Mach{n="Карьерный экскаватор",a=70,c=10000},
            new Mach{n="Роторный экскаватор",a=110,c=16000},
            new Mach{n="Драглайн",a=170,c=26000},
            new Mach{n="Шагающий экскаватор",a=260,c=42000},
            new Mach{n="Роторный комплекс",a=400,c=70000},
        };

        public struct PetDef { public string k, n, v, food; public int p, fc; }
        public static readonly PetDef[] PETS =
        {
            new PetDef{k="cat",n="Кот",v="ушёл",p=15,food="Рыбный корм",fc=20},
            new PetDef{k="dog",n="Собака",v="ушла",p=20,food="Косточки",fc=30},
            new PetDef{k="ham",n="Хомяк",v="ушёл",p=10,food="Зерно",fc=10},
            new PetDef{k="bar",n="Снежный барс",v="ушёл",p=35,food="Мясо",fc=40},
        };

        public struct DecDef { public string id, n, d; public int p; }
        public static readonly DecDef[] DEC =
        {
            new DecDef{id="neon",n="Неон по стенам",p=30,d="розовая подсветка комнаты"},
            new DecDef{id="vase",n="Вазы с цветами",p=20,d="три вазы в доме"},
            new DecDef{id="lamp",n="Лампы для ночного копания",p=15,d="6 фонарей по ограде ямы, мягкий свет ночью"},
            new DecDef{id="duck",n="Утки для озера",p=25,d="поплавают в озере в финале"},
            new DecDef{id="art",n="Картины",p=12,d="три картины на стене"},
            new DecDef{id="gar",n="Гирлянда на доме",p=15,d="разноцветные огоньки"},
            new DecDef{id="sofa",n="Диван",p=18,d="уютный диван"},
            new DecDef{id="fire",n="Камин",p=25,d="тёплый огонь"},
            new DecDef{id="rug",n="Ковёр",p=10,d="круглый ковёр"},
            new DecDef{id="wall",n="Обои",p=10,d="можно менять цвет"},
        };

        // ---- рыбалка ----
        public struct Rod { public string n; public int c; }
        public static readonly Rod[] RODS =
        {
            new Rod{n="Бамбуковая удочка",c=500}, new Rod{n="Ореховая удочка",c=2500}, new Rod{n="Стеклопластиковая удочка",c=9000},
            new Rod{n="Углепластиковая удочка",c=30000}, new Rod{n="Карбоновая «Профи»",c=90000}, new Rod{n="Золотая удочка",c=300000},
        };
        public struct Bt { public string n; public int c; }
        public static readonly Bt[] BAIT =
        {
            new Bt{n="Без наживки",c=0}, new Bt{n="Червь",c=25}, new Bt{n="Опарыш",c=60},
            new Bt{n="Живец",c=150}, new Bt{n="Блесна-воблер",c=400}, new Bt{n="Золотая муха",c=1500},
        };
        // b: нужная наживка, r: нужная удочка, p: цена (центы), d: сложность, w: редкость, a..z: размер (см), g: алмазы
        public struct Fish { public string n; public int b, r, p; public float d, w; public int a, z, g, col; }
        public static readonly Fish[] FISH =
        {
            new Fish{n="Уклейка",b=0,r=0,p=40,d=1f,w=34f,a=8,z=14,g=0,col=0xcfe3ee},
            new Fish{n="Плотва",b=0,r=0,p=70,d=1.5f,w=30f,a=12,z=24,g=0,col=0xd86a5a},
            new Fish{n="Окунь",b=0,r=0,p=120,d=2f,w=22f,a=15,z=32,g=0,col=0x7fa84a},
            new Fish{n="Карась",b=1,r=0,p=300,d=2.5f,w=26f,a=18,z=34,g=0,col=0xd9a441},
            new Fish{n="Лещ",b=1,r=1,p=550,d=3f,w=20f,a=25,z=50,g=0,col=0xb9b3a0},
            new Fish{n="Линь",b=2,r=1,p=900,d=4f,w=16f,a=25,z=45,g=0,col=0x5f8f4e},
            new Fish{n="Карп",b=2,r=1,p=1600,d=4.5f,w=14f,a=35,z=80,g=0,col=0xc98a3b},
            new Fish{n="Щука",b=3,r=2,p=3500,d=5.5f,w=12f,a=50,z=110,g=0,col=0x6f9a3d},
            new Fish{n="Судак",b=3,r=2,p=5500,d=6f,w=10f,a=45,z=90,g=0,col=0x8da7b3},
            new Fish{n="Сом",b=4,r=3,p=12000,d=7f,w=7f,a=90,z=200,g=1,col=0x6a6a60},
            new Fish{n="Осётр",b=4,r=3,p=25000,d=8f,w=4f,a=80,z=180,g=2,col=0x7b8794},
            new Fish{n="Белуга",b=5,r=4,p=60000,d=9f,w=2f,a=150,z=300,g=5,col=0x8b7fa8},
            new Fish{n="Золотая рыбка",b=5,r=5,p=200000,d=10f,w=.8f,a=10,z=25,g=15,col=0xffc83d},
        };
        public static readonly string[] FQT = { "fcatch", "frare", "fsell" };

        public const int FoodCost = 60, DrinkCost = 25;      // центы
        public const int PumpCost = 40000;

        // деньги хранятся в центах
        public static string Fm(float cents)
        {
            return "$" + (cents / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        // масштаб интерфейса под разрешение экрана
        public static float Ui { get { return Mathf.Max(1f, Screen.height / 800f); } }
    }

    // Текущее состояние игры
    public static class St
    {
        public static float money, bag, bagVal, dug, xp, hun = 100f, thi = 100f, tm, sleep;
        public static float mb, mbv, earn, sold, depthNow;      // бункер техники, заработано, сдано
        public static int sh, bg, pw, spd, prc, en, lk, day = 1;
        public static int mc = -1, gm;                           // техника (-1 нет), алмазы
        public static int wall;                                  // цвет обоев
        public static int rod = -1, bs, fn;                      // удочка (-1 нет), выбранная наживка, рыбы в садке
        public static float fv;                                  // стоимость рыбы в садке (центы)
        public static int[] bt = new int[6], fc = new int[13], fz = new int[13];   // наживка, поймано, рекорды (см)
        public static HashSet<string> own = new HashSet<string>(); // купленный декор
        public static PetS[] pets = NewPets();
        public static bool mu, cheat, con, menu;
        public static int wx;                                    // погода: 0 ясно, 1 дождь, 2 туман                       // техника открыта, читы, консоль
        public static string ph = "dig";                // dig / ready / fill ...
        public static bool shop, slept;
        public static string toast = "";
        public static float toastT;

        public static void Reset()
        {
            money = bag = bagVal = dug = xp = tm = sleep = 0f;
            mb = mbv = earn = sold = depthNow = 0f;
            mc = -1; gm = 0; mu = cheat = con = false;
            own.Clear(); wall = 0; pets = NewPets(); wx = 0;
            rod = -1; bs = 0; fn = 0; fv = 0f; bt = new int[6]; fc = new int[13]; fz = new int[13];
            hun = thi = 100f;
            sh = bg = pw = spd = prc = en = lk = 0;
            day = 1; ph = "dig"; shop = false; slept = false;
            toast = ""; toastT = 0f;
        }

        public static void Say(string t, float d = 2.5f) { toast = t; toastT = d; }

        public static float McCap { get { return mc >= 0 ? Cfg.MC[mc].a * 45f : 0f; } }                 // вместимость бункера техники
        public static bool Tired { get { return hun <= 0f || thi <= 0f; } }
        public static float Pm { get { return (1f + .2f * prc) * (Pet("cat").own ? 1.05f : 1f) * (wx == 1 ? 1.1f : 1f); } }                                   // множитель цены земли
        public static float Ws { get { return 5f * (1f + .15f * spd) * (Tired ? .5f : 1f) * (wx == 1 ? .88f : 1f); } }      // скорость ходьбы
        public static int UpC(int level) { return Mathf.RoundToInt(15f * Mathf.Pow(1.7f, level)); } // цена навыка в опыте

        static PetS[] NewPets()
        {
            var a = new PetS[Cfg.PETS.Length];
            for (int i = 0; i < a.Length; i++) a[i] = new PetS { k = Cfg.PETS[i].k, name = "" };
            return a;
        }
        public static PetS Pet(string k) { foreach (var p in pets) if (p.k == k) return p; return null; }
        public static bool Owns(string id) { return own.Contains(id); }
        public static bool House(string k) { return Pet(k).house; }
        public static int PetCount { get { int n = 0; foreach (var p in pets) if (p.own) n++; return n; } }
        public static bool PetNeed { get { foreach (var p in pets) if (p.own && p.need && !p.fed) return true; return false; } }
        public static string PetName(string k)
        {
            var p = Pet(k);
            if (p != null && !string.IsNullOrEmpty(p.name)) return p.name;
            foreach (var d in Cfg.PETS) if (d.k == k) return d.n;
            return k;
        }

        public static string Clock()
        {
            float h = (6f + 24f * tm) % 24f;
            return ((int)h).ToString("00") + ":" + ((int)((h % 1f) * 60f)).ToString("00");
        }
    }
}
