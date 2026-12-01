using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 把 XR 的「选中/抓取」事件转成训练事件。
    /// 适用于：XRSimpleInteractable（射线点按钮）、XRGrabInteractable（抓取工具/挂牌）。
    ///
    /// 前置：Project 已导入 XR Interaction Toolkit 2.x，否则本文件会报编译错误。
    /// 挂在 XRSimpleInteractable / XRGrabInteractable 所在物体上（同物体上还要有 Collider）。
    /// </summary>
    public class XRSelectAction : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private TrainingSession session;
        [SerializeField] private XRBaseInteractable interactable;

        [Header("映射（可多条）")]
        [SerializeField] private List<TrainingActionSpec> actions = new List<TrainingActionSpec>();

        [Tooltip("只响应第一次选中，避免反复抓取重复触发（重新训练时自动复位）")]
        [SerializeField] private bool onlyOnce = false;

        private bool fired;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
            if (interactable == null) interactable = GetComponent<XRBaseInteractable>();
        }

        private void OnEnable()
        {
            if (interactable != null) interactable.selectEntered.AddListener(OnSelectEntered);
            if (session != null) session.Started += OnSessionStarted;
        }

        private void OnDisable()
        {
            if (interactable != null) interactable.selectEntered.RemoveListener(OnSelectEntered);
            if (session != null) session.Started -= OnSessionStarted;
        }

        private void OnSessionStarted(TrainingSession s) => ResetTrigger();

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            TrainingAudio.Play(SfxCue.Click, transform.position, 0.7f);
            XRHaptics.Pulse(args.interactorObject, 0.35f, 0.05f);
            SimulateSelect();
        }

        /// <summary>走一遍选中逻辑。真实手柄射线、自动化测试、键盘兜底都走这里。</summary>
        public void SimulateSelect()
        {
            if (onlyOnce && fired) return;
            fired = true;

            for (int i = 0; i < actions.Count; i++)
            {
                var a = actions[i];
                if (a != null) a.Execute(session, gameObject.name);
            }
        }

        /// <summary>重置「只触发一次」的标记，重新训练时自动调用</summary>
        public void ResetTrigger() => fired = false;

        /// <summary>装配用：一次性写入引用与动作表（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, bool once, IList<TrainingActionSpec> specs)
        {
            session = s;
            onlyOnce = once;
            if (interactable == null) interactable = GetComponent<XRBaseInteractable>();

            actions.Clear();
            if (specs != null) actions.AddRange(specs);
        }
    }
}
