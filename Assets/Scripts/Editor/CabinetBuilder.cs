using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 一键生成配电柜白模（尺寸按真实落地柜 900×600×2000mm 缩小到 1:1 米制）。
    /// 关键设计：柜门挂在 DoorPivot 空物体下，pivot 在铰链位置，直接转 localRotation 就能开门。
    /// 生成后可用 ProBuilder 细化（倒角、百叶、凹槽），不需要重新摆位置。
    /// </summary>
    public static class CabinetBuilder
    {
        // ---------- 尺寸常量（单位：米）----------
        private const float W = 0.90f;      // 宽
        private const float H = 2.00f;      // 高
        private const float D = 0.60f;      // 深
        private const float PlinthH = 0.10f;// 底座高
        private const float DoorH = 1.50f;
        private const float DoorW = 0.86f;
        private const float DoorT = 0.025f;

        private const string MaterialDir = "Assets/TrainingData/Materials";

        [MenuItem("VR Training/生成配电柜白模（可交互）", priority = 3)]
        public static void Build()
        {
            var root = new GameObject("DistributionCabinet");
            Undo.RegisterCreatedObjectUndo(root, "Build Cabinet");

            var bodyCol = GetColor(0.80f, 0.82f, 0.80f);   // RAL7035 浅灰
            var doorCol = GetColor(0.74f, 0.76f, 0.74f);
            var darkCol = GetColor(0.18f, 0.18f, 0.20f);
            var metalCol = GetColor(0.45f, 0.47f, 0.50f);
            var copperCol = GetColor(0.72f, 0.45f, 0.20f);
            var whiteCol = GetColor(0.95f, 0.95f, 0.92f);
            var redCol = GetColor(0.80f, 0.12f, 0.10f);
            var greenCol = GetColor(0.15f, 0.65f, 0.30f);
            var yellowCol = GetColor(0.95f, 0.75f, 0.10f);

            // ---------- 柜体 ----------
            // 注意：柜体是「壳」不是实心方块。实心的话柜内元件全被包在里面，
            // 射线打不到、开门也只能看到一块灰板。
            var body = new GameObject("Cabinet_Body");
            body.transform.SetParent(root.transform, false);
            Undo.RegisterCreatedObjectUndo(body, "Build Cabinet");

            CreateBox("Body_Back", body.transform, new Vector3(0f, PlinthH + (H - PlinthH) * 0.5f, -0.285f),
                new Vector3(W, H - PlinthH, 0.03f), bodyCol);
            CreateBox("Body_Left", body.transform, new Vector3(-W * 0.5f + 0.015f, PlinthH + (H - PlinthH) * 0.5f, 0f),
                new Vector3(0.03f, H - PlinthH, D - 0.03f), bodyCol);
            CreateBox("Body_Right", body.transform, new Vector3(W * 0.5f - 0.015f, PlinthH + (H - PlinthH) * 0.5f, 0f),
                new Vector3(0.03f, H - PlinthH, D - 0.03f), bodyCol);
            CreateBox("Body_Top", body.transform, new Vector3(0f, H - 0.015f, 0f),
                new Vector3(W, 0.03f, D - 0.03f), bodyCol);
            CreateBox("Body_Bottom", body.transform, new Vector3(0f, PlinthH + 0.015f, 0f),
                new Vector3(W, 0.03f, D - 0.03f), bodyCol);

            CreateBox("Cabinet_Plinth", root.transform, new Vector3(0f, PlinthH * 0.5f, 0f),
                new Vector3(W - 0.02f, PlinthH, D - 0.02f), metalCol);

            // 顶部檐板（让柜子不像个纯方块）
            CreateBox("Cabinet_TopLip", root.transform, new Vector3(0f, H - 0.01f, D * 0.5f + 0.01f),
                new Vector3(W + 0.02f, 0.03f, 0.03f), bodyCol);

            // ---------- 柜门（挂在铰链 pivot 上）----------
            var hingeX = -DoorW * 0.5f;
            var doorZ = D * 0.5f + DoorT * 0.5f;
            var doorY = PlinthH + DoorH * 0.5f + 0.15f;

            var pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(hingeX, doorY, doorZ);

            var door = CreateBox("Cabinet_Door", pivot.transform, Vector3.zero,
                new Vector3(DoorW, DoorH, DoorT), doorCol);
            door.transform.localPosition = new Vector3(DoorW * 0.5f, 0f, 0f);

            // 门缝：一圈略小的深色薄板，做出"嵌进去"的层次
            var seam = CreateBox("Door_Seam", pivot.transform, Vector3.zero,
                new Vector3(DoorW + 0.01f, DoorH + 0.01f, DoorT * 0.6f), darkCol);
            seam.transform.localPosition = new Vector3(DoorW * 0.5f, 0f, -DoorT * 0.4f);

            // 铰链 ×2
            CreateCylinder("Door_Hinge_Top", pivot.transform, new Vector3(0f, DoorH * 0.32f, 0f),
                0.012f, 0.08f, Quaternion.Euler(90f, 0f, 0f), metalCol);
            CreateCylinder("Door_Hinge_Bottom", pivot.transform, new Vector3(0f, -DoorH * 0.32f, 0f),
                0.012f, 0.08f, Quaternion.Euler(90f, 0f, 0f), metalCol);

            // 门把手
            var handle = CreateBox("Door_Handle", pivot.transform,
                new Vector3(DoorW - 0.06f, 0f, DoorT * 0.5f + 0.02f),
                new Vector3(0.03f, 0.14f, 0.03f), metalCol);
            Undo.RegisterCreatedObjectUndo(handle, "Build Cabinet");

            // 设备铭牌（步骤 1 的交互目标）
            CreateBox("NamePlate", pivot.transform,
                new Vector3(-0.10f, DoorH * 0.42f, DoorT * 0.5f + 0.004f),
                new Vector3(0.18f, 0.10f, 0.006f), whiteCol);

            // 指示灯 ×3（运行/停止/告警）
            CreateCylinder("Indicator_Green", pivot.transform,
                new Vector3(0.10f, DoorH * 0.42f, DoorT * 0.5f + 0.01f),
                0.014f, 0.02f, Quaternion.Euler(90f, 0f, 0f), greenCol);
            CreateCylinder("Indicator_Yellow", pivot.transform,
                new Vector3(0.18f, DoorH * 0.42f, DoorT * 0.5f + 0.01f),
                0.014f, 0.02f, Quaternion.Euler(90f, 0f, 0f), yellowCol);
            CreateCylinder("Indicator_Red", pivot.transform,
                new Vector3(0.26f, DoorH * 0.42f, DoorT * 0.5f + 0.01f),
                0.014f, 0.02f, Quaternion.Euler(90f, 0f, 0f), redCol);

            // 挂牌挂钩 + 锁孔（步骤 3 的 Socket 目标）
            CreateBox("TagHook", pivot.transform,
                new Vector3(DoorW * 0.34f, DoorH * 0.18f, DoorT * 0.5f + 0.012f),
                new Vector3(0.02f, 0.06f, 0.02f), metalCol);
            CreateCylinder("LockHole", pivot.transform,
                new Vector3(DoorW * 0.40f, DoorH * 0.10f, DoorT * 0.5f + 0.005f),
                0.010f, 0.012f, Quaternion.Euler(90f, 0f, 0f), darkCol);

            // ---------- 柜内 ----------
            var interior = new GameObject("Cabinet_Interior");
            interior.transform.SetParent(root.transform, false);

            // 内部安装板（贴在后板上）
            CreateBox("Inner_Panel", interior.transform, new Vector3(0f, 1.05f, -0.25f),
                new Vector3(0.78f, 1.30f, 0.02f), GetColor(0.55f, 0.56f, 0.58f));

            // 主断路器（步骤 2 的交互目标）
            CreateBox("MainBreaker", interior.transform, new Vector3(0f, 1.30f, -0.175f),
                new Vector3(0.14f, 0.20f, 0.09f), darkCol);

            // 断路器拨杆（步骤 2 / 6 的交互目标，可独立旋转）
            CreateBox("Breaker_Lever", interior.transform, new Vector3(0f, 1.30f, -0.12f),
                new Vector3(0.05f, 0.07f, 0.04f), redCol);

            // 铜排 ×3
            for (int i = 0; i < 3; i++)
            {
                CreateBox($"Busbar_{i + 1}", interior.transform,
                    new Vector3(-0.22f + i * 0.22f, 0.85f, -0.235f),
                    new Vector3(0.06f, 0.85f, 0.012f), copperCol);
            }

            // 接线端子排
            CreateBox("Terminal_Block", interior.transform, new Vector3(0f, 0.42f, -0.22f),
                new Vector3(0.60f, 0.06f, 0.06f), GetColor(0.30f, 0.31f, 0.33f));

            // 接地端子
            CreateCylinder("Ground_Terminal", interior.transform, new Vector3(0.30f, 0.42f, -0.22f),
                0.008f, 0.10f, Quaternion.identity, copperCol);

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log("[Cabinet] 白模已生成。\n" +
                      "开门：选中 DoorPivot，Rotation Y 设为 -100。\n" +
                      "下拉断电：MainBreaker 的 Breaker_Lever 绕 X 轴 -35°（合闸 0°）。\n" +
                      "下一步：给 NamePlate / MainBreaker / TagHook 加 Collider + XRSimpleInteractable，按接线表挂 XRSelectAction。");
        }

        // ---------- 工具方法 ----------

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one;
            go.transform.localScale = size;   // 基础立方体边长 1m，直接缩放即可
            ApplyMaterial(go, mat);
            Undo.RegisterCreatedObjectUndo(go, "Build Cabinet Part");
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos,
            float radius, float height, Quaternion localRot, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            // 默认圆柱：直径 1、高 2
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            ApplyMaterial(go, mat);
            Undo.RegisterCreatedObjectUndo(go, "Build Cabinet Part");
            return go;
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            if (mat == null) return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = mat;
        }

        private static Material GetColor(float r, float g, float b)
        {
            string name = $"Mat_{r:F2}_{g:F2}_{b:F2}".Replace(",", "_").Replace(".", "");
            string path = $"{MaterialDir}/{name}.mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(MaterialDir);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");

            var mat = new Material(shader) { name = name };
            var color = new Color(r, g, b, 1f);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Glossiness", 0.25f);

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
    }
}
