using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 让「扳机 / 鼠标左键」也能抓取，并改成点一下保持选中。
    ///
    /// 背景：Starter Assets 的 XRI Default Input Actions 把 Select 绑在 **Grip** 上
    /// （路径 &lt;XRController&gt;{RightHand}/{GripButton}），扳机只负责 Activate。
    /// 模拟器里 Grip = `G`、扳机 = 鼠标左键，所以按左键抓不住东西——按 G 才能抓。
    ///
    /// 这里给两手的 Select 追加扳机绑定，并给右手追加鼠标左键绑定（模拟器上最直觉的点击），
    /// 再把射线改成 Toggle：点一下抓住、再点一下放开，不用一直按住。
    ///
    /// 注意绑定路径的写法：控件名要写成用法 <c>{TriggerButton}</c>，且布局与用法之间不能加斜杠，
    /// 否则解析不到控件（controls 为空，永远不会触发）。
    /// </summary>
    public class XRInputDefaults : MonoBehaviour
    {
        private void Start()
        {
            Patch("RightHand", AddMouseClick: true);
            Patch("LeftHand", AddMouseClick: false);
        }

        private static void Patch(string hand, bool AddMouseClick)
        {
            var origin = GameObject.Find("XR Origin (XR Rig)");
            if (origin == null) return;

            string side = hand == "LeftHand" ? "Left" : "Right";

            foreach (var controller in origin.GetComponentsInChildren<ActionBasedController>(true))
            {
                if (!controller.name.Contains(side + " Controller")) continue;

                var action = controller.selectAction.action;
                AddBinding(action, "<XRController>{" + hand + "}/{TriggerButton}");
                if (AddMouseClick) AddBinding(action, "<Mouse>/leftButton");
            }

            foreach (var ray in origin.GetComponentsInChildren<XRRayInteractor>(true))
            {
                if (!ray.name.Contains(side + " Controller")) continue;
                // StateChange：按住选中、松开放开。这样每一次点击都作用在射线指着的东西上，
                // 不会出现 Toggle 下"要先点一下取消、才能选别的东西"的粘滞感。
                ray.selectActionTrigger = XRBaseControllerInteractor.InputTriggerType.StateChange;
            }
        }

        private static void AddBinding(InputAction action, string path)
        {
            if (action == null) return;

            // 已经绑过就别重复加
            for (int i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].path == path) return;

            string group = action.bindings.Count > 0 ? action.bindings[0].groups : null;

            bool wasEnabled = action.enabled;
            if (wasEnabled) action.Disable();

            InputActionSetupExtensions.AddBinding(action, path, null, null, group);

            if (wasEnabled) action.Enable();

            Debug.Log($"[Input] {action.name} 追加绑定 '{path}'（生效控件 {action.controls.Count} 个）");
        }
    }
}
