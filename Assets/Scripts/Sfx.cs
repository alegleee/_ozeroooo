using System.Collections.Generic;
using UnityEngine;

namespace Ozero
{
    // Звуки и музыка, синтезируются кодом при запуске (готовых файлов не нужно).
    // Набор звуков и мелодия повторяют браузерную версию.
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;

        readonly Dictionary<string, AudioClip[]> bank = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<int, AudioClip> pings = new Dictionary<int, AudioClip>();
        readonly Dictionary<int, AudioClip> notes = new Dictionary<int, AudioClip>();
        AudioSource[] pool, mus;
        int pi, mi;
        float lastDig, musT, bassN;
        public AudioClip RainLoop;

        // ---------- синтез ----------
        static float Wave(int type, double ph)
        {
            double x = ph - System.Math.Floor(ph);
            switch (type)
            {
                case 0: return (float)System.Math.Sin(6.283185307 * x);
                case 1: return (float)(4.0 * System.Math.Abs(x - .5) - 1.0);
                case 2: return (float)(2.0 * x - 1.0);
                default: return x < .5 ? 1f : -1f;
            }
        }

        // тон с быстрой атакой и экспоненциальным затуханием (как в браузере)
        static float[] Tone(float f, float dur, int type, float vol, int sr = SR)
        {
            int n = Mathf.Max(8, (int)(dur * sr));
            var a = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr, g;
                if (t < .02f) g = vol * t / .02f;
                else g = vol * Mathf.Pow(.0001f / vol, Mathf.Min(1f, (t - .02f) / Mathf.Max(.001f, dur - .02f)));
                a[i] = Wave(type, ph) * g;
                ph += f / (double)sr;
            }
            return a;
        }

        static float[] Glide(float f0, float f1, float dur, int type, float vol)
        {
            int n = Mathf.Max(8, (int)(dur * SR));
            var a = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, g;
                if (t < .02f) g = vol * t / .02f;
                else g = vol * Mathf.Pow(.0001f / vol, Mathf.Min(1f, (t - .02f) / Mathf.Max(.001f, dur - .02f)));
                float f = f0 * Mathf.Pow(f1 / f0, t / dur);
                a[i] = Wave(type, ph) * g;
                ph += f / (double)SR;
            }
            return a;
        }

        // шум с фильтром низких частот; decay: затухание
        static float[] Noise(float dur, float lowHz, float vol, bool decay = true, int sr = SR)
        {
            int n = Mathf.Max(8, (int)(dur * sr));
            var a = new float[n];
            float k = 1f - Mathf.Exp(-6.2832f * lowHz / sr), y = 0f;
            var rnd = new System.Random(lowHz.GetHashCode() ^ n);
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rnd.NextDouble() * 2.0 - 1.0);
                y += k * (x - y);
                a[i] = y * vol * (decay ? 1f - i / (float)n : 1f);
            }
            return a;
        }

        static void Add(float[] dst, float[] src, float delay)
        {
            int o = (int)(delay * SR);
            for (int i = 0; i < src.Length && o + i < dst.Length; i++) dst[o + i] += src[i];
        }

        static float[] Mix(float total, params object[] items)
        {
            // items: пары (float[] звук, float задержка)
            var d = new float[(int)(total * SR)];
            for (int i = 0; i + 1 < items.Length; i += 2) Add(d, (float[])items[i], (float)items[i + 1]);
            return d;
        }

        static AudioClip Clip(string name, float[] d, int sr = SR)
        {
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var c = AudioClip.Create(name, d.Length, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        void Reg(string k, params float[][] variants)
        {
            var a = new AudioClip[variants.Length];
            for (int i = 0; i < a.Length; i++) a[i] = Clip(k + i, variants[i]);
            bank[k] = a;
        }

        void Awake()
        {
            I = this;
            pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0f; }
            mus = new AudioSource[3];
            for (int i = 0; i < mus.Length; i++) { mus[i] = gameObject.AddComponent<AudioSource>(); mus[i].playOnAwake = false; mus[i].spatialBlend = 0f; mus[i].ignoreListenerPause = true; }

            Reg("step", Noise(.05f, 600f, .5f), Noise(.05f, 850f, .5f), Noise(.05f, 1100f, .5f));
            Reg("dig", Noise(.12f, 500f, .9f), Noise(.12f, 650f, .9f), Noise(.12f, 800f, .9f));
            Reg("sell", Mix(.6f, Tone(660f, .15f, 1, .25f), 0f, Tone(880f, .2f, 1, .25f), .1f, Tone(1320f, .3f, 1, .2f), .2f));
            Reg("buy", Mix(.4f, Tone(520f, .12f, 0, .25f), 0f, Tone(780f, .2f, 0, .25f), .08f));
            Reg("gem", Mix(.6f, Tone(1040f, .25f, 0, .2f), 0f, Tone(1320f, .25f, 0, .2f), .07f, Tone(1760f, .25f, 0, .2f), .14f));
            Reg("quest", Mix(.8f, Tone(523f, .3f, 1, .25f), 0f, Tone(659f, .3f, 1, .25f), .09f, Tone(784f, .3f, 1, .25f), .18f, Tone(1046f, .3f, 1, .25f), .27f));
            Reg("catch", Mix(.9f, Tone(784f, .3f, 1, .25f), 0f, Tone(988f, .3f, 1, .25f), .09f, Tone(1175f, .3f, 1, .25f), .18f, Tone(1568f, .4f, 1, .25f), .27f));
            Reg("coin", Mix(.4f, Tone(1568f, .1f, 0, .2f), 0f, Tone(2093f, .2f, 0, .25f), .08f));
            Reg("cast", Noise(.3f, 1400f, .6f));
            Reg("splash", Mix(.4f, Noise(.3f, 2500f, .7f), 0f, Tone(300f, .1f, 0, .15f), 0f));
            Reg("bite", Mix(.5f, Noise(.25f, 2500f, .7f), 0f, Tone(880f, .15f, 0, .3f), .05f));
            Reg("fail", Glide(400f, 150f, .4f, 2, .2f));
            Reg("pump", Noise(6f, 300f, .5f));
            Reg("thunder", Noise(1.8f, 180f, 2.2f));
            // голоса питомцев
            Reg("v_cat", Mix(.7f, Glide(750f, 520f, .4f, 1, .2f), 0f, Glide(520f, 680f, .25f, 1, .15f), .35f));
            Reg("v_dog", Mix(.5f, Glide(260f, 180f, .12f, 2, .2f), 0f, Glide(280f, 190f, .12f, 2, .2f), .22f));
            Reg("v_ham", Mix(.3f, Glide(2000f, 2600f, .08f, 0, .12f), 0f, Glide(2200f, 2800f, .08f, 0, .12f), .12f));
            Reg("v_bar", Mix(1.2f, Glide(110f, 70f, .7f, 2, .15f), 0f, Glide(60f, 45f, .6f, 1, .2f), .5f));

            RainLoop = Clip("rain", Noise(3f, 4000f, .5f, false));
        }

        AudioSource Src() { var s = pool[pi]; pi = (pi + 1) % pool.Length; return s; }

        // ---------- воспроизведение ----------
        public static void Play(string k, float vol = 1f)
        {
            if (I == null || Settings.SfxVol <= 0f) return;
            AudioClip[] a;
            if (!I.bank.TryGetValue(k, out a)) return;
            if (k == "dig") { if (Time.unscaledTime - I.lastDig < .11f) return; I.lastDig = Time.unscaledTime; }
            var s = I.Src();
            s.clip = a[Random.Range(0, a.Length)];
            s.volume = Mathf.Clamp01(Settings.SfxVol * vol);
            s.pitch = 1f;
            s.Play();
        }

        public static void Voice(string k) { Play("v_" + k); }

        // короткий тон для попаданий в мини-игре
        public static void Ping(float freq)
        {
            if (I == null || Settings.SfxVol <= 0f) return;
            int key = Mathf.RoundToInt(freq / 10f);
            AudioClip c;
            if (!I.pings.TryGetValue(key, out c)) { c = Clip("ping" + key, Tone(key * 10f, .09f, 0, .5f)); I.pings[key] = c; }
            var s = I.Src(); s.clip = c; s.volume = Settings.SfxVol; s.pitch = 1f; s.Play();
        }

        public static void Thunder(float vol = 1f) { Play("thunder", vol); }

        // ---------- музыка: пентатоника, ночью ниже ----------
        AudioClip Note(float freq, float dur)
        {
            int key = Mathf.RoundToInt(freq * 10f) + (int)(dur * 1000f);
            AudioClip c;
            if (!notes.TryGetValue(key, out c)) { c = Clip("note" + key, Tone(freq, dur, 0, 1f, 22050), 22050); notes[key] = c; }
            return c;
        }

        void Update()
        {
            musT -= Time.unscaledDeltaTime;
            if (musT > 0f) return;
            musT = 1.1f;
            if (Settings.MusVol <= 0f) return;
            int[] sc = { 0, 2, 4, 7, 9 };
            bool night = St.tm > .5f;
            int off = sc[Random.Range(0, 5)] + (night ? -5 : 0);
            float f = 196f * Mathf.Pow(2f, off / 12f) * (Random.value < .3f ? 2f : 1f);
            Tick(f, 2.4f, .09f);
            if (bassN++ % 4 == 0) Tick(f / 2f, 3.2f, .06f);
        }

        void Tick(float f, float dur, float gain)
        {
            var s = mus[mi]; mi = (mi + 1) % mus.Length;
            s.clip = Note(f, dur);
            s.volume = Mathf.Clamp01(gain * Settings.MusVol * 2.2f);
            s.Play();
        }
    }
}
