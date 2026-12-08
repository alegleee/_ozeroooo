using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Сохранение: параметры в save.json, карта высот в terrain.bin (папка Application.persistentDataPath)
    public static class SaveSys
    {
        [System.Serializable]
        public class Data
        {
            public int v = 2;
            public float money, bag, bagVal, dug, xp, hun, thi, tm, mb, mbv, earn, sold;
            public int sh, bg, pw, spd, prc, en, lk, day, mc, gm;
            public bool mu;
            public string ph, ach;
            public List<Quest> quests;
            public bool[] gemGot;
            public List<PetS> pets;
            public string own;
            public int wall;
            public int rod, bs, fn, wx;
            public float fv;
            public int[] bt, fc, fz;
        }

        public static TerrainWorld world;
        public static Gems gems;
        static string FJ { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }
        static string FB { get { return Path.Combine(Application.persistentDataPath, "terrain.bin"); } }

        public static void Save()
        {
            if (world == null || St.ph == "cut" || St.ph == "fill") return;
            try
            {
                var d = new Data
                {
                    money = St.cheat ? 0f : St.money, bag = St.bag, bagVal = St.bagVal, dug = St.dug, xp = St.xp, hun = St.hun, thi = St.thi, tm = St.tm,
                    mb = St.mb, mbv = St.mbv, earn = St.earn, sold = St.sold,
                    sh = St.sh, bg = St.bg, pw = St.pw, spd = St.spd, prc = St.prc, en = St.en, lk = St.lk, day = St.day,
                    mc = St.mc, gm = St.cheat ? 0 : St.gm, mu = St.mu, ph = St.ph,
                    ach = string.Join(",", new List<string>(Quests.ach).ToArray()),
                    quests = new List<Quest>(Quests.list),
                    gemGot = gems != null ? gems.GotArray() : null,
                    pets = new List<PetS>(St.pets),
                    own = string.Join(",", new List<string>(St.own).ToArray()),
                    wall = St.wall,
                    wx = St.wx, rod = St.rod, bs = St.bs, fn = St.fn, fv = St.fv, bt = St.bt, fc = St.fc, fz = St.fz
                };
                File.WriteAllText(FJ, JsonUtility.ToJson(d));
                using (var w = new BinaryWriter(File.Create(FB)))
                    for (int k = 0; k < world.hs.Length; k++) w.Write(world.hs[k]);
            }
            catch (System.Exception e) { Debug.LogWarning("Не удалось сохранить: " + e.Message); }
        }

        public static bool Load()
        {
            if (world == null || !File.Exists(FJ) || !File.Exists(FB)) return false;
            try
            {
                var d = JsonUtility.FromJson<Data>(File.ReadAllText(FJ));
                var bytes = File.ReadAllBytes(FB);
                if (d == null || bytes.Length != V * V * 4) return false;
                float[] a = new float[V * V];
                for (int k = 0; k < a.Length; k++) a[k] = System.BitConverter.ToSingle(bytes, k * 4);
                St.money = d.money; St.bag = d.bag; St.bagVal = d.bagVal; St.dug = d.dug; St.xp = d.xp;
                St.hun = d.hun; St.thi = d.thi; St.tm = d.tm; St.mb = d.mb; St.mbv = d.mbv; St.earn = d.earn; St.sold = d.sold;
                St.sh = d.sh; St.bg = d.bg; St.pw = d.pw; St.spd = d.spd; St.prc = d.prc; St.en = d.en; St.lk = d.lk;
                St.mc = d.v >= 2 ? d.mc : -1; St.gm = d.gm; St.mu = d.mu;
                St.day = Mathf.Max(1, d.day); St.ph = string.IsNullOrEmpty(d.ph) ? "dig" : d.ph;
                Quests.list.Clear();
                if (d.quests != null) Quests.list.AddRange(d.quests);
                Quests.ach.Clear();
                if (!string.IsNullOrEmpty(d.ach)) foreach (var id in d.ach.Split(',')) if (id != "") Quests.ach.Add(id);
                if (gems != null) gems.SetGot(d.gemGot);
                St.wall = d.wall;
                St.wx = d.wx;
                St.rod = d.v >= 2 && d.bt != null ? d.rod : -1; St.bs = d.bs; St.fn = d.fn; St.fv = d.fv;
                if (d.bt != null && d.bt.Length == 6) St.bt = d.bt;
                if (d.fc != null && d.fc.Length == 13) St.fc = d.fc;
                if (d.fz != null && d.fz.Length == 13) St.fz = d.fz;
                St.own.Clear();
                if (!string.IsNullOrEmpty(d.own)) foreach (var id in d.own.Split(',')) if (id != "") St.own.Add(id);
                if (d.pets != null)
                    foreach (var sp in d.pets)
                    {
                        var t = St.Pet(sp.k);
                        if (t == null) continue;
                        t.own = sp.own; t.house = sp.house; t.need = sp.need; t.fed = sp.fed; t.since = sp.since; t.name = sp.name;
                    }
                world.LoadHeights(a);
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("Не удалось загрузить: " + e.Message); return false; }
        }

        // начало «жизни после озера»: сохраняем так, будто игра уже в рыбалке, с $5
        public static void StashFish()
        {
            string ph0 = St.ph; float m0 = St.money;
            St.ph = "fish"; St.money = 500f;
            Save();
            St.ph = ph0; St.money = m0;
        }

        public static void Delete()
        {
            try { if (File.Exists(FJ)) File.Delete(FJ); if (File.Exists(FB)) File.Delete(FB); } catch { }
        }
    }
}
