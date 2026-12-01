using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 手柄震动。两个入口：
    /// - <see cref="Pulse"/>：手上有交互器时直接震那只手（射线选中、抓取）。
    /// - <see cref="PulseHands"/>：事件不来自手柄时（插槽、电源、严重违规）两只手一起震。
    ///
    /// 没接真机（编辑器模拟器）时 SendHapticImpulse 直接返回 false，不用额外判空分支。
    /// </summary>
    public static class XRHaptics
    {
        private static readonly List<XRBaseControllerInteractor> cached = new List<XRBaseControllerInteractor>();

        public static void Pulse(IXRInteractor interactor, float amplitude = 0.4f, float duration = 0.06f)
        {
            var controller = interactor as XRBaseControllerInteractor;
            if (controller == null) return;
            controller.SendHapticImpulse(Mathf.Clamp01(amplitude), Mathf.Max(0.01f, duration));
        }

        public static void PulseHands(float amplitude = 0.4f, float duration = 0.06f)
        {
            if (cached.Count == 0 || cached[0] == null) Refresh();
            for (int i = 0; i < cached.Count; i++)
            {
                var c = cached[i];
                if (c != null) c.SendHapticImpulse(Mathf.Clamp01(amplitude), Mathf.Max(0.01f, duration));
            }
        }

        private static void Refresh()
        {
            cached.Clear();
            var all = Object.FindObjectsOfType<XRBaseControllerInteractor>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].isActiveAndEnabled) cached.Add(all[i]);
        }
    }
}
