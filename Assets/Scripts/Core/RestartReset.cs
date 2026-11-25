using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 重新训练时把物理现场复位：关柜门、把挂牌收回原位、清掉残留速度、清空插槽。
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

        private Vector3 homePos;
        private Quaternion homeRot;
        private Rigidbody tagBody;
        private Vector3 orderHomePos;
        private Quaternion orderHomeRot;
        private float holdHomeUntil;

        private void LateUpdate()
        {
            // 复位后再按住半秒：抓取缓动/插槽吸附可能在复位那一帧之后还想把道具拽回去
            if (Time.time > holdHomeUntil) return;

            if (safetyTag != null && !safetyTag.isSelected)
                safetyTag.transform.SetPositionAndRotation(homePos, homeRot);

            if (workOrder != null)
                workOrder.SetPositionAndRotation(orderHomePos, orderHomeRot);
        }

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

        /// <summary>步骤 1 要核对门上的铭牌（门关着才正对玩家），进入步骤 2 才需要柜内作业，这时自动开门。</summary>
        private void OnStepStarted(TrainingStep step, int index)
        {
            if (step != null && step.stepId == "step_02" && door != null) door.SetOpen(true);
        }

        private void OnStarted(TrainingSession s)
        {
            // 先释放所有交互器的选中：上一局手里还抓着挂牌/工单时重开，
            // 道具会被射线继续拖着走，蹭进插槽就会触发 step_03 的错步判定（-10 分）
            ReleaseSelections();

            // 开局关门：铭牌在门面上，门开着它是侧对着玩家的
            if (door != null) door.SetOpen(false);

            if (socket != null && safetyTag != null && socket.interactablesSelected.Contains(safetyTag))
            {
                var manager = socket.interactionManager;
                if (manager != null)
                    manager.SelectExit((IXRSelectInteractor)socket, (IXRSelectInteractable)safetyTag);
            }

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

            holdHomeUntil = Time.time + 0.5f;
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
    }
}
