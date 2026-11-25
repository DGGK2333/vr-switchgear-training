using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace VRTraining.Tests
{
    /// <summary>
    /// 输入链路探针：持续注入「按住 Space + 按下鼠标左键」，并逐帧打印
    /// 模拟器 → 设备 → 控制器 → 射线 → 目标 每一环的状态。
    /// 用来定位「射线能指但点击没反应」到底断在哪一环。
    /// </summary>
    public class InputProbe : MonoBehaviour
    {
        [SerializeField] private float startAfter = 0.6f;
        [SerializeField] private float logInterval = 0.5f;
        [SerializeField] private bool forceInput = true;

        private float elapsed;
        private float nextLog;
        private bool started;

        private void OnEnable()
        {
            if (forceInput) InputSystem.onBeforeUpdate += PushState;
        }

        private void OnDisable()
        {
            if (forceInput) InputSystem.onBeforeUpdate -= PushState;
        }

        private void PushState()
        {
            if (!started) return;

            if (Keyboard.current != null)
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space));

            if (Mouse.current != null)
            {
                InputSystem.QueueStateEvent(Mouse.current, new MouseState
                {
                    position = Mouse.current.position.ReadValue(),
                    buttons = 1
                });
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (!started && elapsed >= startAfter)
            {
                started = true;
                Debug.Log("[PROBE] 开始注入 Space + 左键");
            }

            if (!started || elapsed < nextLog) return;
            nextLog = elapsed + logInterval;

            var sim = FindObjectOfType<XRDeviceSimulator>();
            var ray = FindObjectOfType<XRRayInteractor>();
            var controller = ray != null ? ray.GetComponent<XRBaseController>() : null;

            string device = "n/a";
            foreach (var d in InputSystem.devices)
            {
                if (d.layout != "XRSimulatedController") continue;

                bool right = false;
                for (int i = 0; i < d.usages.Count; i++)
                    if (d.usages[i].ToString() == "RightHand") right = true;
                if (!right) continue;

                var trig = d.TryGetChildControl("trigger") as UnityEngine.InputSystem.Controls.ButtonControl;
                device = trig != null ? trig.isPressed.ToString() : "no-ctrl";
            }

            string hover = "none";
            if (ray != null && ray.hasHover && ray.interactablesHovered.Count > 0)
                hover = ray.interactablesHovered[0].transform.name;

            string sel = "none";
            if (ray != null && ray.hasSelection && ray.interactablesSelected.Count > 0)
                sel = ray.interactablesSelected[0].transform.name;

            Debug.Log($"[PROBE] mouse={MouseFor()}, space={SpaceFor()} " +
                      $"sim(manipR={SimManip(sim)}, trigger={SimTrigger(sim)}) " +
                      $"devTrigger={device} " +
                      $"ctrlSelect={ControllerSelect(controller)} " +
                      $"ray(hover={ray != null && ray.hasHover}:{hover}, select={sel})");
        }

        private static string MouseFor() => Mouse.current != null ? Mouse.current.leftButton.isPressed.ToString() : "n/a";
        private static string SpaceFor() => Keyboard.current != null ? Keyboard.current.spaceKey.isPressed.ToString() : "n/a";
        private static string SimManip(XRDeviceSimulator s) => s != null ? s.manipulatingRightController.ToString() : "n/a";
        private static string SimTrigger(XRDeviceSimulator s) => s != null ? s.triggerAmount.ToString("0.0") : "n/a";
        private static string ControllerSelect(XRBaseController c) => c != null ? c.selectInteractionState.active.ToString() : "n/a";
    }
}
