using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 重新训练时把物理现场复位：关柜门、把挂牌/工单收回原位、清空插槽、放掉所有抓取。
    /// 挂在 TrainingSystem 上，由 DemoSceneBuilder 接线。
    /// （拨杆角度与指示灯由 CabinetVisuals 订阅电源事件复位，不在这里重复。）
    /// </summary>
    public class RestartReset : MonoBehaviour
    {
        [SerializeField] private TrainingSession session;
        [SerializeField] private XRSocketInteractor socket;
        [SerializeField] private XRGrabInteractable safetyTag;
        [SerializeField] private DoorController door;
        [SerializeField] private Transform workOrder;

        [Tooltip("复位后继续压住道具的时间：抵消抓取缓动、插槽吸附想把它拽回去")]
        [SerializeField] private float holdSeconds = 0.6f;

        private Vector3 homePos;
        private Quaternion homeRot;
        private Rigidbody tagBody;
        private XRGrabInteractable orderGrab;
        private Vector3 orderHomePos;
        private Quaternion orderHomeRot;
        private float holdHomeUntil;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();

            if (safetyTag != null)
            {
                tagBody = safetyTag.GetComponent<Rigidbody>();
                homePos = safetyTag.transform.position;
                homeRot = safetyTag.transform.rotation;
            }

            if (workOrder != null)
            {
                orderHomePos = workOrder.position;
                orderHomeRot = workOrder.rotation;
                orderGrab = workOrder.GetComponent<XRGrabInteractable>();
            }
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.Started += OnStarted;
            session.StepStarted += OnStepStarted;
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.Started -= OnStarted;
            session.StepStarted -= OnStepStarted;
        }

        private void LateUpdate()
        {
            // 复位窗口内持续压住：插槽吸附/抓取缓动可能在复位那一帧之后还想把道具拽回去
            if (Time.time > holdHomeUntil) return;

            EvictSocket();

            if (safetyTag != null && !safetyTag.isSelected)
                safetyTag.transform.SetPositionAndRotation(homePos, homeRot);

            if (workOrder != null && (orderGrab == null || !orderGrab.isSelected))
                workOrder.SetPositionAndRotation(orderHomePos, orderHomeRot);
        }

        /// <summary>步骤 1 要核对门上的铭牌（门关着才正对玩家），进入步骤 2 才需要柜内作业，这时自动开门。</summary>
        private void OnStepStarted(TrainingStep step, int index)
        {
            if (step != null && step.stepId == "step_02" && door != null) door.SetOpen(true);
        }

        private void OnStarted(TrainingSession s)
        {
            // 顺序很重要：先放掉抓取 → 再踢出插槽 → 再把道具收走。
            // 少了任何一步，牌子都会留在挂钩上，下一帧插槽重新吸住它就会误判 step_03 错步（-10 分）。
            ReleaseSelections();
            EvictSocket();

            if (door != null) door.SetOpen(false);

            if (safetyTag != null)
            {
                safetyTag.transform.SetPositionAndRotation(homePos, homeRot);

                if (tagBody != null && !tagBody.isKinematic)
                {
                    tagBody.velocity = Vector3.zero;
                    tagBody.angularVelocity = Vector3.zero;
                }
            }

            if (workOrder != null)
            {
                workOrder.SetPositionAndRotation(orderHomePos, orderHomeRot);

                var orderBody = workOrder.GetComponent<Rigidbody>();
                if (orderBody != null && !orderBody.isKinematic)
                {
                    orderBody.velocity = Vector3.zero;
                    orderBody.angularVelocity = Vector3.zero;
                }
            }

            Physics.SyncTransforms();   // 让插槽/射线立刻看到新位置
            holdHomeUntil = Time.time + holdSeconds;

            // 插槽在复位窗口内的自动吸附不算玩家操作
            if (socket != null)
            {
                var socketAction = socket.GetComponent<XRSocketAction>();
                if (socketAction != null) socketAction.Suppress(holdSeconds);
            }
        }

        /// <summary>把插槽里挂着的所有东西（尤其是挂牌）踢出去</summary>
        private void EvictSocket()
        {
            if (socket == null) return;

            var manager = socket.interactionManager;
            if (manager == null) return;

            var selected = new List<IXRSelectInteractable>(socket.interactablesSelected);
            for (int i = 0; i < selected.Count; i++)
            {
                if (selected[i] == null) continue;
                manager.SelectExit((IXRSelectInteractor)socket, selected[i]);
            }
        }

        /// <summary>把所有射线/手柄上挂着的选中全部放掉</summary>
        private void ReleaseSelections()
        {
            var origin = GameObject.Find("XR Origin (XR Rig)");
            if (origin == null) return;

            var interactors = origin.GetComponentsInChildren<XRBaseInteractor>(true);
            for (int i = 0; i < interactors.Length; i++)
            {
                var interactor = interactors[i];
                var manager = interactor != null ? interactor.interactionManager : null;
                if (manager == null || !interactor.hasSelection) continue;

                var selected = new List<IXRSelectInteractable>(interactor.interactablesSelected);
                for (int j = 0; j < selected.Count; j++)
                {
                    if (selected[j] == null) continue;
                    manager.SelectExit((IXRSelectInteractor)interactor, selected[j]);
                }
            }
        }

        /// <summary>装配用（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, XRSocketInteractor hook,
            XRGrabInteractable tagInteractable, DoorController doorCtrl, Transform order)
        {
            session = s;
            socket = hook;
            safetyTag = tagInteractable;
            door = doorCtrl;
            workOrder = order;
        }
    }
}
