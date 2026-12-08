using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    [System.Serializable]
    public class Quest
    {
        public string t, txt;
        public float p, n;
        public int r, g;      // награда: центы и алмазы
    }

    // Заказы (3 активных) и достижения
    public static class Quests
    {
        public static List<Quest> list = new List<Quest>();
        public static HashSet<string> ach = new HashSet<string>();
        static readonly string[] QT = { "deliver", "depth", "gem", "find" };
        static float tickT;

        public struct Ach { public string id, t; public System.Func<bool> f; }
        public static readonly Ach[] ACH =
        {
            new Ach{id="a1",t="Первый доллар",f=()=>St.earn>=100f},
            new Ach{id="a2",t="Сдано 1000 земли",f=()=>St.sold>=1000f},
            new Ach{id="a3",t="Первый камень",f=()=>Gems.AnyStone},
            new Ach{id="a4",t="Первая находка",f=()=>Gems.AnyFind},
            new Ach{id="a5",t="Глубина 20 м",f=()=>St.depthNow>=20f},
            new Ach{id="a6",t="Три питомца",f=()=>St.PetCount>=3},
            new Ach{id="a7",t="Первый экскаватор",f=()=>St.mc>=0},
        };

        public static void Reset() { list.Clear(); ach.Clear(); tickT = 0f; }

        static Quest NewQ(string t)
        {
            int k = St.sh + St.bg + St.mc + 1;
            var q = new Quest { t = t };
            if (t == "fcatch" || t == "frare" || t == "fsell")
            {
                int kk = Mathf.Max(0, St.rod) + 1;
                if (t == "fcatch") { q.n = 4 + kk * 3; q.r = Mathf.RoundToInt(q.n * 80f * (1f + kk * .6f)); q.txt = "Поймать рыбы: " + q.n + " шт."; }
                else if (t == "frare") { q.n = 1 + (kk > 3 ? 1 : 0); q.r = Mathf.RoundToInt(1500f * (1f + kk * .8f)); q.g = 2; q.txt = "Поймать рыбу, для которой нужен Опарыш или лучше: " + q.n; }
                else { q.n = 5 + kk * 4; q.r = (int)(q.n * 45f); q.txt = "Продать рыбы на $" + q.n; }
                return q;
            }
            if (t == "deliver")
            {
                q.n = Mathf.Round(100f * (1f + k * k * .25f));
                q.r = Mathf.RoundToInt(q.n * 10f * (1f + k * .25f));
                q.txt = "Сдать " + q.n + " земли";
            }
            else if (t == "depth")
            {
                q.n = Mathf.Max(2, Mathf.Min((int)((St.sh + 1) * SL - .5f), Mathf.RoundToInt(3f + k * 1.1f)));
                q.r = Mathf.RoundToInt(300f * (1f + k * .6f));
                q.txt = "Достичь глубины " + q.n + " м";
            }
            else if (t == "gem")
            {
                q.n = 1 + (k > 8 ? 1 : 0);
                q.r = Mathf.RoundToInt(500f * (1f + k * .5f)); q.g = 3;
                q.txt = "Найти камней: " + q.n;
            }
            else
            {
                q.n = 1 + (k > 6 ? 1 : 0);
                q.r = Mathf.RoundToInt(800f * (1f + k * .5f));
                q.txt = "Найти находок (кости, сундуки): " + q.n;
            }
            return q;
        }

        public static void Refill()
        {
            while (list.Count < 3)
            {
                var avail = new List<string>();
                foreach (var t in (St.ph == "fish" ? FQT : QT))
                {
                    bool have = false;
                    foreach (var q in list) if (q.t == t) have = true;
                    if (!have) avail.Add(t);
                }
                if (avail.Count == 0) break;
                list.Add(NewQ(avail[Random.Range(0, avail.Count)]));
            }
        }

        static void Done(int i)
        {
            var q = list[i];
            St.money += q.r; St.gm += q.g;
            Sfx.Play("quest");
            St.Say("Заказ выполнен: +" + Fm(q.r) + (q.g > 0 ? " и " + q.g + " алмаз." : ""), 5f);
            list.RemoveAt(i);
        }

        public static void Add(string t, float n)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].t == t) { list[i].p += n; if (list[i].p >= list[i].n) Done(i); }
        }

        public static void Max(string t, float v)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].t == t && v > list[i].p) { list[i].p = v; if (list[i].p >= list[i].n) Done(i); }
        }

        public static void Tick(float dt)
        {
            tickT += dt;
            if (tickT < 1f) return;
            tickT = 0f;
            foreach (var a in ACH)
                if (!ach.Contains(a.id) && a.f()) { ach.Add(a.id); St.Say("Достижение: " + a.t, 4f); Sfx.Play("quest"); }
        }
    }
}
