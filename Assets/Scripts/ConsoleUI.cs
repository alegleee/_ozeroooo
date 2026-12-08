using UnityEngine;
using UnityEngine.InputSystem;
using static Ozero.Cfg;

namespace Ozero
{
    // Консоль на клавише Ё (или `): ещкере, all, end, night, day, name, help
    public class ConsoleUI : MonoBehaviour
    {
        public TerrainWorld world;
        string input = "", log = "Консоль. Команда help покажет список.";
        int fresh;
        GUIStyle sTxt, sLog, sBox;
        float lastU;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.backquoteKey.wasPressedThisFrame && !St.shop && !St.menu && St.sleep <= 0f) Toggle(!St.con);
            else if (St.con && kb.escapeKey.wasPressedThisFrame) Toggle(false);
        }

        void Toggle(bool on)
        {
            St.con = on;
            if (on) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; input = ""; fresh = 3; }
            else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void Say(string t) { log = t; }

        void Run(string raw)
        {
            string cmd = raw.Trim();
            string low = cmd.ToLowerInvariant();
            if (low == "") return;
            if (low == "ещкере")
            {
                St.cheat = !St.cheat;
                if (St.cheat) { St.money = 1e12f; St.gm = 9999999; Say("Бесконечные деньги и алмазы: включено"); }
                else { St.money = 0f; St.gm = 0; Say("Бесконечные деньги и алмазы: выключено"); }
            }
            else if (low == "all")
            {
                St.sh = SH.Length - 1; St.bg = BG.Length - 1; St.mc = MC.Length - 1; St.mu = true;
                Pets.BuyAll();
                St.rod = RODS.Length - 1;
                for (int i = 1; i < BAIT.Length; i++) St.bt[i] = Mathf.Max(St.bt[i], 99);
                foreach (var d in DEC) St.own.Add(d.id);
                Say("Куплено всё: лопата, рюкзак, техника, питомцы с домиками и весь декор, лучшая удочка и наживка");
                SaveSys.Save();
            }
            else if (low == "end")
            {
                if (St.ph != "dig") Say("Яма уже готова");
                else { world.FinishPit(); Say("Яма выкопана: купите насос на компьютере"); SaveSys.Save(); }
            }
            else if (low == "night") { St.tm = .55f; Say("Ночь"); }
            else if (low == "day") { St.tm = .1f; Say("День"); }
            else if (low.StartsWith("name")) Say(Pets.NameCmd(cmd));
            else if (low == "help" || low == "помощь")
                Say("ещкере — бесконечные деньги и алмазы (вкл/выкл) | night — ночь, day — день | all — купить всё | end — выкопать всю яму | name кот Мурзик — дать имя питомцу");
            else Say("Неизвестная команда. Введи help");
        }

        void OnGUI()
        {
            if (!St.con) return;
            float u = Ui;
            if (sTxt == null || Mathf.Abs(u - lastU) > .01f)
            {
                lastU = u;
                sTxt = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(18 * u) };
                sLog = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * u), wordWrap = true };
                sLog.normal.textColor = Color.white;
            }
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                string c = input; input = "";
                Run(c);
                e.Use();
            }
            var r = new Rect(10f * u, 10f * u, Screen.width - 20f * u, 120f * u);
            GUI.Box(r, GUIContent.none); GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x + 8f * u, r.y + 6f * u, r.width - 16f * u, 70f * u), log, sLog);
            GUI.SetNextControlName("con");
            string t = GUI.TextField(new Rect(r.x + 8f * u, r.y + 78f * u, r.width - 16f * u, 34f * u), input, sTxt);
            if (fresh > 0) { fresh--; t = ""; }          // убираем символ, которым открыли консоль
            input = t;
            GUI.FocusControl("con");
        }
    }
}
