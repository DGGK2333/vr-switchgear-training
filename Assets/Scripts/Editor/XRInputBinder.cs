using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 绑定 XR 手柄 / 头显的输入动作。
    ///
    /// 用 `GameObject → XR → XR Origin` 建的机架，控制器上的 ActionBasedController 与
    /// 射线上的 Select/Activate 全是**内联空动作**（m_UseReference: 0、绑定表为空），
    /// TrackedPoseDriver 也一样。结果就是模拟器键盘鼠标全按不到东西、头也不跟动。
    /// 本工具把它们统一指到 Starter Assets 的 XRI Default Input Actions 上。
    /// </summary>
    public static class XRInputBinder
    {
        private const string ActionsPath =
            "Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/XRI Default Input Actions.inputactions";

        [MenuItem("VR Training/绑定 XR 手柄输入（修复按键无响应）", priority = 5)]
        public static void Bind()
        {
            var map = LoadActionMap();
            if (map == null) return;

            var origin = GameObject.Find("XR Origin (XR Rig)");
            if (origin == null)
            {
                Debug.LogError("[Bind] 场景里没有 XR Origin (XR Rig)。");
                return;
            }

            int count = 0;

            var camera = GameObject.Find("Main Camera");
            if (camera != null)
            {
                var driver = camera.GetComponent<TrackedPoseDriver>();
                if (driver != null)
                {
                    var so = new SerializedObject(driver);
                    count += Set(so, "m_PositionInput", map, "XRI Head/Position");
                    count += Set(so, "m_RotationInput", map, "XRI Head/Rotation");
                    count += Set(so, "m_TrackingStateInput", map, "XRI Head/Tracking State");
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            count += BindHand(origin.transform, "Left Controller", map, "XRI LeftHand", "XRI LeftHand Interaction");
            count += BindHand(origin.transform, "Right Controller", map, "XRI RightHand", "XRI RightHand Interaction");

            Debug.Log($"[Bind] 已绑定 {count} 个输入动作（头显 + 双手 射线/选中/抓取/UI）。" +
                      "扳机抓取由运行期的 XRInputDefaults 追加（.inputactions 由 importer 重建，改资产不持久）。");
        }

        /// <summary>
        /// Starter Assets 里「选中/抓取」绑的是 Grip，扳机只负责 Activate。
        /// 模拟器上扳机 = 鼠标左键，用户按左键当然没反应。
        /// 扳机绑定与 Toggle 由运行期组件 XRInputDefaults 处理。
        /// </summary>
        private static void BindHandEndpoint()
        {
        }

        private static int BindHand(Transform origin, string controllerName,
            Dictionary<string, InputActionReference> map, string handMap, string interactionMap)
        {
            var t = FindDeep(origin, controllerName);
            if (t == null)
            {
                Debug.LogWarning($"[Bind] 找不到 {controllerName}");
                return 0;
            }

            int count = 0;
            var go = t.gameObject;

            // 控制器本体：位置/朝向/追踪状态 + 扳机/握持/震动
            var controller = go.GetComponent<ActionBasedController>();
            if (controller != null)
            {
                var so = new SerializedObject(controller);
                count += Set(so, "m_PositionAction", map, handMap + "/Position");
                count += Set(so, "m_RotationAction", map, handMap + "/Rotation");
                count += Set(so, "m_IsTrackedAction", map, handMap + "/Is Tracked");
                count += Set(so, "m_TrackingStateAction", map, handMap + "/Tracking State");
                count += Set(so, "m_HapticDeviceAction", map, handMap + "/Haptic Device");
                count += Set(so, "m_SelectAction", map, interactionMap + "/Select");
                count += Set(so, "m_SelectActionValue", map, interactionMap + "/Select Value");
                count += Set(so, "m_ActivateAction", map, interactionMap + "/Activate");
                count += Set(so, "m_UIPressAction", map, interactionMap + "/UI Press");
                count += Set(so, "m_UIScrollAction", map, interactionMap + "/UI Scroll");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 射线交互器自己还有一套 Select/Activate/UI Press —— 真正决定能不能选中
            var ray = go.GetComponent<XRRayInteractor>();
            if (ray != null)
            {
                var so = new SerializedObject(ray);
                count += Set(so, "m_SelectAction", map, interactionMap + "/Select");
                count += Set(so, "m_ActivateAction", map, interactionMap + "/Activate");
                count += Set(so, "m_UIPressAction", map, interactionMap + "/UI Press");
                count += Set(so, "m_UIScrollAction", map, interactionMap + "/UI Scroll");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return count;
        }

        private static int Set(SerializedObject so, string propertyPath,
            Dictionary<string, InputActionReference> map, string actionKey)
        {
            var prop = so.FindProperty(propertyPath);
            if (prop == null) return 0;

            if (!map.TryGetValue(actionKey, out var reference))
            {
                Debug.LogWarning($"[Bind] 输入资源里没有动作 '{actionKey}'");
                return 0;
            }

            var useRef = prop.FindPropertyRelative("m_UseReference");
            if (useRef != null) useRef.intValue = 1;

            var refProp = prop.FindPropertyRelative("m_Reference");
            if (refProp != null) refProp.objectReferenceValue = reference;

            return 1;
        }

        private static Dictionary<string, InputActionReference> LoadActionMap()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(ActionsPath);
            var map = new Dictionary<string, InputActionReference>();

            for (int i = 0; i < assets.Length; i++)
            {
                var reference = assets[i] as InputActionReference;
                if (reference == null) continue;

                var action = reference.action;
                if (action == null) continue;

                map[action.actionMap.name + "/" + action.name] = reference;
            }

            if (map.Count == 0)
            {
                Debug.LogError($"[Bind] 读不到输入动作资源：{ActionsPath}（Starter Assets 样例没导入？）");
                return null;
            }
            return map;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == name) return all[i];
            return null;
        }
    }
}
