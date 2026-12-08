using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Магазин на компьютере и список заказов (пока на IMGUI, потом заменим красивым интерфейсом)
    public class Shop : MonoBehaviour
    {
        GUIStyle btn, lab, head;
        float lastU;
        Vector2 scroll;
        int tab;

        public static void Open()
        {
            St.shop = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void Close()
        {
            St.shop = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SaveSys.Save();
        }

        static bool Btn(string text, bool enabled, GUIStyle st, float u)
        {
            GUI.enabled = enabled;
            bool r = GUILayout.Button(text, st, GUILayout.MinHeight(38f * u));
            GUI.enabled = true;
            if (r) Sfx.Play("buy");
            return r;
        }

        void Skill(string name, int lvl, string eff, System.Action up, float u)
        {
            int c = St.UpC(lvl);
            if (Btn(name + " ур. " + lvl + " — " + c + " оп.   (" + eff + ")", St.xp >= c, btn, u)) { St.xp -= c; up(); SaveSys.Save(); }
        }

        void OnGUI()
        {
            if (!St.shop) return;
            float u = Ui;
            if (btn == null || Mathf.Abs(u - lastU) > .01f)
            {
                lastU = u;
                btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(16 * u), alignment = TextAnchor.MiddleLeft, wordWrap = true };
                lab = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * u), wordWrap = true };
                head = new GUIStyle(lab) { fontSize = Mathf.RoundToInt(22 * u), fontStyle = FontStyle.Bold };
            }

            var r = new Rect(Screen.width / 2f - 340f * u, Screen.height / 2f - 320f * u, 680f * u, 640f * u);
            GUI.Box(r, GUIContent.none); GUI.Box(r, GUIContent.none); GUI.Box(r, GUIContent.none);
            GUILayout.BeginArea(new Rect(r.x + 16f * u, r.y + 12f * u, r.width - 32f * u, r.height - 24f * u));
            GUILayout.Label("Компьютер: магазин", head);
            GUILayout.Label((St.cheat ? "∞" : Fm(St.money)) + "     Опыт: " + St.xp.ToString("0") + "     Алмазы: " + (St.cheat ? "∞" : St.gm.ToString()), lab);
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tab == 0, St.ph == "fish" ? "Рыбалка" : "Главное", GUI.skin.button, GUILayout.MinHeight(34f * u))) tab = 0;
            if (GUILayout.Toggle(tab == 1, "Заказы", GUI.skin.button, GUILayout.MinHeight(34f * u))) tab = 1;
            if (GUILayout.Toggle(tab == 2, "Дом", GUI.skin.button, GUILayout.MinHeight(34f * u))) tab = 2;
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll);

            if (tab == 0) Main(u); else if (tab == 1) Orders(u); else Home(u);

            GUILayout.EndScrollView();
            if (GUILayout.Button("Закрыть (E или Esc)", btn, GUILayout.MinHeight(40f * u))) Close();
            GUILayout.EndArea();
        }

        void Main(float u)
        {
            if (St.ph == "fish") Fishing.ShopUI(btn, lab, head, u);
            else
            {
            if (St.sh + 1 < SH.Length)
            {
                var n = SH[St.sh + 1];
                if (Btn("Лопата: " + n.n + " — " + Fm(n.c) + "   (копает до " + ((St.sh + 2) * SL).ToString("0") + " м, радиус " + n.R + ")", St.cheat || St.money >= n.c, btn, u))
                { if (!St.cheat) St.money -= n.c; St.sh++; SaveSys.Save(); }
            }
            else GUILayout.Label("Лучшая лопата куплена", lab);

            if (St.bg + 1 < BG.Length)
            {
                var n = BG[St.bg + 1];
                if (Btn("Рюкзак: " + n.n + " — " + Fm(n.c) + "   (вместимость " + n.cap + ")", St.cheat || St.money >= n.c, btn, u))
                { if (!St.cheat) St.money -= n.c; St.bg++; SaveSys.Save(); }
            }
            else GUILayout.Label("Лучший рюкзак куплен", lab);

            if (St.mu)
            {
                if (St.mc + 1 < MC.Length)
                {
                    var n = MC[St.mc + 1];
                    if (Btn("Техника: " + n.n + " — " + Fm(n.c) + "   (копает " + n.a + " земли в секунду, бункер " + (n.a * 45f).ToString("0") + ")", St.cheat || St.money >= n.c, btn, u))
                    { if (!St.cheat) St.money -= n.c; St.mc++; SaveSys.Save(); }
                }
                else GUILayout.Label("Лучшая техника куплена", lab);
            }
            else GUILayout.Label("Техника откроется с лопатой «" + SH[MID].n + "»", lab);

            }

            GUILayout.Space(8f * u);
            GUILayout.Label("Навыки (за опыт)", head);
            Skill("Скорость ходьбы", St.spd, "сейчас +" + 15 * St.spd + "%", () => St.spd++, u);
            Skill("Цена земли", St.prc, "сейчас ×" + St.Pm.ToString("0.0"), () => St.prc++, u);
            Skill("Сила копания", St.pw, "копание +" + 12 * St.pw + "%", () => St.pw++, u);
            Skill("Выносливость", St.en, "голод и жажда −" + 6 * St.en + "%", () => St.en++, u);
            Skill("Удача", St.lk, "деньги с находок +" + 10 * St.lk + "%", () => St.lk++, u);

            GUILayout.Space(8f * u);
            GUILayout.Label("Еда и вода", head);
            if (Btn("Еда — " + Fm(FoodCost) + "   (голод +50)", St.money >= FoodCost && St.hun < 100f, btn, u))
            { St.money -= FoodCost; St.hun = Mathf.Min(100f, St.hun + 50f); }
            if (Btn("Вода — " + Fm(DrinkCost) + "   (жажда +50)", St.money >= DrinkCost && St.thi < 100f, btn, u))
            { St.money -= DrinkCost; St.thi = Mathf.Min(100f, St.thi + 50f); }

            if (St.ph == "fish") return;
            GUILayout.Space(8f * u);
            GUILayout.Label("Озеро", head);
            if (St.ph == "ready")
            {
                if (Btn("Купить насос — " + Fm(PumpCost) + "   (наполнить озеро)", St.cheat || St.money >= PumpCost, btn, u))
                {
                    if (!St.cheat) St.money -= PumpCost;
                    Close();
                    Finale.StartFill();
                }
            }
            else if (St.ph == "dig")
                GUILayout.Label("Насос станет доступен, когда яма выкопана почти полностью (98%) и рюкзак с бункером пусты.", lab);
        }

        void Home(float u)
        {
            GUILayout.Label("Питомцы (за алмазы)", head);
            foreach (var d in PETS)
            {
                var p = St.Pet(d.k);
                if (!p.own)
                {
                    if (Btn(d.n + " — " + d.p + " алм.   (корм: " + d.food.ToLower() + " " + Fm(d.fc) + ", кормить раз в день со второго дня)", St.cheat || St.gm >= d.p, btn, u))
                    { if (!St.cheat) St.gm -= d.p; Pets.Buy(d.k); }
                }
                else if (p.need && !p.fed)
                {
                    if (Btn("Покормить: " + St.PetName(d.k) + " — " + Fm(d.fc) + " (" + d.food + ")", St.money >= d.fc, btn, u))
                    { St.money -= d.fc; p.fed = true; SaveSys.Save(); }
                }
                else GUILayout.Label("(есть) " + St.PetName(d.k) + (p.need ? " — сыт на сегодня" : " — сегодня кормить не нужно"), lab);
            }
            GUILayout.Space(8f * u);
            GUILayout.Label("Декор (за алмазы)", head);
            foreach (var d in DEC)
            {
                if (!St.Owns(d.id))
                {
                    if (Btn(d.n + " — " + d.p + " алм.   (" + d.d + ")", St.cheat || St.gm >= d.p, btn, u))
                    { if (!St.cheat) St.gm -= d.p; St.own.Add(d.id); SaveSys.Save(); }
                }
                else if (d.id == "wall")
                {
                    if (Btn("Обои: сменить цвет", true, btn, u)) { St.wall = (St.wall + 1) % 4; SaveSys.Save(); }
                }
                else GUILayout.Label("(есть) " + d.n, lab);
            }
        }

        void Orders(float u)
        {
            GUILayout.Label("Заказы", head);
            if (Quests.list.Count == 0) GUILayout.Label("Новые заказы появятся завтра.", lab);
            foreach (var q in Quests.list)
            {
                string prog = q.t == "depth" ? q.p.ToString("0.0") : Mathf.Floor(q.p).ToString();
                GUILayout.Label(q.txt + "\n" + prog + " / " + q.n + "  ·  награда " + Fm(q.r) + (q.g > 0 ? " + " + q.g + " алмаз." : ""), lab);
                GUILayout.Space(4f * u);
            }
            GUILayout.Space(8f * u);
            GUILayout.Label("Достижения", head);
            foreach (var a in Quests.ACH)
                GUILayout.Label((Quests.ach.Contains(a.id) ? "[+] " : "[   ] ") + a.t, lab);
        }
    }
}
