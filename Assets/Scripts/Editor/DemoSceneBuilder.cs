using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 一键装配整个 Demo 场景：灯光/地面/工具架 + 可交互物件 + HUD/结算面板 + 全部接线。
    /// 幂等：重复执行会先清掉自己建过的物体再重建，不会产生两份。
    /// 不弹对话框，方便被 MCP / 批处理直接调用。
    /// </summary>
    public static class DemoSceneBuilder
    {
        private const string CabinetName = "DistributionCabinet";
        private const string EnvRootName = "Env";
        private const string FontPath = "Assets/TrainingData/Fonts/simhei.ttf";
        private const string MaterialDir = "Assets/TrainingData/Materials";

        [MenuItem("VR Training/一键装配 Demo 场景", priority = 0)]
        public static void Assemble()
        {
            var session = EnsureSession();
            if (session == null)
            {
                Debug.LogError("[Build] 找不到 TrainingSystem/TrainingSession，先修复场景再重试。");
                return;
            }

            var cabinet = EnsureCabinet();
            if (cabinet == null) return;

            EnsureProps(cabinet);

            var cam = Camera.main;
            if (cam == null) cam = Object.FindObjectOfType<Camera>();
            if (cam == null)
            {
                Debug.LogError("[Build] 场景里没有摄像机。");
                return;
            }

            var font = EnsureFont();
            BuildEnvironment();
            RebuildUI(cam, font, session);
            WireInteractions(cabinet, session);
            BuildWorkOrder(cabinet, session, font);
            BuildNamePlateLabel(cabinet.transform.Find("DoorPivot/NamePlate"), font);
            WireVisuals(cabinet, session);
            WireHighlighting(session, cabinet);
            WireRestartReset(session, cabinet);

            // 光影 / 材质 / 音效：必须在所有物件和组件接线完成之后跑
            // （CabinetVisuals 已存在，才能把指示灯辉光接上去）
            LookDevBuilder.Apply(true);

            ConfigureXRUI(cam);
            XRInputBinder.Bind();

            // 运行期把扳机也接到 Select 上（Grip 仍可用），并改成点一下保持选中
            var originGo = GameObject.Find("XR Origin (XR Rig)");
            if (originGo != null && originGo.GetComponent<XRInputDefaults>() == null)
                originGo.AddComponent<XRInputDefaults>();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[Build] 场景装配完成：环境 / UI / 交互 / 高亮 / 柜体可视化 全部就绪。");
        }

        // ==================== 前置：场景必需对象 ====================

        private static TrainingSession EnsureSession()
        {
            var go = GameObject.Find("TrainingSystem");
            if (go == null)
            {
                go = new GameObject("TrainingSystem");
                go.AddComponent<TrainingSession>();
            }

            var session = go.GetComponent<TrainingSession>();
            var so = new SerializedObject(session);

            var procProp = so.FindProperty("procedure");
            if (procProp.objectReferenceValue == null)
            {
                var proc = AssetDatabase.LoadAssetAtPath<TrainingProcedure>(
                    "Assets/TrainingData/Sample/Procedure_配电柜停送电.asset");
                if (proc == null)
                {
                    TrainingSampleGenerator.Generate();
                    proc = AssetDatabase.LoadAssetAtPath<TrainingProcedure>(
                        "Assets/TrainingData/Sample/Procedure_配电柜停送电.asset");
                }
                procProp.objectReferenceValue = proc;
            }

            var libProp = so.FindProperty("violationLibrary");
            if (libProp.arraySize == 0)
            {
                var violations = new[] { "带电操作", "操作顺序错误", "未挂牌上锁", "未核对设备编号", "未验电" };
                libProp.arraySize = violations.Length;
                for (int i = 0; i < violations.Length; i++)
                {
                    var v = AssetDatabase.LoadAssetAtPath<ViolationDefinition>(
                        $"Assets/TrainingData/Sample/Violation_{violations[i]}.asset");
                    libProp.GetArrayElementAtIndex(i).objectReferenceValue = v;
                }
            }

            so.FindProperty("autoStart").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureVerifyPoints();
            EnsureInstantFailPenalty();
            EnsureWorkOrderPrereq();
            return session;
        }

        /// <summary>step_04 必须是三相逐点验电，缺了就补上，否则一次点击就能跳过验电。</summary>
        private static void EnsureVerifyPoints()
        {
            var step = AssetDatabase.LoadAssetAtPath<TrainingStep>(
                "Assets/TrainingData/Sample/Step_step_04_逐点验电.asset");
            if (step == null || step.requiredVerifyPoints >= 3) return;

            step.requiredVerifyPoints = 3;
            EditorUtility.SetDirty(step);
            AssetDatabase.SaveAssets();
        }

        /// <summary>「带电操作」这类即时判死的违规，扣分填满，结算面板才不会出现「-0」。</summary>
        private static void EnsureInstantFailPenalty()
        {
            var v = AssetDatabase.LoadAssetAtPath<ViolationDefinition>(
                "Assets/TrainingData/Sample/Violation_带电操作.asset");
            if (v == null || !v.instantFail || v.penalty >= 100) return;

            v.penalty = 100;
            EditorUtility.SetDirty(v);
            AssetDatabase.SaveAssets();
        }

        /// <summary>步骤 1 必须先拿工单再核对铭牌，否则「拿起工单」只是一句空话。</summary>
        private static void EnsureWorkOrderPrereq()
        {
            var step = AssetDatabase.LoadAssetAtPath<TrainingStep>(
                "Assets/TrainingData/Sample/Step_step_01_核对设备编号.asset");
            if (step == null || step.requiresWorkOrder) return;

            step.requiresWorkOrder = true;
            EditorUtility.SetDirty(step);
            AssetDatabase.SaveAssets();
        }

        private static GameObject EnsureCabinet()
        {
            var cabinet = GameObject.Find(CabinetName);
            if (cabinet == null) CabinetBuilder.Build();
            return GameObject.Find(CabinetName);
        }

        private static void EnsureProps(GameObject cabinet)
        {
            var interior = cabinet.transform.Find("Cabinet_Interior");
            var pivot = cabinet.transform.Find("DoorPivot");
            bool missing = interior == null || pivot == null
                || cabinet.transform.Find("SafetyTag") == null
                || interior.Find("TestPoint_1") == null
                || interior.Find("InspectionTarget") == null
                || cabinet.transform.Find("RecloseButton") == null;

            if (missing) InteractionPropsBuilder.Build();
        }

        // ==================== 环境 ====================

        private static void BuildEnvironment()
        {
            var old = GameObject.Find(EnvRootName);
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject(EnvRootName);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.32f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.20f);
            RenderSettings.fog = false;

            // 地面
            var floor = Box("Env_Floor", root.transform, new Vector3(0f, -0.01f, 0.6f),
                new Vector3(6f, 0.02f, 6f), Mat("Env_Floor", new Color(0.20f, 0.21f, 0.23f)));

            // 背墙 / 侧墙
            var wallA = Box("Env_BackWall", root.transform, new Vector3(0f, 1.5f, -0.55f),
                new Vector3(6f, 3f, 0.06f), Mat("Env_Wall", new Color(0.33f, 0.33f, 0.34f)));
            var wallB = Box("Env_SideWall", root.transform, new Vector3(-1.6f, 1.5f, 0.6f),
                new Vector3(0.06f, 3f, 4f), Mat("Env_Wall", new Color(0.33f, 0.33f, 0.34f)));

            // 安全距离黄线
            var line = Box("Env_SafetyLine", root.transform, new Vector3(0f, 0.002f, 0.92f),
                new Vector3(2.4f, 0.004f, 0.06f), Mat("Env_SafetyLine", new Color(0.95f, 0.78f, 0.12f)));

            // 工具架（挂牌/工单起始位置，右手边够得到；立柱放两侧，别跟纸片重叠）
            var s1 = Box("Env_Shelf_Post_L", root.transform, new Vector3(0.95f, 0.45f, 0.42f),
                new Vector3(0.04f, 0.9f, 0.04f), Mat("Env_Shelf", new Color(0.28f, 0.29f, 0.31f)));
            var s2 = Box("Env_Shelf_Post_R", root.transform, new Vector3(1.50f, 0.45f, 0.42f),
                new Vector3(0.04f, 0.9f, 0.04f), Mat("Env_Shelf", new Color(0.28f, 0.29f, 0.31f)));
            var s3 = Box("Env_Shelf_Top", root.transform, new Vector3(1.225f, 0.9f, 0.42f),
                new Vector3(0.62f, 0.04f, 0.30f), Mat("Env_Shelf", new Color(0.28f, 0.29f, 0.31f)));

            // 静态批处理：这些永远不动
            MarkStatic(floor); MarkStatic(wallA); MarkStatic(wallB); MarkStatic(line);
            MarkStatic(s1); MarkStatic(s2); MarkStatic(s3);

            // 灯光
            var keyGo = new GameObject("Env_KeyLight");
            keyGo.transform.SetParent(root.transform, false);
            keyGo.transform.rotation = Quaternion.Euler(48f, -34f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.05f;
            key.color = new Color(1f, 0.97f, 0.90f);
            key.shadows = LightShadows.Soft;

            var fillGo = new GameObject("Env_FillLight");
            fillGo.transform.SetParent(root.transform, false);
            fillGo.transform.position = new Vector3(1.4f, 2.1f, 1.6f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.intensity = 2.2f;
            fill.range = 5f;
            fill.color = new Color(0.75f, 0.85f, 1f);

            RenderSettings.skybox = null;
        }

        // ==================== UI ====================

        private static void RebuildUI(Camera cam, Font font, TrainingSession session)
        {
            var old = GameObject.Find("Canvas");
            if (old != null) Object.DestroyImmediate(old);

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            canvasGo.layer = 5;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;

            var crt = canvasGo.GetComponent<RectTransform>();
            crt.SetParent(cam.transform, false);
            crt.localPosition = new Vector3(0f, 0.02f, 0.6f);
            crt.localRotation = Quaternion.identity;
            crt.sizeDelta = new Vector2(1000f, 600f);
            crt.localScale = Vector3.one * 0.00075f;

            var hud = canvasGo.AddComponent<TrainingHUD>();

            // HUD 背景条
            Img("HUD_Backdrop", crt, new Color(0.04f, 0.05f, 0.07f, 0.55f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f),
                new Vector2(-24f, 168f));

            // HUD 五要素
            var stepLabel = Txt("步骤", crt, font, 30, TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f),
                new Vector2(-220f, 40f));
            var instructionLabel = Txt("指引", crt, font, 20, TextAnchor.UpperLeft, new Color(0.85f, 0.88f, 0.92f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(16f, -60f),
                new Vector2(-220f, 92f));
            var timerLabel = Txt("计时", crt, font, 30, TextAnchor.UpperRight, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f),
                new Vector2(180f, 40f));
            var violationLabel = Txt("违规数", crt, font, 22, TextAnchor.UpperRight, new Color(1f, 0.72f, 0.35f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -60f),
                new Vector2(180f, 40f));
            var hintLabel = Txt("提示", crt, font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f),
                new Vector2(880f, 56f));

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("stepLabel").objectReferenceValue = stepLabel;
            hudSo.FindProperty("instructionLabel").objectReferenceValue = instructionLabel;
            hudSo.FindProperty("timerLabel").objectReferenceValue = timerLabel;
            hudSo.FindProperty("violationLabel").objectReferenceValue = violationLabel;
            hudSo.FindProperty("hintLabel").objectReferenceValue = hintLabel;
            hudSo.FindProperty("session").objectReferenceValue = session;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // ---------- 结算面板 ----------
            var panel = Img("Panel", crt, new Color(0.05f, 0.06f, 0.08f, 0.94f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f),
                new Vector2(-120f, 430f));
            var panelRt = panel.rectTransform;
            // 锚到画布底边（20px 边距）+ 抬高 2mm 以免和 HUD 同深度
            panelRt.localPosition = new Vector3(0f, -280f, 0.002f);

            var title = Txt("titleLabel", panelRt, font, 32, TextAnchor.UpperCenter, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f),
                new Vector2(820f, 44f));
            var score = Txt("scoreLabel", panelRt, font, 88, TextAnchor.MiddleCenter, new Color(0.55f, 0.92f, 0.60f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f),
                new Vector2(400f, 104f));
            var rating = Txt("ratingLabel", panelRt, font, 32, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -184f),
                new Vector2(700f, 44f));
            var duration = Txt("durationLabel", panelRt, font, 21, TextAnchor.MiddleCenter, new Color(0.80f, 0.84f, 0.88f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f),
                new Vector2(820f, 30f));
            var list = Txt("violationListLabel", panelRt, font, 20, TextAnchor.UpperLeft, new Color(0.92f, 0.92f, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f),
                new Vector2(760f, 96f));

            var btnImg = Img("restartButton", panelRt, new Color(0.16f, 0.38f, 0.62f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f),
                new Vector2(260f, 54f));
            var btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var btnLabel = Txt("Label", (RectTransform)btnImg.transform, font, 24, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            btnLabel.text = "重新开始（R）";

            var resultPanel = panel.gameObject.AddComponent<ResultPanel>();
            var rpSo = new SerializedObject(resultPanel);
            rpSo.FindProperty("session").objectReferenceValue = session;
            rpSo.FindProperty("panelRoot").objectReferenceValue = panel.gameObject;
            rpSo.FindProperty("titleLabel").objectReferenceValue = title;
            rpSo.FindProperty("scoreLabel").objectReferenceValue = score;
            rpSo.FindProperty("ratingLabel").objectReferenceValue = rating;
            rpSo.FindProperty("durationLabel").objectReferenceValue = duration;
            rpSo.FindProperty("violationListLabel").objectReferenceValue = list;
            rpSo.FindProperty("restartButton").objectReferenceValue = btn;
            rpSo.FindProperty("showOnFinished").boolValue = true;
            rpSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureXRUI(Camera cam)
        {
            // 站位：退到安全线后、面向柜门（柜门朝 +Z，所以人要转 180°）
            var origin = GameObject.Find("XR Origin (XR Rig)");
            if (origin != null)
                origin.transform.SetPositionAndRotation(new Vector3(0f, 0.069f, 2.2f), Quaternion.Euler(0f, 180f, 0f));

            var es = Object.FindObjectOfType<EventSystem>();
            if (es != null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Object.DestroyImmediate(legacy);
                if (es.GetComponent<XRUIInputModule>() == null) es.gameObject.AddComponent<XRUIInputModule>();
            }

            foreach (var ray in Object.FindObjectsOfType<XRRayInteractor>())
                ray.enableUIInteraction = true;

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.11f, 0.13f);
            cam.nearClipPlane = 0.02f;
        }

        // ==================== 接线 ====================

        private static void WireInteractions(GameObject cabinet, TrainingSession session)
        {
            var pivot = cabinet.transform.Find("DoorPivot");
            var interior = cabinet.transform.Find("Cabinet_Interior");
            var tag = cabinet.transform.Find("SafetyTag");

            // 门板让射线（开门前也能操作柜内），门把子仍可点
            foreach (var n in new[] { "Cabinet_Door", "Door_Seam", "Door_Hinge_Top", "Door_Hinge_Bottom" })
            {
                var t = pivot.Find(n);
                if (t != null) t.gameObject.layer = 2;   // Ignore Raycast
            }

            // 静态批处理：只标永远不动的件；柜门/拨杆/挂牌会动，标了就会被冻结
            foreach (var n in new[] { "Cabinet_Body", "Cabinet_Body/Body_Back", "Cabinet_Body/Body_Left",
                                      "Cabinet_Body/Body_Right", "Cabinet_Body/Body_Top",
                                      "Cabinet_Body/Body_Bottom", "Cabinet_Plinth", "Cabinet_TopLip" })
            {
                var t = cabinet.transform.Find(n);
                if (t != null) MarkStatic(t.gameObject);
            }
            foreach (var n in new[] { "Cabinet_Interior", "Inner_Panel", "MainBreaker",
                                      "Busbar_1", "Busbar_2", "Busbar_3", "Terminal_Block", "Ground_Terminal" })
            {
                var t = interior.Find(n);
                if (t != null) MarkStatic(t.gameObject);
            }

            // 挂钩 / 复电按钮从门板挪到柜体右前立沿：
            // 它们原本长在门面上，门一开就转到侧面（正对着墙），玩家根本找不到
            var frameHookT = pivot.Find("TagHook");
            if (frameHookT != null)
            {
                frameHookT.SetParent(cabinet.transform, true);
                frameHookT.localPosition = new Vector3(0.435f, 1.18f, 0.315f);
                frameHookT.localRotation = Quaternion.identity;
            }

            var frameBtnT = pivot.Find("RecloseButton");
            if (frameBtnT != null)
            {
                frameBtnT.SetParent(cabinet.transform, true);
                frameBtnT.localPosition = new Vector3(0.435f, 1.05f, 0.315f);
                frameBtnT.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // 交互目标的世界尺寸都很小（验电点才 3 cm），VR 里射线很难打中，放大碰撞体
            GrowCollider(pivot.Find("NamePlate"), 1.6f);
            var plateBox = pivot.Find("NamePlate");
            if (plateBox != null)
            {
                var bc = plateBox.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(bc.size.x, bc.size.y, 4f);   // 铭牌是 6 mm 薄板，只加厚 z
            }
            GrowCollider(interior.Find("Breaker_Lever"), 2.0f);
            GrowCollider(pivot.Find("Door_Handle"), 1.8f);
            GrowCollider(cabinet.transform.Find("RecloseButton"), 2.0f);
            GrowCollider(interior.Find("InspectionTarget"), 1.4f);
            for (int i = 1; i <= 3; i++) GrowCollider(interior.Find($"TestPoint_{i}"), 2.2f);

            // 交互物件的落位归一化：老场景里这些点是按门板局部坐标算的，重挂到柜体后要用柜体坐标
            var recloseT = cabinet.transform.Find("RecloseButton");
            if (recloseT != null) recloseT.localPosition = new Vector3(0.435f, 1.05f, 0.315f);

            for (int i = 1; i <= 3; i++)
            {
                var p = interior.Find($"TestPoint_{i}");
                if (p != null) p.localPosition = new Vector3(-0.22f + (i - 1) * 0.22f, 1.08f, -0.20f);
            }

            var inspectionT = interior.Find("InspectionTarget");
            if (inspectionT != null) inspectionT.localPosition = new Vector3(0.28f, 0.80f, -0.21f);

            // 1 核对编号
            var plate = pivot.Find("NamePlate");
            if (plate != null)
                Select(plate.gameObject, session, false,
                    Spec(TrainingActionKind.CompleteStep, "step_01", null, "v_missing_check"));

            // 2 断电 / 6 合闸（同一拨杆，静默跳过不匹配步骤）
            var lever = interior.Find("Breaker_Lever");
            if (lever != null)
                Select(lever.gameObject, session, false,
                    Spec(TrainingActionKind.TogglePower),
                    Spec(TrainingActionKind.CompleteStep, "step_02", null, "v_wrong_step", true),
                    Spec(TrainingActionKind.CompleteStep, "step_06", null, "v_wrong_step", true));

            // 带电触碰 → 立即判死
            var live = new List<Transform> { interior.Find("MainBreaker") };
            for (int i = 1; i <= 3; i++) live.Add(interior.Find($"Busbar_{i}"));
            foreach (var t in live)
                if (t != null)
                    Select(t.gameObject, session, false,
                        Spec(TrainingActionKind.RaiseViolationIfLive, null, "v_power_live", null, true));

            // 3 挂牌上锁（插槽：挂上=上锁+完成步骤，摘下=解锁）
            var hook = cabinet.transform.Find("TagHook");
            if (hook != null && tag != null)
            {
                var col = hook.GetComponent<Collider>();
                if (col != null)
                {
                    col.isTrigger = true;
                    var bc = col as BoxCollider;
                    if (bc != null) bc.size = new Vector3(1f, 1f, 3f);
                }

                var socket = hook.GetComponent<XRSocketInteractor>();
                if (socket == null) socket = hook.gameObject.AddComponent<XRSocketInteractor>();
                socket.showInteractableHoverMeshes = false;
                socket.hoverSocketSnapping = true;

                var sa = hook.GetComponent<XRSocketAction>();
                if (sa == null) sa = hook.gameObject.AddComponent<XRSocketAction>();
                sa.Configure(session, "SafetyTag",
                    new List<TrainingActionSpec>
                    {
                        Spec(TrainingActionKind.LockOut),
                        Spec(TrainingActionKind.CompleteStep, "step_03", null, "v_wrong_step")
                    },
                    new List<TrainingActionSpec> { Spec(TrainingActionKind.Unlock) });

                // 挂牌可抓：按在工具架上，不抛不飞
                var tagRb = tag.GetComponent<Rigidbody>();
                if (tagRb == null) tagRb = tag.gameObject.AddComponent<Rigidbody>();
                tagRb.useGravity = false;
                tagRb.isKinematic = true;   // 运动学：不参与物理解算，抓取时由 XR 驱动，不会被挤飞
                tagRb.interpolation = RigidbodyInterpolation.Interpolate;
                tagRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                tagRb.drag = 1.5f;
                tagRb.angularDrag = 2f;

                var grab = tag.GetComponent<XRGrabInteractable>();
                if (grab == null) grab = tag.gameObject.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                grab.throwOnDetach = false;
                grab.attachEaseInTime = 0.12f;

                // 起点放在工具架上：留出台面高度、也跟工单拉开，避免两个刚体碰撞体互相顶着漂
                tag.localPosition = new Vector3(1.35f, 1.04f, 0.42f);
                tag.localRotation = Quaternion.Euler(0f, -18f, 0f);
            }

            // 4 逐点验电
            for (int i = 1; i <= 3; i++)
            {
                var p = interior.Find($"TestPoint_{i}");
                if (p != null)
                    Select(p.gameObject, session, false,
                        Spec(TrainingActionKind.VerifyPoint, "step_04", null, "v_wrong_step"));
            }

            // 5 检查作业
            var inspect = interior.Find("InspectionTarget");
            if (inspect != null)
                Select(inspect.gameObject, session, false,
                    Spec(TrainingActionKind.CompleteStep, "step_05", null, "v_wrong_step"));

            // 6 复电
            var reclose = cabinet.transform.Find("RecloseButton");
            if (reclose != null)
                Select(reclose.gameObject, session, false,
                    Spec(TrainingActionKind.Unlock, null, null, null, true),
                    Spec(TrainingActionKind.PowerOn, null, null, null, true),
                    Spec(TrainingActionKind.CompleteStep, "step_06", null, "v_wrong_step", true));

            // 开门
            var handle = pivot.Find("Door_Handle");
            if (handle != null)
            {
                if (handle.GetComponent<XRSimpleInteractable>() == null)
                    handle.gameObject.AddComponent<XRSimpleInteractable>();
                var dc = handle.GetComponent<DoorController>();
                if (dc == null) dc = handle.gameObject.AddComponent<DoorController>();
                dc.Configure(pivot);
                dc.SetOpen(false);   // 场景资产里保持关门姿态，运行期开局由 RestartReset 打开
            }
        }

        // ---------- 工作票（工单）----------

        /// <summary>
        /// 步骤 1 要求先拿起工单再核对编号。原来文案里写了「拿起工单」但场景里根本没有这个物体。
        /// 工单是可抓的纸片，放在工具架上，带印字；抓起即置 IsWorkOrderHeld。
        /// </summary>
        private static void BuildWorkOrder(GameObject cabinet, TrainingSession session, Font font)
        {
            var old = cabinet.transform.Find("WorkOrder");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var paper = Box("WorkOrder", cabinet.transform, new Vector3(1.07f, 1.04f, 0.40f),
                new Vector3(0.15f, 0.21f, 0.004f), Mat("Mat_WorkOrder", new Color(0.96f, 0.96f, 0.94f)));
            paper.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);

            // 印字（World Space，跟着纸片一起动）
            var canvas = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
            canvas.layer = 5;
            var crt = (RectTransform)canvas.transform;
            var canvasComp = canvas.GetComponent<Canvas>();
            canvasComp.renderMode = RenderMode.WorldSpace;
            var camera = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
            canvasComp.worldCamera = camera;

            crt.SetParent(paper.transform, false);
            crt.localPosition = new Vector3(0f, 0f, 0.0026f);
            crt.localRotation = Quaternion.identity;
            crt.localScale = Vector3.one * 0.0005f;
            crt.sizeDelta = new Vector2(300f, 420f);

            var dark = new Color(0.12f, 0.12f, 0.14f);
            Txt("t", crt, font, 42, TextAnchor.UpperCenter, dark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(280f, 60f)).text = "工作票";

            Txt("n", crt, font, 44, TextAnchor.UpperCenter, dark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(280f, 64f)).text = "GGD-01";

            Txt("b", crt, font, 26, TextAnchor.UpperLeft, dark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -180f), new Vector2(240f, 150f)).text =
                "作业：1 号柜停送电\n班组：____\n许可人：____";

            var rb = paper.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;   // 运动学：同上
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.drag = 1.5f;
            rb.angularDrag = 2f;

            // 纸片只有 4 mm 厚，碰撞体按局部 z 加厚到 2 cm，否则近手抓基本抓不住
            var paperBox = paper.GetComponent<BoxCollider>();
            if (paperBox != null) paperBox.size = new Vector3(1.2f, 1.05f, 6f);

            var grab = paper.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.attachEaseInTime = 0.12f;

            // 已经自带 XRGrabInteractable，就不要再挂 XRSimpleInteractable：
            // 同一个 Collider 被两个 Interactable 注册会冲突，事件可能挂到错的那个上
            var act = paper.GetComponent<XRSelectAction>();
            if (act == null) act = paper.AddComponent<XRSelectAction>();
            act.Configure(session, false,
                new[] { Spec(TrainingActionKind.PickWorkOrder, null, null, null, true) });
        }

        /// <summary>铭牌上打设备编号，否则「核对编号」没有可核对的东西。</summary>
        private static void BuildNamePlateLabel(Transform plate, Font font)
        {
            if (plate == null) return;

            var old = plate.Find("Label");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var canvas = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
            canvas.layer = 5;
            var crt = (RectTransform)canvas.transform;
            var canvasComp = canvas.GetComponent<Canvas>();
            canvasComp.renderMode = RenderMode.WorldSpace;
            var camera = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
            canvasComp.worldCamera = camera;

            crt.SetParent(plate, false);
            crt.localPosition = new Vector3(0f, 0f, 0.0035f);
            crt.localRotation = Quaternion.identity;
            crt.localScale = Vector3.one * 0.001f;
            crt.sizeDelta = new Vector2(180f, 100f);

            Txt("n", crt, font, 44, TextAnchor.MiddleCenter, new Color(0.10f, 0.10f, 0.12f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).text = "GGD-01";
        }

        private static void WireRestartReset(TrainingSession session, GameObject cabinet)        {
            var hook = cabinet.transform.Find("TagHook");
            var tag = cabinet.transform.Find("SafetyTag");
            var order = cabinet.transform.Find("WorkOrder");
            var handle = cabinet.transform.Find("DoorPivot/Door_Handle");

            var rr = session.GetComponent<RestartReset>();
            if (rr == null) rr = session.gameObject.AddComponent<RestartReset>();

            rr.Configure(session,
                hook != null ? hook.GetComponent<XRSocketInteractor>() : null,
                tag != null ? tag.GetComponent<XRGrabInteractable>() : null,
                handle != null ? handle.GetComponent<DoorController>() : null,
                order);
        }

        private static void WireVisuals(GameObject cabinet, TrainingSession session)
        {
            var cv = cabinet.GetComponent<CabinetVisuals>();
            if (cv == null) cv = cabinet.AddComponent<CabinetVisuals>();

            var lever = cabinet.transform.Find("Cabinet_Interior/Breaker_Lever");
            var green = cabinet.transform.Find("DoorPivot/Indicator_Green");
            var red = cabinet.transform.Find("DoorPivot/Indicator_Red");

            cv.Configure(session, lever,
                green != null ? green.GetComponent<Renderer>() : null,
                red != null ? red.GetComponent<Renderer>() : null);

            if (green != null) EnsureEmission(green.GetComponent<Renderer>());
            if (red != null) EnsureEmission(red.GetComponent<Renderer>());
        }

        private static void WireHighlighting(TrainingSession session, GameObject cabinet)
        {
            var pivot = cabinet.transform.Find("DoorPivot");
            var interior = cabinet.transform.Find("Cabinet_Interior");
            var tag = cabinet.transform.Find("SafetyTag");

            var map = new Dictionary<string, List<Highlightable>>();

            void Add(string stepId, Transform t)
            {
                if (t == null) return;
                if (!map.ContainsKey(stepId)) map[stepId] = new List<Highlightable>();

                var h = t.GetComponent<Highlightable>();
                if (h == null) h = t.gameObject.AddComponent<Highlightable>();
                EnsureEmission(t.GetComponent<Renderer>());
                map[stepId].Add(h);
            }

            Add("step_01", pivot.Find("NamePlate"));
            Add("step_01", cabinet.transform.Find("WorkOrder"));
            Add("step_02", interior.Find("Breaker_Lever"));
            Add("step_03", cabinet.transform.Find("TagHook"));
            Add("step_03", tag);
            for (int i = 1; i <= 3; i++) Add("step_04", interior.Find($"TestPoint_{i}"));
            Add("step_05", interior.Find("InspectionTarget"));
            Add("step_06", cabinet.transform.Find("RecloseButton"));

            var cage = session.GetComponent<StepHighlighter>();
            if (cage == null) cage = session.gameObject.AddComponent<StepHighlighter>();
            cage.Configure(session, map);
        }

        // ==================== 小工具 ====================

        private static TrainingActionSpec Spec(TrainingActionKind kind, string stepId = null,
            string violationId = null, string mismatch = null, bool silent = false)
        {
            return new TrainingActionSpec
            {
                kind = kind,
                requiredStepId = stepId ?? "",
                violationId = violationId ?? "",
                mismatchViolationId = mismatch ?? "",
                silentMismatch = silent
            };
        }

        private static void Select(GameObject go, TrainingSession session, bool once,
            params TrainingActionSpec[] specs)
        {
            if (go.GetComponent<XRSimpleInteractable>() == null)
                go.AddComponent<XRSimpleInteractable>();

            var act = go.GetComponent<XRSelectAction>();
            if (act == null) act = go.AddComponent<XRSelectAction>();
            act.Configure(session, once, specs);
        }

        private static Font EnsureFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (existing != null) return existing;

            const string src = "C:/Windows/Fonts/simhei.ttf";
            if (!System.IO.File.Exists(src))
            {
                Debug.LogWarning("[Build] 系统缺 simhei.ttf，UI 将用内置字体（中文可能显示为方块）。");
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            EnsureFolder("Assets/TrainingData/Fonts");
            System.IO.File.Copy(src, FontPath, false);
            AssetDatabase.ImportAsset(FontPath);
            AssetDatabase.Refresh();

            var imported = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (imported == null)
            {
                Debug.LogWarning("[Build] 字体导入失败，回退内置字体。");
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return imported;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Image Img(string name, RectTransform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static Text Txt(string name, RectTransform parent, Font font, int size, TextAnchor anchor,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size2)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size2;

            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = "";
            return t;
        }

        private static Material Mat(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(MaterialDir);
            var shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            mat.SetColor("_Color", color);
            mat.SetFloat("_Glossiness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        /// <summary>标静态：参与静态批处理。会动的物体别标，否则动画会被冻结。</summary>
        private static void MarkStatic(GameObject go)
        {
            if (go == null || go.isStatic) return;
            go.isStatic = true;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        /// <summary>
        /// 放大碰撞体倍率。必须写成绝对尺寸（基础立方体 collider=1、圆柱 capsule 半径 0.5/高 2），
        /// 否则每次装配都在上一次的结果上再乘一遍，跑几次就变成几米大的隐形盒。
        /// </summary>
        private static void GrowCollider(Transform t, float k)
        {
            if (t == null) return;

            var box = t.GetComponent<BoxCollider>();
            if (box != null) box.size = Vector3.one * k;

            var cap = t.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                cap.radius = 0.5f * k;
                cap.height = 2f * k;
            }

            var sph = t.GetComponent<SphereCollider>();
            if (sph != null) sph.radius = 0.5f * k;
        }

        /// <summary>在共享材质上打开 _EMISSION（不产生材质实例，Emission 默认黑色所以视觉不变）</summary>
        private static void EnsureEmission(Renderer r)
        {
            if (r == null) return;

            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || m.IsKeywordEnabled("_EMISSION")) continue;

                m.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
