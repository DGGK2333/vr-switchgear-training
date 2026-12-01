using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 一键出图：用一台临时相机渲染到 RenderTexture 再存 PNG，不依赖 Game 视图/ScreenCapture，
    /// 编辑模式下就能出干净的画面。求职 demo 的 README 配图、录屏前检查灯光，都靠这个。
    ///
    /// 会先强制刷新一次实时反射探针，否则出的图里金属是黑的（编辑模式下没人替探针渲染）。
    /// </summary>
    public static class SceneCapture
    {
        private const string OutDir = "Screenshots";

        [MenuItem("VR Training/截图：玩家视角（三张）", priority = 8)]
        public static void CaptureAll()
        {
            RefreshReflectionProbe();

            var main = Camera.main;
            Vector3 eye = main != null ? main.transform.position : new Vector3(0f, 1.6f, 2.2f);
            Quaternion rot = main != null ? main.transform.rotation : Quaternion.Euler(0f, 180f, 0f);

            Capture("Shot_01_Standpoint", eye, rot, 60f, 1600, 900);

            // 柜门特写：正对门面，略微俯视
            Capture("Shot_02_DoorDetail", new Vector3(0.05f, 1.55f, 1.15f), Quaternion.Euler(4f, 180f, 0f), 45f, 1600, 900);

            // 柜内特写：门开着的状态下从左前方看进去
            Capture("Shot_03_Interior", new Vector3(-0.55f, 1.45f, 1.05f), Quaternion.Euler(8f, 205f, 0f), 50f, 1600, 900);

            Debug.Log($"[Capture] 三张截图已输出到 {OutDir}/（玩家视角 / 柜门特写 / 柜内特写）");
        }

        [MenuItem("VR Training/截图：当前玩家视角（单张）", priority = 9)]
        public static void CaptureCurrent()
        {
            RefreshReflectionProbe();
            var main = Camera.main;
            if (main == null)
            {
                Debug.LogError("[Capture] 找不到 Main Camera。");
                return;
            }

            Capture("Shot_Player", main.transform.position, main.transform.rotation, main.fieldOfView, 1600, 900);
            Debug.Log("[Capture] 已输出 Screenshots/Shot_Player.png");
        }

        [MenuItem("VR Training/截图：README 三连图（HUD / 结算 / 柜内）", priority = 10)]
        public static void CaptureReadmeSet()
        {
            RefreshReflectionProbe();

            var main = Camera.main;
            if (main == null)
            {
                Debug.LogError("[Capture] 找不到 Main Camera。");
                return;
            }

            // 1) 玩家视角 + HUD（步骤 1 的现场：门关着，工单和铭牌在视线里）
            // 编辑模式下 HUD 文本是空的（它只在运行时由事件填充），出图前先按真实内容填一遍
            var hudTexts = new[] { "步骤", "指引", "计时", "违规数", "提示" };
            FillHud(hudTexts, true);
            Capture("01_step1_hud", main.transform.position, main.transform.rotation, 62f, 1600, 900);
            FillHud(hudTexts, false);

            // 2) 柜门打开后的柜内
            var door = Object.FindObjectOfType<DoorController>();
            if (door != null)
            {
                door.SetOpen(true);
                Capture("03_interior", new Vector3(-0.52f, 1.48f, 1.05f), Quaternion.Euler(7f, 202f, 0f), 50f, 1600, 900);
                door.SetOpen(false);
            }

            // 3) 结算面板：编辑模式下 Awake 没跑，CanvasGroup 得自己补一个，拍完删掉
            var panelGo = GameObject.Find("Panel");
            var panel = panelGo != null ? panelGo.GetComponent<ResultPanel>() : null;
            if (panel != null)
            {
                var group = panelGo.GetComponent<CanvasGroup>();
                bool added = false;
                if (group == null)
                {
                    group = panelGo.AddComponent<CanvasGroup>();
                    added = true;
                }

                panel.Apply(BuildInstantFailReport());
                group.alpha = 1f;
                group.blocksRaycasts = false;
                group.interactable = false;

                Capture("02_result_panel", main.transform.position, main.transform.rotation, 62f, 1600, 900);

                group.alpha = 0f;
                if (added) Object.DestroyImmediate(group);
            }

            Debug.Log("[Capture] README 三张图已更新：01_step1_hud / 02_result_panel / 03_interior（Screenshots/）");
        }

        /// <summary>编辑模式下给 HUD 填/清一遍文本，出图才有内容。</summary>
        private static void FillHud(string[] names, bool fill)
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            string stepName = "核对设备编号";
            string instruction = "对照工单 GGD-01，核对柜门铭牌上的设备编号。";
            string total = "6";

            var procedure = AssetDatabase.LoadAssetAtPath<TrainingProcedure>(
                "Assets/TrainingData/Sample/Procedure_配电柜停送电.asset");
            if (procedure != null && procedure.steps != null && procedure.steps.Count > 0)
            {
                total = procedure.steps.Count.ToString();
                var first = procedure.steps[0];
                if (first != null)
                {
                    stepName = first.displayName;
                    instruction = first.instruction;
                }
            }

            var values = fill
                ? new[] { $"步骤 1/{total} · {stepName}", instruction, "00:07", "违规 0 次", "" }
                : new[] { "", "", "", "", "" };

            for (int i = 0; i < names.Length && i < values.Length; i++)
            {
                var t = canvas.transform.Find(names[i]);
                var text = t != null ? t.GetComponent<UnityEngine.UI.Text>() : null;
                if (text != null) text.text = values[i];
            }
        }

        /// <summary>造一份"带电操作即时判死"的结算数据，用来出面板图。</summary>
        private static TrainingReport BuildInstantFailReport()
        {
            var report = new TrainingReport
            {
                procedureTitle = "配电柜停送电安全操作",
                durationSeconds = 46f,
                violationPenalty = 100,
                timePenalty = 0,
                finalScore = 0,
                passed = false,
                rating = "不合格（严重违规）"
            };

            report.violations.Add(new ViolationRecord
            {
                violationId = "v_power_live",
                displayName = "带电操作",
                stepName = "断开断路器",
                penalty = 100,
                instantFail = true,
                elapsed = 46f
            });

            return report;
        }

        private static void RefreshReflectionProbe()
        {
            var probes = Object.FindObjectsOfType<ReflectionProbe>();
            for (int i = 0; i < probes.Length; i++)
            {
                if (probes[i] != null && probes[i].mode == UnityEngine.Rendering.ReflectionProbeMode.Realtime)
                    probes[i].RenderProbe();
            }
        }

        /// <summary>任意机位出一张图。给自定义拍摄/自动化回归用。</summary>
        public static void Capture(string fileName, Vector3 position, Quaternion rotation, float fov, int width, int height)
        {
            EnsureDir();

            var go = new GameObject("__CaptureCamera");
            var cam = go.AddComponent<Camera>();

            var source = Camera.main;
            if (source != null)
            {
                cam.CopyFrom(source);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = source.backgroundColor;
            }

            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 60f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.enabled = false;                    // 只做手动渲染，别抢 Game 视图

            go.transform.SetPositionAndRotation(position, rotation);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            rt.Create();

            var previous = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            RenderTexture.active = previous;
            cam.targetTexture = null;

            string path = $"{OutDir}/{fileName}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);

            AssetDatabase.Refresh();
        }

        private static void EnsureDir()
        {
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        }
    }
}
