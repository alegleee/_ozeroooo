using System.Collections.Generic;
using UnityEngine;

namespace Ozero
{
    // Погода: ясно, дождь (гроза ночью), туман. Меняется каждое утро, как в браузерной версии.
    public class Weather : MonoBehaviour
    {
        public static Weather I;
        public static float FlashT;
        public Camera cam;

        ParticleSystem rain;
        AudioSource rainSrc;
        float lt = 10f;
        readonly List<float> thunder = new List<float>();

        public void Init(Camera c)
        {
            I = this; cam = c;
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.loop = true; main.startLifetime = .75f; main.startSpeed = 0f; main.startSize = .035f;
            main.startColor = new Color(.8f, .9f, 1f, .5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2000;
            var vel = rain.velocityOverLifetime;
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f); vel.y = new ParticleSystem.MinMaxCurve(-28f); vel.z = new ParticleSystem.MinMaxCurve(0f);
            var sh = rain.shape;
            sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 1f, 30f);
            var em = rain.emission; em.rateOverTime = 900f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 4f;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");   // в сборке Sprites/Default может отсутствовать
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null) r.material = new Material(shader);
            rain.Stop();

            rainSrc = gameObject.AddComponent<AudioSource>();
            rainSrc.clip = Sfx.I != null ? Sfx.I.RainLoop : null;
            rainSrc.loop = true; rainSrc.volume = 0f; rainSrc.spatialBlend = 0f; rainSrc.playOnAwake = false;
        }

        // новое утро: случайная погода
        public static void NewDay()
        {
            St.wx = Random.value < .5f ? 0 : (Random.value < .6f ? 1 : 2);
            if (I != null) I.Apply(true);
        }

        public void Apply(bool toast)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = St.wx == 2 ? 15f : 150f;
            RenderSettings.fogEndDistance = St.wx == 2 ? 150f : 520f;
            if (!toast) return;
            if (St.wx == 1) St.Say("Начался дождь: земля дороже, ходить труднее", 4f);
            else if (St.wx == 2) St.Say("День с туманом", 3f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (FlashT > 0f) FlashT -= dt;

            // цвет тумана: под цвет неба
            float k = Mathf.Clamp01(Mathf.Sin(St.tm * 6.283f) * 2f + .35f);
            Color day = St.wx == 0 ? new Color(.72f, .82f, .95f) : new Color(.6f, .64f, .7f);
            Color fc = Color.Lerp(new Color(.03f, .04f, .08f), day, k);
            if (St.ph == "cut") fc = new Color(.95f, .6f, .45f);
            if (FlashT > 0f) fc += new Color(.4f, .4f, .5f);
            RenderSettings.fogColor = fc;

            bool raining = St.wx == 1 && St.ph != "cut" && !St.menu;
            if (raining && !rain.isPlaying) rain.Play();
            if (!raining && rain.isPlaying) rain.Stop();
            if (cam != null) rain.transform.position = cam.transform.position + Vector3.up * 14f;

            if (rainSrc != null)
            {
                if (rainSrc.clip == null && Sfx.I != null) rainSrc.clip = Sfx.I.RainLoop;
                float target = raining ? .22f * Settings.SfxVol : 0f;
                rainSrc.volume = Mathf.MoveTowards(rainSrc.volume, target, dt * .5f);
                if (rainSrc.clip != null)
                {
                    if (rainSrc.volume > .001f && !rainSrc.isPlaying) rainSrc.Play();
                    else if (rainSrc.volume <= .001f && rainSrc.isPlaying) rainSrc.Pause();
                }
            }

            // гроза: только ночью во время дождя
            if (raining && St.tm > .55f && St.tm < .97f)
            {
                lt -= dt;
                if (lt <= 0f) { lt = 8f + Random.value * 17f; FlashT = .14f; thunder.Add(.5f + Random.value * 1.5f); }
            }
            for (int i = thunder.Count - 1; i >= 0; i--)
            {
                thunder[i] -= dt;
                if (thunder[i] <= 0f) { thunder.RemoveAt(i); Sfx.Thunder(.9f); }
            }
        }
    }
}
