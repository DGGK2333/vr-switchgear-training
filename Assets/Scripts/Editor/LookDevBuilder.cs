using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 视觉/听觉升级总成。白模能跑流程，但"看着像 demo"：
    /// 材质是纯色 Standard、没有反射、只有一盏平行光、全场景没有一个声音。
    /// 这里一次补齐三件事，并且是幂等的——重复执行不会叠加物体。
    ///
    /// 菜单："VR Training/应用光影·材质·音效增强"，"一键装配 Demo 场景"末尾也会自动调用。
    /// </summary>
    public static class LookDevBuilder
    {
        private const string MaterialDir = "Assets/TrainingData/Materials";
        private const string LightingRootName = "Env_Lighting";
        private const string CabinetName = "DistributionCabinet";

        [MenuItem("VR Training/应用光影·材质·音效增强", priority = 2)]
        public static void ApplyFromMenu()
        {
            Apply(true);
            Debug.Log("[LookDev] 光影 / 材质 / 音效 已应用。");
        }

        /// <summary>完整应用。rebuildGeometry=false 时只刷材质与灯光参数（不动几何）。</summary>
        public static void Apply(bool rebuildGeometry)
        {
            var textures = TextureFactory.EnsureAll(false);
            var clips = AudioBankBuilder.EnsureAll(false);

            var cabinet = GameObject.Find(CabinetName);

            if (rebuildGeometry)
            {
                BuildRoom(cabinet);
                BuildFixtures();
                BuildGlows(cabinet);
                BuildDetails(cabinet);
                BuildContactShadows(cabinet);
            }

            BuildReflectionProbe();
            TweakLightsAndQuality();
            UpgradeMaterials(textures);
            WireAudio(clips, cabinet);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        // ==================== 房间 ====================

        /// <summary>把只有两面墙的"摄影棚"补成有顶有围合的房间：光影才有反弹关系。</summary>
        private static void BuildRoom(GameObject cabinet)
        {
            var root = ResetRoot(LightingRootName);

            var ceilingMat = EnsureMaterial("Mat_Ceiling", new Color(0.30f, 0.31f, 0.32f));
            var wallMat = MaterialOr("Env_Wall", new Color(0.33f, 0.33f, 0.34f));
            var metalMat = MaterialOr("Mat_045_047_050", new Color(0.45f, 0.47f, 0.50f));

            // 顶棚
            var ceiling = Box("Env_Ceiling", root.transform, new Vector3(0f, 3.02f, 0.6f),
                new Vector3(6f, 0.06f, 6f), ceilingMat);
            MarkStatic(ceiling);

            // 右墙 / 前墙（玩家背后）/ 左墙与地板之前的缺口
            var right = Box("Env_Wall_Right", root.transform, new Vector3(1.75f, 1.5f, 1.5f),
                new Vector3(0.06f, 3f, 4.1f), wallMat);
            var front = Box("Env_Wall_Front", root.transform, new Vector3(0.07f, 1.5f, 3.5f),
                new Vector3(3.4f, 3f, 0.06f), wallMat);
            var leftBack = Box("Env_Wall_LeftBack", root.transform, new Vector3(-1.6f, 1.5f, 3.05f),
                new Vector3(0.06f, 3f, 0.95f), wallMat);

            MarkStatic(right); MarkStatic(front); MarkStatic(leftBack);

            // 围合面不投影：定向光是无限远的，吊顶一挡就把整个房间罩进阴影里。
            // 真实的明暗交给柜顶那盏带阴影的聚光灯来给，墙体只当反光和构图。
            NoShadow(ceiling); NoShadow(right); NoShadow(front); NoShadow(leftBack);

            // 墙面线槽 + 接线盒 + 桥架：工业场景的"信息密度"，一眼就不是空房间
            var conduit = Box("Env_Conduit", root.transform, new Vector3(-0.78f, 1.62f, -0.49f),
                new Vector3(0.045f, 2.6f, 0.045f), metalMat);
            var junction = Box("Env_JunctionBox", root.transform, new Vector3(-0.78f, 2.55f, -0.47f),
                new Vector3(0.18f, 0.22f, 0.07f), metalMat);
            var tray = Box("Env_CableTray", root.transform, new Vector3(0.55f, 2.62f, -0.46f),
                new Vector3(2.1f, 0.05f, 0.14f), metalMat);

            MarkStatic(conduit); MarkStatic(junction); MarkStatic(tray);
            NoShadow(conduit); NoShadow(junction); NoShadow(tray);
        }

        // ==================== 灯具 ====================

        /// <summary>顶棚灯具 ×2：灯壳 + 发光扩散板 + 带 cookie 的聚光灯。这是画面层次的主要来源。</summary>
        private static void BuildFixtures()
        {
            var root = GameObject.Find(LightingRootName);
            if (root == null) return;

            var housingMat = MaterialOr("Mat_045_047_050", new Color(0.45f, 0.47f, 0.50f));
            var diffuserMat = EnsureDiffuserMaterial();

            BuildFixture(root.transform, "Fixture_A", new Vector3(0f, 2.93f, 0.30f),
                housingMat, diffuserMat, 4.2f, true);

            BuildFixture(root.transform, "Fixture_B", new Vector3(0.62f, 2.93f, 1.95f),
                housingMat, diffuserMat, 3.0f, false);
        }

        private static void BuildFixture(Transform parent, string name, Vector3 pos,
            Material housingMat, Material diffuserMat, float intensity, bool castShadow)
        {
            var fixture = new GameObject(name);
            fixture.transform.SetParent(parent, false);
            fixture.transform.localPosition = pos;

            var housing = Box($"{name}_Housing", fixture.transform, Vector3.zero,
                new Vector3(0.62f, 0.07f, 0.20f), housingMat);
            StripCollider(housing);
            MarkStatic(housing);

            var diffuser = Box($"{name}_Diffuser", fixture.transform, new Vector3(0f, -0.043f, 0f),
                new Vector3(0.56f, 0.014f, 0.16f), diffuserMat);
            StripCollider(diffuser);
            MarkStatic(diffuser);

            var spotGo = new GameObject($"{name}_Spot");
            spotGo.transform.SetParent(fixture.transform, false);
            spotGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.965f, 0.92f);
            spot.intensity = intensity;
            spot.range = 7.5f;
            spot.spotAngle = 82f;
            spot.innerSpotAngle = 42f;
            spot.shadows = castShadow ? LightShadows.Soft : LightShadows.None;
            spot.shadowStrength = 0.82f;
            spot.shadowBias = 0.02f;
            spot.shadowNormalBias = 0.15f;
            spot.renderMode = LightRenderMode.ForcePixel;

            var cookie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TrainingData/Textures/T_Light_Cookie.png");
            if (cookie != null) spot.cookie = cookie;
        }

        // ==================== 辉光 ====================

        /// <summary>
        /// 指示灯/按钮的柔光贴片。没有后处理包就没有 Bloom，用一张加法混合的径向贴片顶上，
        /// 廉价、无开销，眼神一到就"灯是亮的"。
        /// </summary>
        private static void BuildGlows(GameObject cabinet)
        {
            if (cabinet == null) return;

            var pivot = cabinet.transform.Find("DoorPivot");
            if (pivot == null) return;

            var glowMat = EnsureGlowMaterial();

            AddGlow(pivot, "Glow_Indicator_Green", new Vector3(0.10f, 0.63f, 0.037f), 0.055f, glowMat);
            AddGlow(pivot, "Glow_Indicator_Yellow", new Vector3(0.18f, 0.63f, 0.037f), 0.048f, glowMat, 0.55f);
            AddGlow(pivot, "Glow_Indicator_Red", new Vector3(0.26f, 0.63f, 0.037f), 0.055f, glowMat);

            var button = pivot.Find("RecloseButton");
            if (button != null)
                AddGlow(pivot, "Glow_RecloseButton", new Vector3(0.10f, 0.20f, 0.037f), 0.070f, glowMat, 0.6f);

            // 复电按钮和挂钩装配在柜体立沿上（不在门面上），位置按渲染包围盒推，别写死坐标
            AddGlowOnRenderer(cabinet.transform, "Glow_RecloseButton", "RecloseButton", 0.085f, glowMat, 0.65f);

            // 灯具下方的散光
            var root = GameObject.Find(LightingRootName);
            if (root != null)
            {
                var fixtureA = root.transform.Find("Fixture_A");
                var fixtureB = root.transform.Find("Fixture_B");
                if (fixtureA != null) AddGlow(fixtureA, "Glow_A", new Vector3(0f, -0.055f, 0f), 0.5f, glowMat, 0.5f, Vector3.down);
                if (fixtureB != null) AddGlow(fixtureB, "Glow_B", new Vector3(0f, -0.055f, 0f), 0.5f, glowMat, 0.5f, Vector3.down);
            }

            // 把指示灯辉光接到 CabinetVisuals，断电时绿光真的灭
            var visuals = cabinet.GetComponent<CabinetVisuals>();
            if (visuals != null)
            {
                var liveGlow = pivot.Find("Glow_Indicator_Green");
                var deadGlow = pivot.Find("Glow_Indicator_Red");
                visuals.SetGlowRenderers(
                    liveGlow != null ? liveGlow.GetComponent<Renderer>() : null,
                    deadGlow != null ? deadGlow.GetComponent<Renderer>() : null);
            }
        }

        /// <summary>
        /// 按目标渲染器的包围盒把辉光贴到它正前方（+Z）。用于挂在柜体立沿上、
        /// 坐标不固定的交互件——写死 localPosition 一旦挪位就飘。
        /// </summary>
        private static void AddGlowOnRenderer(Transform parent, string glowName, string targetName,
            float size, Material mat, float alpha)
        {
            var target = parent.Find(targetName);
            if (target == null) return;

            var renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;

            var bounds = renderer.bounds;
            Vector3 worldPos = bounds.center + Vector3.forward * (bounds.extents.z + 0.006f);

            var existing = parent.Find(glowName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = glowName;
            StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localRotation = FaceTo(go, Vector3.forward);
            go.transform.localScale = Vector3.one * size;

            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_TintColor", new Color(1f, 1f, 1f, alpha));
            r.SetPropertyBlock(block);
        }

        private static void AddGlow(Transform parent, string name, Vector3 localPos, float size,
            Material mat, float alpha = 1f, Vector3? faceDirection = null)
        {
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * size;

            go.transform.localRotation = FaceTo(go, faceDirection ?? Vector3.forward);

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (alpha < 0.999f)
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor("_TintColor", new Color(1f, 1f, 1f, alpha));
                renderer.SetPropertyBlock(block);
            }
        }

        // ==================== 接触阴影 ====================

        /// <summary>柜体/货架落地处的软阴影贴片。没有 SSAO 时，这是"物体压在地上"的关键一笔。</summary>
        private static void BuildContactShadows(GameObject cabinet)
        {
            var root = GameObject.Find(LightingRootName);
            if (root == null) return;

            var blobMat = EnsureBlobMaterial();

            if (cabinet != null)
            {
                Blob(root.transform, "Foot_Shadow_Cabinet", new Vector3(0f, 0.006f, 0.22f),
                    new Vector2(1.75f, 1.35f), blobMat, 0.55f);
            }

            Blob(root.transform, "Foot_Shadow_Shelf", new Vector3(1.22f, 0.006f, 0.42f),
                new Vector2(0.85f, 0.55f), blobMat, 0.35f);
        }

        private static void Blob(Transform parent, string name, Vector3 pos, Vector2 size, Material mat, float alpha)
        {
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            go.transform.localRotation = FaceTo(go, Vector3.up);

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
            renderer.SetPropertyBlock(block);
        }

        // ==================== 柜体细节 ====================

        /// <summary>
        /// 给白模加"机械感"：门板加强筋、下部百叶、铭牌螺钉、柜内线槽、铜排支柱与接线端子。
        /// 全部不带碰撞体——纯装饰，不能挡住射线交互。
        /// </summary>
        private static void BuildDetails(GameObject cabinet)
        {
            if (cabinet == null) return;

            var pivot = cabinet.transform.Find("DoorPivot");
            var interior = cabinet.transform.Find("Cabinet_Interior");
            if (pivot == null || interior == null) return;

            var metalMat = MaterialOr("Mat_045_047_050", new Color(0.45f, 0.47f, 0.50f));
            var darkMat = MaterialOr("Mat_018_018_020", new Color(0.18f, 0.18f, 0.20f));
            var panelMat = MaterialOr("Mat_074_076_074", new Color(0.74f, 0.76f, 0.74f));

            // ---- 门板 ----
            var doorDetail = ResetChild(pivot, "Door_Detail");

            // 加强筋：两条横向压筋
            for (int i = 0; i < 2; i++)
            {
                var rib = Box($"Door_Rib_{i + 1}", doorDetail, new Vector3(0.43f, 0.44f - i * 0.34f, 0.0145f),
                    new Vector3(0.76f, 0.020f, 0.006f), panelMat);
                StripCollider(rib);
            }

            // 下部百叶：五片斜叶
            for (int i = 0; i < 5; i++)
            {
                var louver = Box($"Door_Louver_{i + 1}", doorDetail,
                    new Vector3(0.43f, -0.46f + i * 0.045f, 0.0165f),
                    new Vector3(0.40f, 0.010f, 0.018f), panelMat);
                louver.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
                StripCollider(louver);
            }

            // 铭牌四角螺钉
            Vector3 platePos = new Vector3(-0.10f, 0.63f, 0.014f);
            var screwOffsets = new[]
            {
                new Vector3(-0.078f, 0.042f, 0f), new Vector3(0.078f, 0.042f, 0f),
                new Vector3(-0.078f, -0.042f, 0f), new Vector3(0.078f, -0.042f, 0f)
            };
            for (int i = 0; i < screwOffsets.Length; i++)
            {
                var screw = Cylinder($"Plate_Screw_{i + 1}", doorDetail, platePos + screwOffsets[i] + new Vector3(0f, 0f, 0.007f),
                    0.004f, 0.004f, Quaternion.Euler(90f, 0f, 0f), metalMat);
                StripCollider(screw);
            }

            // 厂家铭牌（深色小牌）
            var badge = Box("Brand_Badge", doorDetail, new Vector3(0.885f, -0.62f, 0.014f),
                new Vector3(0.12f, 0.032f, 0.003f), darkMat);
            StripCollider(badge);

            MarkAllStatic(doorDetail);

            // ---- 柜内 ----
            var innerDetail = ResetChild(interior, "Interior_Detail");

            // 两侧垂直布线槽
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -0.345f : 0.345f;
                var duct = Box($"CableDuct_{s + 1}", innerDetail, new Vector3(x, 0.80f, -0.20f),
                    new Vector3(0.035f, 1.10f, 0.045f), darkMat);
                StripCollider(duct);

                // 线槽齿口
                for (int k = 0; k < 6; k++)
                {
                    var tooth = Box($"CableDuct_{s + 1}_Tooth_{k + 1}", innerDetail,
                        new Vector3(x, 0.35f + k * 0.18f, -0.183f),
                        new Vector3(0.030f, 0.010f, 0.006f), metalMat);
                    StripCollider(tooth);
                }
            }

            // 铜排支柱绝缘子 + 接线端子
            for (int i = 0; i < 3; i++)
            {
                float x = -0.22f + i * 0.22f;
                var insulator = Cylinder($"Busbar_Insulator_{i + 1}", innerDetail,
                    new Vector3(x, 0.405f, -0.235f), 0.018f, 0.05f, Quaternion.identity, panelMat);
                StripCollider(insulator);

                var lug = Box($"Busbar_Lug_{i + 1}", innerDetail, new Vector3(x, 1.285f, -0.235f),
                    new Vector3(0.075f, 0.035f, 0.02f), metalMat);
                StripCollider(lug);
            }

            // 接地铜排
            var ground = Box("Ground_Bar", innerDetail, new Vector3(0f, 0.16f, -0.235f),
                new Vector3(0.55f, 0.025f, 0.012f), metalMat);
            StripCollider(ground);

            MarkAllStatic(innerDetail);
        }

        // ==================== 反射与光照 ====================

        /// <summary>
        /// 实时反射探针。没有它，金属材质的 "Metallic" 只是在算一个死黑的环境，
        /// 拉丝、铜排、门把手全都发闷。盒子罩住柜体与三面墙，128 分辨率，脚本刷几次即可。
        /// </summary>
        private static void BuildReflectionProbe()
        {
            var root = GameObject.Find(LightingRootName);
            if (root == null) return;

            var existing = root.transform.Find("Env_ReflectionProbe");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("Env_ReflectionProbe");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 1.15f, 0.55f);

            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(3.4f, 2.85f, 3.4f);
            probe.center = Vector3.zero;
            probe.resolution = 128;
            probe.hdr = true;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 25f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.05f, 0.055f, 0.065f);
            probe.importance = 1;
            probe.boxProjection = true;

            if (go.GetComponent<ReflectionProbeRefresh>() == null)
                go.AddComponent<ReflectionProbeRefresh>();
        }

        /// <summary>灯光与画质：把"平光白模"调成有明暗关系的工作间。</summary>
        private static void TweakLightsAndQuality()
        {
            var keyGo = GameObject.Find("Env_KeyLight");
            if (keyGo != null)
            {
                var key = keyGo.GetComponent<Light>();
                if (key != null)
                {
                    // 从玩家后上方打过来：柜门那面才有型，而不是只剩一个剪影
                    keyGo.transform.rotation = Quaternion.LookRotation(new Vector3(-0.30f, -0.66f, -0.69f));
                    key.intensity = 0.90f;
                    key.shadows = LightShadows.Soft;
                    key.shadowStrength = 0.85f;
                    key.color = new Color(1f, 0.96f, 0.90f);
                }
            }

            var fillGo = GameObject.Find("Env_FillLight");
            if (fillGo != null)
            {
                var fill = fillGo.GetComponent<Light>();
                if (fill != null)
                {
                    fill.intensity = 1.5f;
                    fill.range = 6f;
                    fill.color = new Color(0.72f, 0.83f, 1f);   // 冷补光，和暖色顶灯拉出层次
                    fill.shadows = LightShadows.None;
                }
            }

            // 环境光：没有 GI，靠三层环境色分别喂朝上/侧向/朝下的面。
            // ambientGround 特意给得不低——吊顶内侧和物体底面全靠它，不然整个上半个画面是死的
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.32f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.21f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.17f, 0.165f, 0.16f);
            RenderSettings.fog = false;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.022f, 0.026f);
                cam.allowHDR = true;
                cam.allowMSAA = true;
                cam.nearClipPlane = 0.02f;
            }

            // 小场景不需要 150m 的阴影距离，收短能把阴影分辨率全用在刀口上
            QualitySettings.shadowDistance = 22f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.pixelLightCount = 6;
            QualitySettings.antiAliasing = 4;
        }

        // ==================== 材质 ====================

        /// <summary>按材质名套用"料"的档案：贴图 + 金属度 + 光滑度。</summary>
        private static void UpgradeMaterials(Dictionary<string, Texture2D> textures)
        {
            var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/TrainingData" });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                if (mat.shader.name != "Standard") continue;    // 辉光/阴影贴片等特殊材质不动

                ApplyProfile(mat, textures);
                EditorUtility.SetDirty(mat);
            }

            AssetDatabase.SaveAssets();
        }

        private static void ApplyProfile(Material mat, Dictionary<string, Texture2D> tex)
        {
            string n = mat.name;

            // 喷塑钢板（柜体、柜门、安装板）
            if (n == "Mat_080_082_080")
            {
                SetSurface(mat, tex, "T_Paint_Albedo", "T_Paint_Normal", 0.18f, 0.34f, new Vector2(4f, 4f), 0.55f);
                return;
            }
            if (n == "Mat_074_076_074")
            {
                SetSurface(mat, tex, "T_Paint_Albedo", "T_Paint_Normal", 0.16f, 0.30f, new Vector2(5f, 5f), 0.50f);
                return;
            }
            if (n == "Mat_055_056_058")
            {
                SetSurface(mat, tex, "T_Paint_Albedo", "T_Paint_Normal", 0.35f, 0.32f, new Vector2(4f, 4f), 0.45f);
                return;
            }

            // 深色工程塑料（断路器、线槽）
            if (n == "Mat_018_018_020" || n == "Mat_030_031_033")
            {
                SetSurface(mat, tex, null, "T_Rubber_Normal", 0f, n == "Mat_030_031_033" ? 0.30f : 0.42f,
                    new Vector2(3f, 3f), 0.35f);
                return;
            }

            // 镀锌/不锈钢（底座、铰链、把手、挂钩）
            if (n == "Mat_045_047_050")
            {
                SetSurface(mat, tex, "T_Metal_Albedo", "T_Metal_Normal", 0.85f, 0.55f, new Vector2(1f, 6f), 0.5f);
                return;
            }

            // 铜排
            if (n == "Mat_072_045_020")
            {
                SetSurface(mat, tex, "T_Copper_Albedo", "T_Metal_Normal", 1f, 0.45f, new Vector2(1f, 4f), 0.4f);
                return;
            }

            // 塑料件：按钮、指示灯、挂牌、测试点
            if (n == "Mat_015_065_030" || n == "Mat_080_012_010" || n == "Mat_095_075_010")
            {
                SetSurface(mat, tex, null, "T_Rubber_Normal", 0f, 0.55f, new Vector2(2f, 2f), 0.25f);
                return;
            }

            // 铭牌、白件
            if (n == "Mat_095_095_092")
            {
                SetSurface(mat, tex, null, "T_Paint_Normal", 0f, 0.58f, new Vector2(3f, 3f), 0.35f);
                return;
            }

            // 工单纸
            if (n == "Mat_WorkOrder")
            {
                SetSurface(mat, tex, null, null, 0f, 0.10f, Vector2.one, 0.2f);
                return;
            }

            // 环境
            if (n == "Env_Floor")
            {
                SetSurface(mat, tex, "T_Concrete_Albedo", "T_Concrete_Normal", 0f, 0.14f, new Vector2(9f, 9f), 0.8f);
                return;
            }
            if (n == "Env_Wall" || n == "Mat_Ceiling")
            {
                SetSurface(mat, tex, "T_Wall_Albedo", "T_Wall_Normal", 0f, 0.18f, new Vector2(7f, 7f), 0.45f);
                // 吊顶提亮一档：垂面靠环境光，顶面还得有自己的亮度才不会像块黑板
                if (n == "Mat_Ceiling") mat.SetColor("_Color", new Color(0.38f, 0.39f, 0.40f));
                return;
            }
            if (n == "Env_Shelf")
            {
                SetSurface(mat, tex, "T_Metal_Albedo", "T_Metal_Normal", 0.55f, 0.42f, new Vector2(2f, 2f), 0.5f);
                return;
            }
            if (n == "Env_SafetyLine")
            {
                SetSurface(mat, tex, "T_Hazard_Albedo", null, 0.1f, 0.35f, new Vector2(10f, 1f), 0.3f);
                // 黄黑条纹直接上色，不再叠加材质颜色
                mat.SetColor("_Color", Color.white);
                return;
            }

            // 兜底：当喷塑件处理，至少不留下"塑料感纯色"
            SetSurface(mat, tex, "T_Paint_Albedo", "T_Paint_Normal", 0.1f, 0.32f, new Vector2(3f, 3f), 0.45f);
        }

        private static void SetSurface(Material mat, Dictionary<string, Texture2D> tex,
            string albedoName, string normalName, float metallic, float smoothness,
            Vector2 tiling, float bumpScale)
        {
            Texture2D albedo = Load(tex, albedoName);
            Texture2D normal = Load(tex, normalName);

            if (albedo != null)
            {
                mat.SetTexture("_MainTex", albedo);
                mat.SetTextureScale("_MainTex", tiling);
            }

            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetFloat("_BumpScale", 0f);
                mat.DisableKeyword("_NORMALMAP");
            }

            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_GlossMapScale", smoothness);
            mat.SetFloat("_GlossyReflections", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
        }

        private static Texture2D Load(Dictionary<string, Texture2D> tex, string name)
        {
            if (string.IsNullOrEmpty(name) || tex == null) return null;
            Texture2D t;
            return tex.TryGetValue(name, out t) ? t : null;
        }

        // ==================== 音频接线 ====================

        private static void WireAudio(Dictionary<SfxCue, AudioClip> clips, GameObject cabinet)
        {
            var session = Object.FindObjectOfType<TrainingSession>();
            if (session == null) return;

            var go = GameObject.Find("AudioDirector");
            if (go == null) go = new GameObject("AudioDirector");

            var audio = go.GetComponent<TrainingAudio>();
            if (audio == null) audio = go.AddComponent<TrainingAudio>();

            audio.Configure(session, cabinet != null ? cabinet.transform : null, clips);
            EditorUtility.SetDirty(audio);
        }

        // ==================== 材质工具 ====================

        private static Material EnsureDiffuserMaterial()
        {
            string path = $"{MaterialDir}/Mat_Diffuser.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                ConfigureDiffuser(existing);
                return existing;
            }

            EnsureFolder(MaterialDir);
            var mat = new Material(Shader.Find("Standard")) { name = "Mat_Diffuser" };
            mat.SetColor("_Color", new Color(0.98f, 0.96f, 0.90f));
            ConfigureDiffuser(mat);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void ConfigureDiffuser(Material mat)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.93f, 0.82f) * 2.6f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetFloat("_Glossiness", 0.5f);
            mat.SetFloat("_Metallic", 0f);
        }

        /// <summary>加法混合的柔光贴片材质。</summary>
        private static Material EnsureGlowMaterial()
        {
            string path = $"{MaterialDir}/Mat_Glow.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(MaterialDir);
            var shader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

            var mat = new Material(shader) { name = "Mat_Glow" };
            var glow = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TrainingData/Textures/T_Glow_Radial.png");
            if (glow != null) mat.SetTexture("_MainTex", glow);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", Color.white);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>接触阴影贴片材质：黑色、按 alpha 混合。</summary>
        private static Material EnsureBlobMaterial()
        {
            string path = $"{MaterialDir}/Mat_ContactShadow.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(MaterialDir);
            var shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader) { name = "Mat_ContactShadow" };
            var blob = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TrainingData/Textures/T_Shadow_Blob.png");
            if (blob != null) mat.SetTexture("_MainTex", blob);
            mat.SetColor("_Color", Color.white);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material EnsureMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(MaterialDir);
            var mat = new Material(Shader.Find("Standard")) { name = name };
            mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material MaterialOr(string name, Color fallback)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/{name}.mat");
            return existing != null ? existing : EnsureMaterial(name, fallback);
        }

        // ==================== 场景工具 ====================

        private static GameObject ResetRoot(string name)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return root;
        }

        private static Transform ResetChild(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && mat != null) renderer.sharedMaterial = mat;
            return go;
        }

        private static GameObject Cylinder(string name, Transform parent, Vector3 localPos,
            float radius, float height, Quaternion rotation, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && mat != null) renderer.sharedMaterial = mat;
            return go;
        }

        /// <summary>把 Quad 的正面转到指定方向（Unity 内置 Quad 法线朝 -Z，别写死 180°）。</summary>
        private static Quaternion FaceTo(GameObject quad, Vector3 direction)
        {
            var mesh = quad.GetComponent<MeshFilter>().sharedMesh;
            var normals = mesh != null ? mesh.normals : null;
            Vector3 normal = normals != null && normals.Length > 0 ? normals[0] : Vector3.back;
            return Quaternion.FromToRotation(normal, direction);
        }

        /// <summary>装饰件不带碰撞体，避免抢射线。</summary>
        private static void StripCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        private static void NoShadow(GameObject go)
        {
            var renderer = go != null ? go.GetComponent<Renderer>() : null;
            if (renderer != null) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void MarkStatic(GameObject go)        {
            if (go == null) return;
            go.isStatic = true;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        private static void MarkAllStatic(Transform root)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                MarkStatic(t.gameObject);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
