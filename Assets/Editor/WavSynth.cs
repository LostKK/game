using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>程序化音频合成：枪声/命中/僵尸/爆炸/UI/背景音乐，输出 16bit WAV。</summary>
    public static class WavSynth
    {
        const int SR = 44100;

        public static void GenerateAll(string folder)
        {
            Directory.CreateDirectory(folder);
            Write(folder + "/shot_pistol.wav", Gunshot(0.12f, 900f, 0.9f));
            Write(folder + "/shot_phone.wav", PhoneClick());
            Write(folder + "/shot_smg.wav", Gunshot(0.07f, 1200f, 0.7f));
            Write(folder + "/shot_rifle.wav", Gunshot(0.15f, 700f, 1f));
            Write(folder + "/shot_shotgun.wav", Gunshot(0.32f, 350f, 1.3f));
            Write(folder + "/shot_lmg.wav", Gunshot(0.09f, 800f, 0.85f));
            Write(folder + "/shot_sniper.wav", Gunshot(0.45f, 500f, 1.4f));
            Write(folder + "/shot_minigun.wav", Gunshot(0.05f, 1100f, 0.6f));
            Write(folder + "/shot_vulcan.wav", Gunshot(0.09f, 500f, 1.1f));
            Write(folder + "/shot_flame.wav", Flame());
            Write(folder + "/shot_freeze.wav", Zap(0.16f, 2400f, 600f));
            Write(folder + "/shot_grenade.wav", Gunshot(0.2f, 300f, 0.8f));
            Write(folder + "/shot_laser.wav", Zap(0.13f, 1800f, 300f));
            Write(folder + "/reload.wav", Reload());
            Write(folder + "/switch.wav", Blip(660f, 0.07f));
            Write(folder + "/click.wav", Blip(880f, 0.05f));
            Write(folder + "/hit_flesh.wav", Thud(0.09f, 220f));
            Write(folder + "/hit_head.wav", Thud(0.11f, 420f));
            Write(folder + "/zombie_die.wav", Groan());
            Write(folder + "/stun.wav", Stun());
            Write(folder + "/explosion.wav", Explosion());
            Write(folder + "/house_hit.wav", Thud(0.14f, 160f));
            Write(folder + "/wave_start.wav", Horn());
            Write(folder + "/level_win.wav", Arpeggio(new[] { 523f, 659f, 784f, 1047f }, 0.14f));
            Write(folder + "/level_lose.wav", Arpeggio(new[] { 392f, 370f, 349f, 330f }, 0.3f));
            Write(folder + "/spin.wav", Spin());
            Write(folder + "/music.wav", Music());
            AssetDatabase.Refresh();
        }

        static float[] Gunshot(float dur, float cutoff, float gain)
        {
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new System.Random(42);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Exp(-t * 9f);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * Mathf.Clamp01(cutoff / 4000f);
                float thump = Mathf.Sin(2 * Mathf.PI * (90 + 60 * (1 - t)) * i / (float)SR) * Mathf.Exp(-t * 12f);
                d[i] = Mathf.Clamp((lp * env + thump * 0.8f) * gain, -1, 1);
            }
            return d;
        }

        static float[] PhoneClick()
        {
            int n = SR / 5;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float a = (t < 0.02f || (t > 0.08f && t < 0.1f)) ? 1f : 0f;
                d[i] = a * Mathf.Sin(2 * Mathf.PI * 3200 * t) * Mathf.Exp(-((t % 0.08f) * 300f));
            }
            return d;
        }

        static float[] Flame()
        {
            int n = SR / 2;
            var d = new float[n];
            var rng = new System.Random(7);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.12f;
                d[i] = lp * 0.9f * (0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * 7 * i / (float)SR));
            }
            return d;
        }

        static float[] Zap(float dur, float f0, float f1)
        {
            int n = (int)(SR * dur);
            var d = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2 * Mathf.PI * f / SR;
                d[i] = Mathf.Sign(Mathf.Sin(phase)) * Mathf.Exp(-t * 5f) * 0.5f;
            }
            return d;
        }

        static float[] Reload()
        {
            int n = (int)(SR * 0.45f);
            var d = new float[n];
            var rng = new System.Random(17);
            foreach (float tc in new[] { 0.02f, 0.18f, 0.34f })
                for (int i = 0; i < (int)(SR * 0.04f); i++)
                {
                    int idx = (int)(tc * SR) + i;
                    if (idx < n)
                        d[idx] += (Mathf.Sin(2 * Mathf.PI * 1400 * i / (float)SR) * 0.5f
                                 + (float)(rng.NextDouble() * 2 - 1) * 0.4f) * Mathf.Exp(-(float)i / (SR * 0.04f) * 7f);
                }
            return d;
        }

        static float[] Blip(float freq, float dur)
        {
            int n = (int)(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
                d[i] = Mathf.Sin(2 * Mathf.PI * freq * i / (float)SR) * Mathf.Exp(-(float)i / n * 8f) * 0.5f;
            return d;
        }

        static float[] Thud(float dur, float freq)
        {
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                d[i] = (Mathf.Sin(2 * Mathf.PI * freq * i / (float)SR) * 0.7f + (float)(rng.NextDouble() * 2 - 1) * 0.3f)
                     * Mathf.Exp(-t * 10f);
            }
            return d;
        }

        static float[] Groan()
        {
            int n = (int)(SR * 0.7f);
            var d = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(180, 60, t) * (1 + 0.06f * Mathf.Sin(2 * Mathf.PI * 9 * t));
                phase += 2 * Mathf.PI * f / SR;
                float saw = 2f * (phase / (2 * Mathf.PI) % 1f) - 1f;
                d[i] = saw * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 3f)) * 0.5f;
            }
            return d;
        }

        static float[] Stun()
        {
            int n = (int)(SR * 0.35f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(2 * Mathf.PI * (700 + 300 * Mathf.Sin(2 * Mathf.PI * 18 * t)) * t) * Mathf.Exp(-t * 6f) * 0.4f;
            }
            return d;
        }

        static float[] Explosion()
        {
            int n = (int)(SR * 0.9f);
            var d = new float[n];
            var rng = new System.Random(11);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.08f;
                float sub = Mathf.Sin(2 * Mathf.PI * 45 * i / (float)SR);
                d[i] = Mathf.Clamp((lp * 1.2f + sub * 0.7f) * Mathf.Exp(-t * 4.5f), -1, 1);
            }
            return d;
        }

        static float[] Horn()
        {
            int n = (int)(SR * 0.55f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                d[i] = (Mathf.Sin(2 * Mathf.PI * 220 * t) + Mathf.Sin(2 * Mathf.PI * 277 * t) * 0.6f)
                     * Mathf.Min(1, t * 20f) * Mathf.Exp(-t * 3f) * 0.35f;
            }
            return d;
        }

        static float[] Arpeggio(float[] freqs, float note)
        {
            int n = (int)(SR * note * freqs.Length) + SR / 2;
            var d = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = (int)(SR * note * k);
                int len = (int)(SR * note * 1.6f);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / len;
                    d[start + i] += Mathf.Sin(2 * Mathf.PI * freqs[k] * i / (float)SR) * Mathf.Exp(-t * 4f) * 0.3f;
                }
            }
            return d;
        }

        static float[] Spin()
        {
            int n = (int)(SR * 0.5f);
            var d = new float[n];
            var rng = new System.Random(5);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * Mathf.Lerp(0.05f, 0.4f, t);
                d[i] = lp * 0.5f;
            }
            return d;
        }

        static float[] Music()
        {
            // 欢快 8-bit 循环：C-G-Am-F 和弦 + 五声音阶旋律 + 噪声鼓点
            float bpm = 112, beat = 60f / bpm;
            int bars = 8;
            int n = (int)(SR * beat * 4 * bars);
            var d = new float[n];
            float[][] chords = {
                new[]{261.6f,329.6f,392f}, new[]{196f,246.9f,392f},
                new[]{220f,261.6f,329.6f}, new[]{174.6f,220f,349.2f} };
            float[] penta = { 523f, 587f, 659f, 784f, 880f, 1047f };
            var rng = new System.Random(1234);
            for (int b = 0; b < bars * 4; b++)
            {
                var chord = chords[(b / 4) % 4];
                int start = (int)(b * beat * SR);
                // 贝斯
                AddTone(d, start, (int)(beat * SR * 0.9f), chord[0] / 2, 0.22f, 0);
                // 和弦垫
                foreach (var f in chord) AddTone(d, start, (int)(beat * SR), f, 0.06f, 1);
                // 鼓点：每拍噪声
                AddNoise(d, start, (int)(0.05f * SR), b % 2 == 0 ? 0.25f : 0.12f);
                // 旋律（八分音符）
                if (rng.NextDouble() < 0.8)
                    AddTone(d, start, (int)(beat * SR * 0.45f), penta[rng.Next(penta.Length)], 0.12f, 2);
                if (rng.NextDouble() < 0.5)
                    AddTone(d, start + (int)(beat * SR * 0.5f), (int)(beat * SR * 0.4f), penta[rng.Next(penta.Length)], 0.1f, 2);
            }
            // 循环尾部淡入淡出交叉
            int fade = SR / 4;
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                d[i] = d[i] * a + d[n - fade + i] * (1 - a);
            }
            Array.Resize(ref d, n - fade);
            return d;
        }

        static void AddTone(float[] d, int start, int len, float freq, float vol, int wave)
        {
            for (int i = 0; i < len && start + i < d.Length; i++)
            {
                float t = (float)i / len;
                float ph = 2 * Mathf.PI * freq * i / (float)SR;
                float v = wave == 0 ? Mathf.Sin(ph)
                        : wave == 1 ? Mathf.Sign(Mathf.Sin(ph)) * 0.6f
                        : 2f * (ph / (2 * Mathf.PI) % 1f) - 1f;
                d[start + i] += v * vol * Mathf.Exp(-t * 2.5f);
            }
        }

        static void AddNoise(float[] d, int start, int len, float vol)
        {
            var rng = new System.Random(start);
            for (int i = 0; i < len && start + i < d.Length; i++)
                d[start + i] += (float)(rng.NextDouble() * 2 - 1) * vol * Mathf.Exp(-(float)i / len * 6f);
        }

        // ---------- WAV ----------
        static void Write(string path, float[] samples)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataLen = samples.Length * 2;
                w.Write("RIFF".ToCharArray());
                w.Write(36 + dataLen);
                w.Write("WAVE".ToCharArray());
                w.Write("fmt ".ToCharArray());
                w.Write(16);
                w.Write((short)1);          // PCM
                w.Write((short)1);          // mono
                w.Write(SR);
                w.Write(SR * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write("data".ToCharArray());
                w.Write(dataLen);
                foreach (var s in samples)
                    w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32760));
            }
        }
    }
}
