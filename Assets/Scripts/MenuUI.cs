using UnityEngine;
using UnityEngine.InputSystem;

namespace Ozero
{
    // Главное меню, пауза (Esc) и настройки. Пока меню открыто, время стоит.
    public class MenuUI : MonoBehaviour
    {
        public static MenuUI I;
        public PlayerController pc;
        public Camera cam;

        int mode;                 // 0 закрыто, 1 главное, 2 пауза, 3 настройки
        bool fromMain, confirmNew;
        int openedFrame;
        GUIStyle sTitle, sBtn, sLab;
        float lastU;

        void Awake() { I = this; }

        public static void Open(bool main)
        {
            if (I == null) return;
            I.mode = main ? 1 : 2; I.fromMain = main; I.confirmNew = false;
            I.openedFrame = Time.frameCount;
            St.menu = true; Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Close()
        {
            mode = 0; confirmNew = false;
            St.menu = false; Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            Settings.Save();
        }

        void Update()
        {
            if (cam != null && !Mathf.Approximately(cam.fieldOfView, Settings.Fov)) cam.fieldOfView = Settings.Fov;
        }

        void LateUpdate()
        {
            var kb = Keyboard.current;
            if (kb == null || !St.menu || !kb.escapeKey.wasPressedThisFrame || Time.frameCount == openedFrame) return;
            if (mode == 3) mode = fromMain ? 1 : 2;
            else if (mode == 2) Close();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy() { Time.timeScale = 1f; }

        void OnGUI()
        {
            if (!St.menu || mode == 0) return;
            GUI.depth = -20;
            float u = Ui();
            if (sTitle == null || Mathf.Abs(u - lastU) > .01f)
            {
                lastU = u;
                sTitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(48 * u) };
                sTitle.normal.textColor = Color.white;
                sBtn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(22 * u) };
                sLab = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * u) };
                sLab.normal.textColor = Color.white;
            }
            GUI.color = new Color(.03f, .07f, .12f, mode == 1 ? .88f : .72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float w = 420f * u, x = Screen.width / 2f - w / 2f, y = Screen.height * .18f;
            GUI.Label(new Rect(0, y, Screen.width, 70f * u), mode == 3 ? "Настройки" : "Озеро мечты", sTitle);
            y += 110f * u;
            float bh = 54f * u, gap = 14f * u;

            if (mode == 1 || mode == 2)
            {
                if (GUI.Button(new Rect(x, y, w, bh), mode == 1 ? "Играть" : "Продолжить", sBtn)) Close();
                y += bh + gap;
                if (GUI.Button(new Rect(x, y, w, bh), "Настройки", sBtn)) mode = 3;
                y += bh + gap;
                if (GUI.Button(new Rect(x, y, w, bh), confirmNew ? "Точно? Прогресс удалится. Нажмите ещё раз" : "Начать заново", sBtn))
                {
                    if (confirmNew) { if (pc != null) pc.NewGame(); Close(); }
                    else confirmNew = true;
                }
                y += bh + gap;
                if (GUI.Button(new Rect(x, y, w, bh), "Выйти", sBtn)) { SaveSys.Save(); Quit(); }
            }
            else
            {
                y = Slider(x, y, w, u, "Громкость звуков", ref Settings.SfxVol, 0f, 1f, "0%", 100f);
                y = Slider(x, y, w, u, "Громкость музыки", ref Settings.MusVol, 0f, 1f, "0%", 100f);
                y = Slider(x, y, w, u, "Чувствительность мыши", ref Settings.Sens, .02f, .25f, "0.00", 1f);
                y = Slider(x, y, w, u, "Угол обзора", ref Settings.Fov, 50f, 100f, "0", 1f);
                y += 10f * u;
                if (GUI.Button(new Rect(x, y, w, bh), "Назад", sBtn)) { mode = fromMain ? 1 : 2; Settings.Save(); }
            }
        }

        static float Ui() { return Mathf.Max(1f, Screen.height / 800f); }

        float Slider(float x, float y, float w, float u, string label, ref float v, float a, float b, string fmt, float mul)
        {
            GUI.Label(new Rect(x, y, w, 30f * u), label + ": " + (v * mul).ToString(fmt), sLab);
            v = GUI.HorizontalSlider(new Rect(x, y + 34f * u, w, 20f * u), v, a, b);
            return y + 70f * u;
        }
    }
}
