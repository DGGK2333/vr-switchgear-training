using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 把「物体放入/取出插槽（Socket）」事件转成训练事件。
    /// 用于：挂牌挂到挂钩上（上锁）、摘牌离开挂钩（解锁）、零件插入安装位。
    ///
    /// 前置：Project 已导入 XR Interaction Toolkit 2.x。
    /// </summary>
    [RequireComponent(typeof(XRSocketInteractor))]
    public class XRSocketAction : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private TrainingSession session;
        [SerializeField] private XRSocketInteractor socket;

        [Header("插入映射（可多条）")]
        [SerializeField] private List<TrainingActionSpec> actions = new List<TrainingActionSpec>();

        [Header("取出映射（可多条）")]
        [Tooltip("物体被拿走时执行，用于「摘牌自动解锁」；留空表示取出不做任何事")]
        [SerializeField] private List<TrainingActionSpec> exitActions = new List<TrainingActionSpec>();

        [Tooltip("只接受指定名字的物体（留空表示任意物体）")]
        [SerializeField] private string requiredObjectName = "";

        private float suppressUntil;

        /// <summary>在这段时间内忽略插入事件：重开复位时插槽可能自己把牌子吸回去，会误判步骤</summary>
        public void Suppress(float seconds) => suppressUntil = Time.time + seconds;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
            if (socket == null) socket = GetComponent<XRSocketInteractor>();
        }

        private void OnEnable()
        {
            if (socket != null)
            {
                socket.selectEntered.AddListener(OnSocketEntered);
                socket.selectExited.AddListener(OnSocketExited);
            }
        }

        private void OnDisable()
        {
            if (socket != null)
            {
                socket.selectEntered.RemoveListener(OnSocketEntered);
                socket.selectExited.RemoveListener(OnSocketExited);
            }
        }

        private void OnSocketEntered(SelectEnterEventArgs args)
        {
            if (Time.time < suppressUntil) return;   // 复位窗口内的自动吸附不算玩家操作
            if (!IsRequired(args)) return;

            TrainingAudio.Play(SfxCue.TagHang, transform.position);
            XRHaptics.PulseHands(0.35f, 0.06f);
            SimulateEnter(null);
        }

        private void OnSocketExited(SelectExitEventArgs args)
        {
            if (!IsRequired(args.interactableObject != null ? args.interactableObject.transform.gameObject : null)) return;

            TrainingAudio.Play(SfxCue.TagTake, transform.position, 0.8f);
            SimulateExit();
        }

        /// <summary>走一遍插入逻辑（自动化测试可直接调用）</summary>
        public void SimulateEnter(GameObject other)
        {
            if (other != null && !IsRequired(other)) return;
            Run(actions);
        }

        /// <summary>走一遍取出逻辑</summary>
        public void SimulateExit() => Run(exitActions);

        private bool IsRequired(SelectEnterEventArgs args)
        {
            return IsRequired(args.interactableObject != null ? args.interactableObject.transform.gameObject : null);
        }

        private bool IsRequired(GameObject go)
        {
            if (string.IsNullOrEmpty(requiredObjectName)) return true;

            if (go == null || go.name != requiredObjectName)
            {
                Debug.Log($"[Training] Socket 收到非目标物体 '{go?.name}'，忽略。");
                return false;
            }
            return true;
        }

        private void Run(List<TrainingActionSpec> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (a != null) a.Execute(session, gameObject.name);
            }
        }

        /// <summary>装配用：一次性写入引用、目标物体名与进出映射（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, string requiredName,
            IList<TrainingActionSpec> entry, IList<TrainingActionSpec> exit)
        {
            session = s;
            requiredObjectName = requiredName;
            if (socket == null) socket = GetComponent<XRSocketInteractor>();

            actions.Clear();
            if (entry != null) actions.AddRange(entry);

            exitActions.Clear();
            if (exit != null) exitActions.AddRange(exit);
        }
    }
}
