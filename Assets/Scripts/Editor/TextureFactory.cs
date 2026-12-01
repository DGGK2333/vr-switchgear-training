using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 程序化贴图工厂：喷塑钢板的橘皮法线、拉丝金属、铜排氧化、水泥地孔隙、墙面、
    /// 黄黑警示条、灯罩光晕、接触阴影、聚光灯 cookie。
    ///
    /// 全部无缝平铺（在环面上采样的值噪声），固定种子，重跑结果一致。
    /// 生成的是中性灰图，材质颜色继续由 _Color 决定，所以一套贴图能给所有表面复用。
    /// </summary>
    public static class TextureFactory
    {
        private const string Dir = "Assets/TrainingData/Textures";

        public static readonly string[] Required =
        {
            "T_Paint_Albedo", "T_Paint_Normal", "T_Metal_Albedo", "T_Metal_Normal",
            "T_Copper_Albedo", "T_Concrete_Albedo", "T_Concrete_Normal",
            "T_Wall_Albedo", "T_Wall_Normal", "T_Hazard_Albedo",
            "T_Glow_Radial", "T_Shadow_Blob", "T_Light_Cookie", "T_Rubber_Normal"
        };

        [MenuItem("VR Training/生成材质贴图（程序化）", priority = 7)]
        public static void BuildAll()
        {
            EnsureDir();
            var map = EnsureAll(true);
            Debug.Log($"[Texture] 贴图资源就绪：{map.Count} 张。");
        }

        /// <summary>补齐缺失贴图，返回名字 → Texture（已导入）</summary>
        public static System.Collections.Generic.Dictionary<string, Texture2D> EnsureAll(bool onlyMissing)
        {
            EnsureDir();
            var result = new System.Collections.Generic.Dictionary<string, Texture2D>();

            foreach (var name in Required)
            {
                string path = $"{Dir}/{name}.png";
                bool exists = File.Exists(path);

                if (!exists || !onlyMissing)
                {
                    var tex = Generate(name);
                    if (tex != null)
                    {
                        File.WriteAllBytes(path, tex.EncodeToPNG());
                        Object.DestroyImmediate(tex);
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                        ConfigureImporter(path, name);
                    }
                }

                var loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (loaded != null) result[name] = loaded;
                else Debug.LogWarning($"[Texture] 导入失败：{path}");
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        // ==================== 生成 ====================

        private static Texture2D Generate(string name)
        {
            switch (name)
            {
                case "T_Paint_Albedo":    return PaintAlbedo(512);
                case "T_Paint_Normal":    return PaintNormal(512);
                case "T_Metal_Albedo":    return MetalAlbedo(512, 0.90f, 1.00f, 7);
                case "T_Metal_Normal":    return MetalNormal(512, 1.4f);
                case "T_Copper_Albedo":   return CopperAlbedo(512);
                case "T_Concrete_Albedo": return ConcreteAlbedo(512);
                case "T_Concrete_Normal": return ConcreteNormal(512);
                case "T_Wall_Albedo":     return WallAlbedo(512);
                case "T_Wall_Normal":     return PaintNormal(256);
                case "T_Hazard_Albedo":   return Hazard(256);
                case "T_Glow_Radial":     return Radial(128, false);
                case "T_Shadow_Blob":     return Radial(256, true);
                case "T_Light_Cookie":    return Radial(256, false);
                case "T_Rubber_Normal":   return RubberNormal(256);
            }
            return null;
        }

        /// <summary>喷塑钢板：极淡的色差 + 细颗粒涂层颗粒感。</summary>
        private static Texture2D PaintAlbedo(int size)
        {
            var tex = New(size, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;

                    float blotch = Fbm(u * 4f, v * 4f, 4, 3, 11) - 0.5f;    // 大尺度色差
                    float grain = Hash01(x, y, 77) - 0.5f;                    // 涂层颗粒
                    float value = 0.95f + blotch * 0.075f + grain * 0.05f;

                    var c = new Color(value, value, value, 1f);
                    if (Hash01(x, y, 91) > 0.9975f) c = new Color(1f, 1f, 1f, 1f);   // 极少的亮点
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>橘皮法线：细密起伏，模拟喷涂表面的漫反射碎裂。</summary>
        private static Texture2D PaintNormal(int size)
        {
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    height[y * size + x] = Fbm(u * 12f, v * 12f, 12, 3, 23);
                }
            }
            return HeightToNormal(height, size, 1.6f);
        }

        /// <summary>拉丝金属：沿 U 方向拉长的纹理（横向刷痕）。</summary>
        private static Texture2D MetalAlbedo(int size, float dark, float bright, int seed)
        {
            var tex = New(size, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;

                    float streak = Fbm(u * 3f, v * 220f, 220, 2, seed);
                    float patches = Fbm(u * 5f, v * 5f, 5, 3, seed + 1);

                    float value = Mathf.Lerp(dark, bright, streak * 0.7f + patches * 0.3f);
                    tex.SetPixel(x, y, new Color(value, value, value, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MetalNormal(int size, float strength)
        {
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    height[y * size + x] = Fbm(u * 3f, v * 220f, 220, 2, 41) * 0.8f
                                         + Fbm(u * 90f, v * 90f, 90, 2, 43) * 0.2f;
                }
            }
            return HeightToNormal(height, size, strength);
        }

        /// <summary>铜排：拉丝 + 氧化发暗的斑块 + 局部铜绿。</summary>
        private static Texture2D CopperAlbedo(int size)
        {
            var tex = New(size, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;

                    float streak = Fbm(u * 2f, v * 200f, 200, 2, 61);
                    float tarnish = Fbm(u * 6f, v * 6f, 6, 3, 63);

                    float value = Mathf.Lerp(0.62f, 1f, streak) * Mathf.Lerp(0.80f, 1f, tarnish);
                    var c = new Color(value, value * 0.985f, value * 0.94f, 1f);

                    // 铜绿点
                    if (tarnish > 0.72f && Hash01(x, y, 67) > 0.86f) c = new Color(0.62f, 0.90f, 0.82f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>水泥地：大块污渍、砂粒、气孔。</summary>
        private static Texture2D ConcreteAlbedo(int size)
        {
            var tex = New(size, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;

                    float stains = Fbm(u * 3f, v * 3f, 3, 4, 31);
                    float grit = Fbm(u * 160f, v * 160f, 160, 2, 33);
                    float value = 0.50f + (stains - 0.5f) * 0.22f + (grit - 0.5f) * 0.16f;

                    // 气孔
                    if (Hash01(x, y, 37) > 0.9955f) value *= 0.45f;
                    // 浅色砂粒
                    if (Hash01(x, y, 39) > 0.995f) value *= 1.28f;

                    tex.SetPixel(x, y, new Color(value, value * 0.995f, value * 0.98f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D ConcreteNormal(int size)
        {
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float h = Fbm(u * 100f, v * 100f, 100, 3, 29) * 0.7f
                              + Fbm(u * 6f, v * 6f, 6, 2, 27) * 0.3f;

                    if (Hash01(x, y, 37) > 0.9955f) h -= 0.35f;   // 气孔往下
                    height[y * size + x] = h;
                }
            }
            return HeightToNormal(height, size, 2.2f);
        }

        /// <summary>墙面：抹灰的轻微色差。</summary>
        private static Texture2D WallAlbedo(int size)
        {
            var tex = New(size, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float mottle = Fbm(u * 5f, v * 5f, 5, 3, 71);
                    float value = 0.94f + (mottle - 0.5f) * 0.10f;
                    tex.SetPixel(x, y, new Color(value, value, value * 0.995f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>黄黑斜纹警示带。沿 U 平铺，tiling 由材质的 _MainTex 缩放控制。</summary>
        private static Texture2D Hazard(int size)
        {
            var tex = New(size, true);
            var yellow = new Color(0.95f, 0.72f, 0.06f, 1f);
            var black = new Color(0.09f, 0.09f, 0.09f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float d = Mathf.Repeat(u * 2f + v * 2f, 1f);
                    var c = d < 0.5f ? yellow : black;
                    // 轻微磨损
                    float wear = Fbm(u * 20f, v * 20f, 20, 2, 81);
                    c *= Mathf.Lerp(0.92f, 1.05f, wear);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>径向渐变。dark=true 时输出带 alpha 的黑色软影。</summary>
        private static Texture2D Radial(int size, bool softShadow)
        {
            var tex = New(size, true);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));

                    float fall = softShadow
                        ? Mathf.Pow(1f - r, 2.2f)
                        : Mathf.Pow(1f - r, 1.5f);

                    if (softShadow) tex.SetPixel(x, y, new Color(0f, 0f, 0f, fall));
                    else tex.SetPixel(x, y, new Color(fall, fall, fall, fall));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D RubberNormal(int size)
        {
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    height[y * size + x] = Fbm(u * 200f, v * 200f, 200, 2, 97);
                }
            }
            return HeightToNormal(height, size, 0.9f);
        }

        // ==================== 噪声 ====================

        private static Texture2D New(int size, bool linearTex) => new Texture2D(size, size, TextureFormat.RGBA32, false, true);

        private static int Wrap(int v, int period) => ((v % period) + period) % period;

        private static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
                h ^= h >> 13;
                h *= 0x5BD1E995u;
                h ^= h >> 15;
                return h;
            }
        }

        private static float Hash01(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFFFF) / (float)0xFFFFFF;

        /// <summary>环面值噪声：period 处自动回绕，所以贴图无缝。</summary>
        private static float Noise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int x0 = Wrap(ix, period), x1 = Wrap(ix + 1, period);
            int y0 = Wrap(iy, period), y1 = Wrap(iy + 1, period);

            float a = Hash01(x0, y0, seed);
            float b = Hash01(x1, y0, seed);
            float c = Hash01(x0, y1, seed);
            float d = Hash01(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float x, float y, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            int per = period;

            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(x, y, per, seed + o * 131) * amp;
                total += amp;
                amp *= 0.5f;
                x *= 2f;
                y *= 2f;
                per *= 2;
            }

            return sum / Mathf.Max(0.0001f, total);
        }

        private static Texture2D HeightToNormal(float[] height, int size, float strength)
        {
            var tex = New(size, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hl = height[y * size + Wrap(x - 1, size)];
                    float hr = height[y * size + Wrap(x + 1, size)];
                    float hd = height[Wrap(y - 1, size) * size + x];
                    float hu = height[Wrap(y + 1, size) * size + x];

                    float nx = (hl - hr) * strength;
                    float ny = (hd - hu) * strength;
                    float nz = 1f;

                    float inv = 1f / Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                    var c = new Color(nx * inv * 0.5f + 0.5f, ny * inv * 0.5f + 0.5f, nz * inv * 0.5f + 0.5f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        // ==================== 导入设置 ====================

        private static void ConfigureImporter(string path, string name)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            bool isNormal = name.EndsWith("_Normal");
            bool isMask = name == "T_Glow_Radial" || name == "T_Shadow_Blob" || name == "T_Light_Cookie";

            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !isNormal && !isMask;
            imp.alphaIsTransparency = name == "T_Glow_Radial" || name == "T_Shadow_Blob";
            imp.wrapMode = isMask ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = name != "T_Light_Cookie";
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }

        private static void EnsureDir()
        {
            if (AssetDatabase.IsValidFolder(Dir)) return;
            string parent = Path.GetDirectoryName(Dir).Replace('\\', '/');
            string leaf = Path.GetFileName(Dir);
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/TrainingData", leaf);
            else AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
