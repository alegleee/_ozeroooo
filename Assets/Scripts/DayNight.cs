using UnityEngine;
using UnityEngine.Rendering;

namespace Ozero
{
    // Течение времени, голод и жажда, сон, солнце и освещение
    public class DayNight : MonoBehaviour
    {
        public Light sun;

        void Update()
        {
            float dt = Time.deltaTime;
            if (St.cheat) { St.money = Mathf.Max(St.money, 1e12f); St.gm = Mathf.Max(St.gm, 9999999); }
            if (St.ph == "cut") { ApplyCut(); return; }

            if (St.sleep > 0f)
            {
                St.sleep -= dt;
                if (St.sleep <= 1.2f && !St.slept)
                {
                    St.slept = true;
                    St.tm = 0f; St.day++;
                    Quests.Refill();
                    Pets.NewDay();
                    Weather.NewDay();
                    St.hun = Mathf.Max(10f, St.hun - 25f);
                    St.thi = Mathf.Max(10f, St.thi - 25f);
                    St.xp += 60f;
                    St.Say("Новый день: " + St.day + ". Выспались: +60 опыта", 4f);
                    SaveSys.Save();
                }
                Apply();
                return;
            }

            if (!St.shop)
            {
                St.tm += dt / Cfg.DayLen;
                if (St.tm >= 1f) { St.tm -= 1f; St.day++; Quests.Refill(); Pets.NewDay(); Weather.NewDay(); }
                float en = 1f - .06f * St.en;
                St.hun = Mathf.Max(0f, St.hun - .18f * dt * en);
                St.thi = Mathf.Max(0f, St.thi - .288f * dt * en);
            }
            Apply();
        }

        // закат во время финала
        void ApplyCut()
        {
            if (sun == null) return;
            Vector3 sd = new Vector3(-Mathf.Cos(.9f) * 60f, 16f, Mathf.Sin(.9f) * 60f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-sd);
            sun.intensity = 1f;
            sun.color = new Color(1f, .63f, .38f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f, .38f, .4f);
        }

        void Apply()
        {
            if (sun == null) return;
            float a = St.tm * 6.283f, h = Mathf.Sin(a), k = Mathf.Clamp01(h * 2f + .35f);
            Vector3 sd = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .95f, .35f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-sd);
            sun.intensity = 1.25f * k;
            sun.color = Color.Lerp(new Color(1f, .62f, .35f), new Color(1f, .95f, .86f), Mathf.Clamp01(h * 3f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(new Color(.03f, .04f, .09f), new Color(.55f, .62f, .75f), k);
            if (St.wx == 1) sun.intensity *= .55f; else if (St.wx == 2) sun.intensity *= .8f;
            if (Weather.FlashT > 0f) { sun.intensity += 2.5f; RenderSettings.ambientLight += new Color(.5f, .5f, .6f); }
        }
    }
}
