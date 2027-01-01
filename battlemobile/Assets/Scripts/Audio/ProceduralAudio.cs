using System;
using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 程序化音效合成：枪声、换弹、命中、爆炸、烟雾、风声、飞机引擎等全部由代码生成，
    /// 不依赖任何外部音频文件。
    /// </summary>
    public static class ProceduralAudio
    {
        const int SampleRate = 44100;
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        static AudioClip Build(string name, float seconds, Func<float, float, float> fn)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var data = new float[count];
            var rng = new System.Random(name.GetHashCode());
            float peak = 0.0001f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                float v = fn(t, n);
                data[i] = v;
                float a = Mathf.Abs(v);
                if (a > peak) peak = a;
            }
            // 归一化到 0.85 峰值
            float norm = 0.85f / peak;
            for (int i = 0; i < count; i++) data[i] *= norm;

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Get(string id)
        {
            if (Cache.TryGetValue(id, out var c) && c != null) return c;
            c = Make(id);
            if (c != null) Cache[id] = c;
            return c;
        }

        static AudioClip Make(string id)
        {
            switch (id)
            {
                case "shot_ar":
                    return Build(id, 0.22f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 26f);
                        float thump = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 34f);
                        float crack = n * Mathf.Exp(-t * 90f);
                        return (n * 0.55f + crack * 0.8f + thump * 0.9f) * env;
                    });
                case "shot_smg":
                    return Build(id, 0.16f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 34f);
                        float thump = Mathf.Sin(2f * Mathf.PI * 130f * t) * Mathf.Exp(-t * 45f);
                        return (n * 0.6f + thump * 0.7f) * env;
                    });
                case "shot_shotgun":
                    return Build(id, 0.42f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 12f);
                        float thump = Mathf.Sin(2f * Mathf.PI * 62f * t) * Mathf.Exp(-t * 16f);
                        return (n * 0.7f + thump * 1.1f) * env;
                    });
                case "shot_sniper":
                    return Build(id, 0.55f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 9f);
                        float crack = n * Mathf.Exp(-t * 120f);
                        float thump = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 12f);
                        return (n * 0.5f + crack * 1.0f + thump * 1.2f) * env;
                    });
                case "shot_pistol":
                    return Build(id, 0.15f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 38f);
                        return (n * 0.7f + Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-t * 55f) * 0.7f) * env;
                    });
                case "reload":
                    return Build(id, 0.35f, (t, n) =>
                    {
                        float click = Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-t * 60f) * 0.6f;
                        float slide = n * Mathf.Exp(-Mathf.Abs(t - 0.14f) * 90f) * 0.5f;
                        return click + slide;
                    });
                case "reload_done":
                    return Build(id, 0.3f, (t, n) =>
                    {
                        float c1 = Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-t * 55f) * 0.7f;
                        float c2 = Mathf.Sin(2f * Mathf.PI * 340f * t) * Mathf.Exp(-t * 40f) * 0.6f;
                        return c1 + c2 + n * Mathf.Exp(-t * 110f) * 0.5f;
                    });
                case "empty":
                    return Build(id, 0.1f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 120f) * 0.7f + n * Mathf.Exp(-t * 200f) * 0.3f);
                case "equip":
                    return Build(id, 0.28f, (t, n) =>
                        n * Mathf.Exp(-t * 26f) * 0.5f + Mathf.Sin(2f * Mathf.PI * 420f * t) * Mathf.Exp(-t * 40f) * 0.5f);
                case "hit":
                    return Build(id, 0.12f, (t, n) =>
                        n * Mathf.Exp(-t * 70f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 220f * t) * Mathf.Exp(-t * 55f) * 0.7f);
                case "hit_body":
                    return Build(id, 0.08f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 1100f * t) * Mathf.Exp(-t * 90f) * 0.8f);
                case "hit_head":
                    return Build(id, 0.14f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 1700f * t) * Mathf.Exp(-t * 60f) * 0.8f +
                        Mathf.Sin(2f * Mathf.PI * 2500f * t) * Mathf.Exp(-t * 80f) * 0.4f);
                case "explosion":
                    return Build(id, 1.3f, (t, n) =>
                    {
                        float env = Mathf.Exp(-t * 3.2f);
                        float low = Mathf.Sin(2f * Mathf.PI * 38f * t) * Mathf.Exp(-t * 4.5f);
                        float mid = n * Mathf.Exp(-t * 5.5f);
                        return (low * 1.3f + mid * 0.9f + n * Mathf.Exp(-t * 60f) * 0.7f) * env;
                    });
                case "smoke":
                    return Build(id, 2.4f, (t, n) =>
                    {
                        float env = Mathf.Clamp01(t * 14f) * Mathf.Exp(-t * 1.1f);
                        return n * env * 0.55f;
                    });
                case "throw":
                case "throw_whoosh":
                    return Build(id, 0.3f, (t, n) =>
                        n * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI) * 0.5f * (1f - t * 1.5f));
                case "heal":
                    return Build(id, 0.5f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 8f) * 0.3f + n * Mathf.Exp(-t * 30f) * 0.2f);
                case "heal_done":
                    return Build(id, 0.45f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * (620f + t * 900f) * t) * Mathf.Exp(-t * 7f) * 0.5f);
                case "pickup":
                    return Build(id, 0.14f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 40f) * 0.5f + n * Mathf.Exp(-t * 120f) * 0.2f);
                case "land":
                    return Build(id, 0.3f, (t, n) =>
                        (Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.9f + n * 0.4f) * Mathf.Exp(-t * 18f));
                case "cloth":
                    return Build(id, 0.18f, (t, n) => n * Mathf.Exp(-t * 22f) * 0.35f);
                case "parachute":
                    return Build(id, 0.9f, (t, n) =>
                    {
                        float env = Mathf.Clamp01(t * 4f) * Mathf.Exp(-t * 3.5f);
                        return (n * 0.7f + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.4f) * env;
                    });
                case "click":
                    return Build(id, 0.07f, (t, n) =>
                        Mathf.Sin(2f * Mathf.PI * 1200f * t) * Mathf.Exp(-t * 130f) * 0.6f);
                case "plane_loop":
                    return Build(id, 2.0f, (t, n) =>
                    {
                        float hum = Mathf.Sin(2f * Mathf.PI * 62f * t) * 0.35f
                                    + Mathf.Sin(2f * Mathf.PI * 124f * t) * 0.18f
                                    + Mathf.Sin(2f * Mathf.PI * 186f * t) * 0.08f;
                        return hum + n * 0.16f;
                    });
                case "wind_loop":
                    return Build(id, 2.0f, (t, n) =>
                    {
                        float slow = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                        return n * 0.5f * slow;
                    });
            }
            return null;
        }
    }
}
