using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 补充白模里没有的交互物件：挂牌、验电点 ×3、柜内检查目标、复电按钮。
    /// 会尽量自动挂上 XR 组件（用反射，找不到就提示手动加），避免依赖编译。
    ///
    /// 用法：先生成配电柜白模，再点本菜单。
    /// </summary>
    public static class InteractionPropsBuilder
    {
        private const string CabinetName = "DistributionCabinet";

        [MenuItem("VR Training/补充交互物件（挂牌·测试点·复电按钮）", priority = 4)]
        public static void Build()
        {
            var cabinet = GameObject.Find(CabinetName);
            if (cabinet == null)
            {
                EditorUtility.DisplayDialog("VR Training",
                    $"场景里找不到「{CabinetName}」。请先执行「生成配电柜白模（可交互）」。", "好");
                return;
            }

            var pivot = cabinet.transform.Find("DoorPivot");
            var interior = cabinet.transform.Find("Cabinet_Interior");
            if (pivot == null || interior == null)
            {
                EditorUtility.DisplayDialog("VR Training",
                    "柜体结构不完整（缺 DoorPivot 或 Cabinet_Interior），请重新生成白模。", "好");
                return;
            }

            int created = 0;

            // ---------- 挂牌 SafetyTag ----------
            if (CabinetNode(interior.parent, "SafetyTag") == null)
            {
                var tag = CreateBox("SafetyTag", cabinet.transform,
                    new Vector3(0.80f, 1.035f, 0.20f),   // y 要让 21cm 高的牌子整体落在台面(0.92)之上
                    new Vector3(0.10f, 0.14f, 0.006f),
                    ColorOf(0.80f, 0.12f, 0.10f));   // 红底

                PrepareGrabTarget(tag);
                created++;
            }

            // ---------- 验电点 ×3 ----------
            for (int i = 1; i <= 3; i++)
            {
                string name = $"TestPoint_{i}";
                if (CabinetNode(interior, name) != null) continue;

                var point = CreateCylinder(name, interior,
                    new Vector3(-0.22f + (i - 1) * 0.22f, 1.08f, -0.20f),
                    0.016f, 0.03f, Quaternion.Euler(90f, 0f, 0f),
                    ColorOf(0.95f, 0.75f, 0.10f));   // 黄色测试点
                PrepareClickTarget(point);
                created++;
            }

            // ---------- 柜内检查目标 InspectionTarget ----------
            if (CabinetNode(interior, "InspectionTarget") == null)
            {
                var target = CreateBox("InspectionTarget", interior,
                    new Vector3(0.28f, 0.80f, -0.21f),
                    new Vector3(0.14f, 0.16f, 0.06f),
                    ColorOf(0.30f, 0.31f, 0.33f));
                PrepareClickTarget(target);
                created++;
            }

            // ---------- 复电按钮 RecloseButton ----------
            if (CabinetNode(pivot, "RecloseButton") == null)
            {
                var button = CreateCylinder("RecloseButton", pivot,
                    new Vector3(0.10f, 0.20f, 0.022f),   // 贴在门面上（pivot 局部 z≈0 是门板中心）
                    0.022f, 0.02f, Quaternion.Euler(90f, 0f, 0f),
                    ColorOf(0.15f, 0.65f, 0.30f));   // 绿色按钮
                PrepareClickTarget(button);
                created++;
            }

            AssetDatabase.SaveAssets();

            Debug.Log($"[Cabinet] 补充交互物件完成，新建 {created} 个。\n" +
                      "接下来手动确认三件事：\n" +
                      "1. SafetyTag 需要 XRGrabInteractable + Rigidbody（Use Gravity 取消勾选）\n" +
                      "2. 其余物体需要 XRSimpleInteractable（Collider 已自带）\n" +
                      "3. 挂钩 TagHook 上挂 XRSocketInteractor + XRSocketAction，" +
                      "requiredObjectName 必须填 SafetyTag（大小写一致）");
        }

        // ---------- 交互组件准备（反射挂 XR 组件，避免编译期依赖）----------

        private static void PrepareClickTarget(GameObject go)
        {
            TryAddComponent(go, "UnityEngine.XR.Interaction.Toolkit.XRSimpleInteractable",
                "Unity.XR.Interaction.Toolkit");
        }

        private static void PrepareGrabTarget(GameObject go)
        {
            // 抓取物体：Rigidbody（关重力）+ XRGrabInteractable
            if (go.GetComponent<Rigidbody>() == null)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            TryAddComponent(go, "UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable",
                "Unity.XR.Interaction.Toolkit");
        }

        private static void TryAddComponent(GameObject go, string typeName, string assemblyName)
        {
            var type = System.Type.GetType($"{typeName}, {assemblyName}");
            if (type == null)
            {
                Debug.LogWarning($"[Cabinet] 没找到组件 {typeName}（XR Interaction Toolkit 可能没装或版本不同），" +
                                 $"请手动给 {go.name} 添加该组件。");
                return;
            }

            if (go.GetComponent(type) == null) go.AddComponent(type);
        }

        // ---------- 基础工具 ----------

        private static Transform CabinetNode(Transform parent, string name)
        {
            return parent != null ? parent.Find(name) : null;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            Undo.RegisterCreatedObjectUndo(go, "Add Interaction Prop");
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
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            Undo.RegisterCreatedObjectUndo(go, "Add Interaction Prop");
            return go;
        }

        private static Material ColorOf(float r, float g, float b)
        {
            string key = $"Mat_{r:F2}_{g:F2}_{b:F2}".Replace(".", "");
            string dir = "Assets/TrainingData/Materials";
            string path = $"{dir}/{key}.mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            EnsureFolder(dir);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = key };
            var c = new Color(r, g, b, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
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
