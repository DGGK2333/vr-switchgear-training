using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 程序化合成训练音效并存成 WAV 资产。工程里没有一条自己的音频，靠代码生成，
    /// 于是没有外部素材依赖、体积可控、每条都能按需要调参数重出。
    ///
    /// 全部是确定性的：固定随机种子，重跑得到同一条波形。
    /// 已存在的文件默认不覆盖（菜单里另有"强制重生成"）。
    /// </summary>
    public static class AudioBankBuilder
    {
        private const int SampleRate = 44100;
        private const string AudioDir = "Assets/TrainingData/Audio";

        /// <summary>点位 → 文件名</summary>
        public static readonly Dictionary<SfxCue, string> FileNames = new Dictionary<SfxCue, string>
        {
            { SfxCue.BreakerOff,   "SFX_Breaker_Off" },
            { SfxCue.BreakerOn,    "SFX_Breaker_On" },
            { SfxCue.DoorOpen,     "SFX_Door_Open" },
            { SfxCue.DoorClose,    "SFX_Door_Close" },
            { SfxCue.TagHang,      "SFX_Tag_Hang" },
            { SfxCue.TagTake,      "SFX_Tag_Take" },
            { SfxCue.VerifyBeep,   "SFX_Verify_Beep" },
            { SfxCue.StepComplete, "SFX_Step_Complete" },
            { SfxCue.Violation,    "SFX_Violation" },
            { SfxCue.Fail,         "SFX_Fail" },
            { SfxCue.Click,        "SFX_Click" },
            { SfxCue.Restart,      "SFX_Restart" },
            { SfxCue.Finish,       "SFX_Finish" },
            { SfxCue.Ambient,      "SFX_Ambient_Hum" }
        };

        [MenuItem("VR Training/生成音效资源（程序化合成）", priority = 5)]
        public static void GenerateMissing()
        {
            var dict = EnsureAll(false);
            Debug.Log($"[Audio] 音效资源就绪，共 {dict.Count} 条（已存在的跳过）。");
        }

        [MenuItem("VR Training/强制重生成全部音效", priority = 6)]
        public static void RegenerateAll()
        {
            var dict = EnsureAll(true);
            Debug.Log($"[Audio] 已强制重生成 {dict.Count} 条音效。");
        }

        /// <summary>补齐缺失音效并返回全部点位对应的 clip</summary>
        public static Dictionary<SfxCue, AudioClip> EnsureAll(bool force)
        {
            EnsureFolder(AudioDir);
            var result = new Dictionary<SfxCue, AudioClip>();

            foreach (var kv in FileNames)
            {
                string path = $"{AudioDir}/{kv.Value}.wav";
                bool exists = File.Exists(path);

                if (force || !exists)
                {
                    float[] samples = Synthesize(kv.Key);
                    WriteMonoWav(path, samples);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    ConfigureImporter(path, kv.Key == SfxCue.Ambient);
                }

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) Debug.LogWarning($"[Audio] 导入失败：{path}");
                else result[kv.Key] = clip;
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        // ==================== 波形 ====================

        private static float[] Synthesize(SfxCue cue)
        {
            var rng = new Rng((uint)(1000 + (int)cue * 7919));
            switch (cue)
            {
                case SfxCue.BreakerOff:   return BreakerOff(ref rng);
                case SfxCue.BreakerOn:    return BreakerOn(ref rng);
                case SfxCue.DoorOpen:     return DoorOpen(ref rng);
                case SfxCue.DoorClose:    return DoorClose(ref rng);
                case SfxCue.TagHang:      return TagHang(ref rng);
                case SfxCue.TagTake:      return TagTake(ref rng);
                case SfxCue.VerifyBeep:   return VerifyBeep();
                case SfxCue.StepComplete: return StepComplete();
                case SfxCue.Violation:    return Violation(ref rng);
                case SfxCue.Fail:         return Fail(ref rng);
                case SfxCue.Click:        return Click(ref rng);
                case SfxCue.Restart:      return Restart(ref rng);
                case SfxCue.Finish:       return Finish();
                case SfxCue.Ambient:      return Ambient(ref rng);
            }
            return new float[SampleRate / 10];
        }

        /// <summary>拉闸：低频闷响 + 金属撞击 + 电弧滋啦。重、有分量。</summary>
        private static float[] BreakerOff(ref Rng rng)
        {
            var buf = New(0.62f);

            // 机构弹簧释放的闷响
            AddSine(buf, 0, Ms(180), 98f, 48f, 0.85f, 0.10f, 1f);
            // 触头撞击
            AddNoise(buf, 0, Ms(14), 0.95f, 0.010f, 1800f, 12000f, ref rng);
            // 金属余振
            AddSine(buf, Ms(2), Ms(150), 1640f, 1580f, 0.20f, 0.055f);
            AddSine(buf, Ms(2), Ms(120), 2480f, 2440f, 0.13f, 0.040f);
            AddSine(buf, Ms(2), Ms(90), 3910f, 3860f, 0.08f, 0.028f);
            // 电弧：三次窄脉冲
            AddNoise(buf, Ms(58), Ms(9), 0.35f, 0.006f, 5200f, 16000f, ref rng);
            AddNoise(buf, Ms(96), Ms(7), 0.22f, 0.005f, 6200f, 16000f, ref rng);
            AddNoise(buf, Ms(128), Ms(6), 0.14f, 0.004f, 7000f, 16000f, ref rng);

            FadeEdges(buf, 3f);
            return Finish(buf, -9f);
        }

        /// <summary>合闸：只有清脆的一声，能量比拉闸小。</summary>
        private static float[] BreakerOn(ref Rng rng)
        {
            var buf = New(0.34f);

            AddSine(buf, 0, Ms(90), 120f, 72f, 0.42f, 0.055f, 1f);
            AddNoise(buf, 0, Ms(11), 0.80f, 0.008f, 2200f, 13000f, ref rng);
            AddSine(buf, Ms(1), Ms(110), 1720f, 1690f, 0.16f, 0.045f);
            AddSine(buf, Ms(1), Ms(80), 2650f, 2610f, 0.09f, 0.030f);

            FadeEdges(buf, 3f);
            return Finish(buf, -12f);
        }

        /// <summary>开门：铰链摩擦的吱呀，带低频门板呻吟。</summary>
        private static float[] DoorOpen(ref Rng rng)
        {
            var buf = New(0.70f);

            // 摩擦：带通噪声 + 12Hz 粗糙度调制
            int count = Ms(560);
            var friction = new float[count];
            AddNoise(friction, 0, count, 1f, 2f, 520f, 2100f, ref rng);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float rough = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 12.5f * t);
                float rough2 = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 37f * t);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.56f));
                friction[i] *= rough * rough2 * env * 0.55f;
            }
            Add(buf, friction, Ms(20));

            // 门板低吟
            AddSine(buf, Ms(30), Ms(420), 132f, 118f, 0.18f, 0.28f);

            // 开到位的轻撞
            AddNoise(buf, Ms(560), Ms(16), 0.30f, 0.014f, 900f, 6000f, ref rng);

            FadeEdges(buf, 6f);
            return Finish(buf, -16f);
        }

        /// <summary>关门：闷响 + 锁舌的双段咔哒。</summary>
        private static float[] DoorClose(ref Rng rng)
        {
            var buf = New(0.50f);

            AddSine(buf, 0, Ms(140), 112f, 62f, 0.80f, 0.075f, 1f);
            AddNoise(buf, 0, Ms(12), 0.55f, 0.009f, 700f, 8000f, ref rng);
            // 锁舌
            AddNoise(buf, Ms(72), Ms(10), 0.55f, 0.007f, 2600f, 14000f, ref rng);
            AddNoise(buf, Ms(108), Ms(8), 0.34f, 0.006f, 3400f, 14000f, ref rng);
            AddSine(buf, Ms(74), Ms(60), 2300f, 2260f, 0.10f, 0.020f);

            FadeEdges(buf, 3f);
            return Finish(buf, -11f);
        }

        /// <summary>挂牌入钩：金属片碰挂钩，短促 + 薄片余响。</summary>
        private static float[] TagHang(ref Rng rng)
        {
            var buf = New(0.36f);

            AddNoise(buf, 0, Ms(9), 0.70f, 0.006f, 3200f, 15000f, ref rng);
            AddNoise(buf, Ms(46), Ms(8), 0.42f, 0.005f, 4200f, 15000f, ref rng);
            AddSine(buf, Ms(1), Ms(160), 3120f, 3080f, 0.14f, 0.065f);
            AddSine(buf, Ms(4), Ms(120), 4380f, 4330f, 0.09f, 0.045f);
            AddSine(buf, Ms(48), Ms(100), 2860f, 2830f, 0.06f, 0.040f);

            FadeEdges(buf, 2f);
            return Finish(buf, -13f);
        }

        /// <summary>摘牌：一声轻碰。</summary>
        private static float[] TagTake(ref Rng rng)
        {
            var buf = New(0.20f);

            AddNoise(buf, 0, Ms(8), 0.60f, 0.005f, 3600f, 15000f, ref rng);
            AddSine(buf, Ms(1), Ms(90), 3300f, 3260f, 0.10f, 0.030f);

            FadeEdges(buf, 2f);
            return Finish(buf, -16f);
        }

        /// <summary>验电蜂鸣：万用表的方波味，短。</summary>
        private static float[] VerifyBeep()
        {
            var buf = New(0.20f);
            int start = Ms(6);
            int count = Ms(128);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(i / (float)Ms(4)) * Mathf.Clamp01((count - i) / (float)Ms(24));
                float s = Mathf.Sin(2f * Mathf.PI * 1046f * t) + 0.22f * Mathf.Sin(2f * Mathf.PI * 2092f * t);
                buf[start + i] = Tanh(s * 1.6f) * env * 0.42f;
            }

            FadeEdges(buf, 2f);
            return Finish(buf, -13f);
        }

        /// <summary>步骤完成：C5-E5-G5 上行小铃，克制不吵。</summary>
        private static float[] StepComplete()
        {
            var buf = New(0.62f);
            Bell(buf, Ms(0), 523.25f, 0.30f);
            Bell(buf, Ms(58), 659.25f, 0.26f);
            Bell(buf, Ms(116), 783.99f, 0.22f);
            FadeEdges(buf, 3f);
            return Finish(buf, -16f);
        }

        /// <summary>训练结束：更高更长的三音，明确"收工"。</summary>
        private static float[] Finish()
        {
            var buf = New(1.10f);
            Bell(buf, Ms(0), 659.25f, 0.26f);
            Bell(buf, Ms(90), 783.99f, 0.24f);
            Bell(buf, Ms(180), 1046.5f, 0.34f);
            FadeEdges(buf, 6f);
            return Finish(buf, -13f);
        }

        /// <summary>违规：低频锯齿两声，带明显"错"的情绪。</summary>
        private static float[] Violation(ref Rng rng)
        {
            var buf = New(0.62f);
            int n = buf.Length;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                // 9Hz 门控：两组短促的嗡
                float gate = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 6.5f * t)) > 0.25f ? 1f : 0.12f;
                float env = Mathf.Clamp01((n - i) / (float)Ms(40));
                float saw = Saw(116f * t) * 0.55f + Saw(155f * t) * 0.30f + Saw(58f * t) * 0.35f;
                buf[i] += Tanh(saw * 1.5f) * gate * env * 0.5f;
            }

            var dirt = new float[n];
            AddNoise(dirt, 0, n, 1f, 2f, 200f, 2500f, ref rng);
            for (int i = 0; i < n; i++) buf[i] += dirt[i] * 0.10f * Mathf.Clamp01((n - i) / (float)Ms(40));

            FadeEdges(buf, 4f);
            return Finish(buf, -16f);
        }

        /// <summary>严重违规：两遍下行双音警报。</summary>
        private static float[] Fail(ref Rng rng)
        {
            var buf = New(1.20f);

            for (int k = 0; k < 2; k++)
            {
                int start = Ms(20 + k * 520);
                int count = Ms(420);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)SampleRate;
                    float f = Mathf.Lerp(900f, 430f, (float)i / count);
                    float env = Mathf.Clamp01(i / (float)Ms(12)) * Mathf.Clamp01((count - i) / (float)Ms(60));
                    float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.55f;
                    float sub = Mathf.Sin(2f * Mathf.PI * f * 0.5f * t) * 0.35f;
                    buf[start + i] += (square + sub) * env * 0.45f;
                }
            }

            FadeEdges(buf, 6f);
            return Finish(buf, -13f);
        }

        /// <summary>通用点击。</summary>
        private static float[] Click(ref Rng rng)
        {
            var buf = New(0.08f);
            AddNoise(buf, 0, Ms(5), 0.75f, 0.004f, 4000f, 16000f, ref rng);
            AddSine(buf, 0, Ms(40), 980f, 900f, 0.22f, 0.012f);
            FadeEdges(buf, 1.5f);
            return Finish(buf, -18f);
        }

        /// <summary>重新开始：机械复位 + 上行气流。</summary>
        private static float[] Restart(ref Rng rng)
        {
            var buf = New(0.55f);
            int n = buf.Length;

            AddNoise(buf, Ms(6), Ms(6), 0.6f, 0.005f, 2500f, 15000f, ref rng);

            var air = new float[Ms(340)];
            AddNoise(air, 0, air.Length, 1f, 2f, 300f, 3200f, ref rng);
            for (int i = 0; i < air.Length; i++)
            {
                float t = i / (float)air.Length;
                air[i] *= Mathf.Pow(t, 1.6f) * 0.28f;
            }
            Add(buf, air, Ms(60));

            AddSine(buf, Ms(320), Ms(150), 300f, 620f, 0.16f, 0.10f);
            FadeEdges(buf, 4f);
            return Finish(buf, -17f);
        }

        /// <summary>
        /// 车间底噪：50Hz 电气嗡 + 100/150Hz 谐波 + 周期性粉噪房间声。
        /// 4 秒长度，所有分量都是 0.25Hz 的整数倍，首尾严格衔接，循环无爆音。
        /// </summary>
        private static float[] Ambient(ref Rng rng)
        {
            const float seconds = 4f;
            int n = (int)(seconds * SampleRate);
            var buf = new float[n];

            // 周期正弦（相位由种子定）
            AddLoopTone(buf, 50f, 0.055f, 0.25f, ref rng);
            AddLoopTone(buf, 100f, 0.030f, 0.40f, ref rng);
            AddLoopTone(buf, 150f, 0.016f, 0.60f, ref rng);
            AddLoopTone(buf, 250f, 0.010f, 0.90f, ref rng);
            AddLoopTone(buf, 350f, 0.006f, 1.30f, ref rng);

            // 房间噪声：白噪 → 带通 → 用"多出来的尾巴"填进开头，环回时首尾严丝合缝。
            // 只把尾部淡进开头是不行的：环回点两侧仍然没有相关性，照样"咔"一声。
            int fade = Ms(400);
            var noise = new float[n + fade];
            AddNoise(noise, 0, noise.Length, 1f, 2f, 60f, 5200f, ref rng);

            for (int i = 0; i < n; i++)
            {
                float v = noise[i];
                if (i < fade)
                {
                    float k = i / (float)fade;
                    v = noise[n + i] * (1f - k) + noise[i] * k;
                }
                buf[i] += v * 0.10f;
            }

            // 0.25Hz 极慢呼吸
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                buf[i] *= 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
            }

            return Finish(buf, -26f);
        }

        // ==================== DSP 基元 ====================

        private struct Rng
        {
            private uint state;

            public Rng(uint seed)
            {
                state = seed == 0 ? 0x9E3779B9u : seed;
            }

            public float Bipolar()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state & 0xFFFFFF) / (float)0x7FFFFF - 1f;
            }
        }

        private static int Ms(float ms) => Mathf.Max(1, Mathf.RoundToInt(ms * SampleRate / 1000f));

        private static float[] New(float seconds) => new float[Ms(seconds * 1000f)];

        private static float Saw(float t) => 2f * (t - Mathf.Floor(t + 0.5f));

        private static float Tanh(float v) => (float)System.Math.Tanh(v);

        /// <summary>按指数衰减叠加扫频正弦（f0 → f1）。</summary>
        private static void AddSine(float[] buf, int start, int count, float f0, float f1, float amp, float tau,
            float attackMs = 3f)
        {
            int attack = Ms(attackMs);
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                int idx = start + i;
                if (idx >= buf.Length) break;

                float k = i / (float)count;
                float f = Mathf.Lerp(f0, f1, k * k);
                phase += 2f * Mathf.PI * f / SampleRate;

                float env = Mathf.Exp(-i / (float)Ms(tau));
                if (attack > 0) env *= Mathf.Clamp01(i / (float)attack);
                buf[idx] += Mathf.Sin(phase) * env * amp;
            }
        }

        /// <summary>带通噪声脉冲。hp/lp 是二阶 biquad 的近似包络值。</summary>
        private static void AddNoise(float[] buf, int start, int count, float amp, float tau,
            float hpHz, float lpHz, ref Rng rng)
        {
            float lowState = 0f;
            float highState = 0f;
            float lowCoeff = 1f - Mathf.Exp(-2f * Mathf.PI * lpHz / SampleRate);
            float highCoeff = 1f - Mathf.Exp(-2f * Mathf.PI * hpHz / SampleRate);

            for (int i = 0; i < count; i++)
            {
                int idx = start + i;
                if (idx >= buf.Length) break;

                float white = rng.Bipolar();
                lowState += lowCoeff * (white - lowState);

                float cut = lowState - highState;
                highState += highCoeff * cut;

                float env = Mathf.Exp(-i / (float)Ms(tau));
                buf[idx] += cut * env * amp;
            }
        }

        private static void Add(float[] dst, float[] src, int offset)
        {
            for (int i = 0; i < src.Length; i++)
            {
                int idx = offset + i;
                if (idx >= dst.Length) break;
                dst[idx] += src[i];
            }
        }

        private static void Bell(float[] buf, int start, float freq, float amp)
        {
            AddSine(buf, start, Ms(520f), freq, freq * 0.999f, amp, 0.26f, 14f);
            AddSine(buf, start, Ms(300f), freq * 2.01f, freq * 2.01f, amp * 0.30f, 0.16f, 10f);
            AddSine(buf, start, Ms(180f), freq * 3.02f, freq * 3.02f, amp * 0.14f, 0.10f, 8f);
        }

        private static void AddLoopTone(float[] buf, float freq, float amp, float wobbleHz, ref Rng rng)
        {
            float phase = rng.Bipolar() * Mathf.PI;
            float wobblePhase = rng.Bipolar() * Mathf.PI;

            for (int i = 0; i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float mod = 1f + 0.25f * Mathf.Sin(2f * Mathf.PI * wobbleHz * t + wobblePhase);
                buf[i] += Mathf.Sin(2f * Mathf.PI * freq * t + phase) * amp * mod;
            }
        }

        /// <summary>把结尾与开头交叉淡化，循环接缝不爆。</summary>
        private static void CrossfadeLoop(float[] buf, int fade)
        {
            if (fade <= 0 || fade * 2 >= buf.Length) return;

            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                int tail = buf.Length - fade + i;
                buf[tail] = buf[tail] * (1f - k) + buf[i] * k;
            }
        }

        private static void FadeEdges(float[] buf, float ms)
        {
            int fade = Mathf.Min(Ms(ms), buf.Length / 2);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                buf[i] *= k;
                buf[buf.Length - 1 - i] *= k;
            }
        }

        private static float[] Level(float[] buf, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > max) max = a;
            }

            float gain = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] *= gain;
            return buf;
        }

        /// <summary>
        /// 按"最响的 20ms 窗口"做响度归一，再做峰值限幅。
        /// 只按峰值归一的话，撞击类（能量集中在几毫秒）会比持续音（蜂鸣、警报）小三十多 dB，
        /// 混在一起就是一个听不见、一个炸耳朵。
        /// </summary>
        private static float[] Finish(float[] buf, float targetDb)
        {
            int window = Ms(20);
            float loudest = 0f;

            for (int start = 0; start + window <= buf.Length; start += window / 2)
            {
                float sum = 0f;
                for (int i = 0; i < window; i++)
                {
                    float v = buf[start + i];
                    sum += v * v;
                }
                float rms = Mathf.Sqrt(sum / window);
                if (rms > loudest) loudest = rms;
            }

            if (loudest < 1e-6f) return buf;

            float gain = Mathf.Pow(10f, targetDb / 20f) / loudest;
            float peak = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] *= gain;
                float a = Mathf.Abs(buf[i]);
                if (a > peak) peak = a;
            }

            // 峰值限幅：留一点余量，别削顶
            if (peak > 0.92f)
            {
                float trim = 0.92f / peak;
                for (int i = 0; i < buf.Length; i++) buf[i] *= trim;
            }

            return buf;
        }

        // ==================== 落盘 ====================

        private static void WriteMonoWav(string path, float[] samples)
        {
            int dataBytes = samples.Length * 2;

            using (var fs = new FileStream(path, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                bw.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                bw.Write(16);
                bw.Write((short)1);                 // PCM
                bw.Write((short)1);                 // 单声道
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);           // byte rate
                bw.Write((short)2);                 // block align
                bw.Write((short)16);                // bits
                bw.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                bw.Write(dataBytes);

                for (int i = 0; i < samples.Length; i++)
                    bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
            }
        }

        private static void ConfigureImporter(string path, bool loopable)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) return;

            imp.forceToMono = true;
            imp.loadInBackground = false;
            imp.ambisonic = false;

            var settings = imp.defaultSampleSettings;
            settings.loadType = loopable ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = loopable ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.7f;                 // 只对 Vorbis 有效
            settings.preloadAudioData = true;
            imp.defaultSampleSettings = settings;
            imp.SaveAndReimport();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
