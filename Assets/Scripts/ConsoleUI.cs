using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Консоль читов (открывается клавишей ~ / Ё)
    public class ConsoleUI : MonoBehaviour
    {
        public TerrainWorld world;
        string input = "", log = "Консоль. help — список команд";
        GUIStyle sTxt, sLog;
        float lastU;
        int fresh;

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.backquoteKey.wasPressedThisFrame || kb.digit0Key.wasPressedThisFrame && kb.leftShiftKey.isPressed)
            {
                St.con = !St.con;
                if (St.con) { fresh = 2; input = ""; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }
            if (St.con && kb.escapeKey.wasPressedThisFrame)
            {
                St.con = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void Say(string t) { log = t; }

        void SetSeason(int s)
        {
            s = ((s % 4) + 4) % 4;
            int baseDay = ((St.day - 1) / 7) * 7 + 1;
            St.day = baseDay + s * 7;
            if (St.day < 1) St.day = 1 + s * 7;
            string[] names = { "Весна", "Лето", "Осень", "Зима" };
            Say("Сезон: " + names[s] + " (день " + St.day + ")");
        }

        void Run(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return;
            string low = cmd.Trim().ToLowerInvariant();

            if (low == "ещкере" || low == "eshkere")
            {
                St.cheat = !St.cheat;
                Say(St.cheat ? "Читы: бесконечные деньги и алмазы" : "Читы выключены");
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
            else if (low == "spring" || low == "весна") { SetSeason(0); }
            else if (low == "summer" || low == "лето") { SetSeason(1); }
            else if (low == "autumn" || low == "fall" || low == "осень") { SetSeason(2); }
            else if (low == "winter" || low == "зима") { SetSeason(3); }
            else if (low.StartsWith("season") || low.StartsWith("сезон"))
            {
                var parts = cmd.Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    int si;
                    if (int.TryParse(parts[1], out si)) SetSeason(((si % 4) + 4) % 4);
                    else
                    {
                        string s = parts[1].ToLowerInvariant();
                        if (s.StartsWith("spr") || s == "весна") SetSeason(0);
                        else if (s.StartsWith("sum") || s == "лето") SetSeason(1);
                        else if (s.StartsWith("aut") || s.StartsWith("fall") || s == "осень") SetSeason(2);
                        else if (s.StartsWith("win") || s == "зима") SetSeason(3);
                        else Say("сезон: 0 весна, 1 лето, 2 осень, 3 зима");
                    }
                }
                else Say("сейчас: " + St.SeasonName() + " (день " + St.day + "). season 0..3 / spring summer autumn winter");
            }
            else if (low.StartsWith("name")) Say(Pets.NameCmd(cmd));
            else if (low == "help" || low == "помощь")
                Say("ещкере | night/day | spring/summer/autumn/winter | season 0-3 | all | end | name кот Мурзик");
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
            if (fresh > 0) { fresh--; t = ""; }
            input = t;
            GUI.FocusControl("con");
        }
    }
}
