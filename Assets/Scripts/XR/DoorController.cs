using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace VRTraining
{
    /// <summary>
    /// 柜门开关：点一下门把手，门绕铰链平滑摆开/关上。
    /// 挂在 Door_Handle 上（同物体需要 Collider + XRSimpleInteractable）。
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorController : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private float openAngle = -100f;
        [SerializeField] private float speed = 4f;

        private XRSimpleInteractable interactable;
        private Quaternion closedRot;
        private Quaternion openRot;
        private bool isOpen;
        private float t;

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();

            if (pivot == null)
            {
                // 往上找名为 DoorPivot 的父级
                var p = transform.parent;
                while (p != null && p.name != "DoorPivot") p = p.parent;
                if (p != null) pivot = p;
            }

            if (pivot != null)
            {
                closedRot = pivot.localRotation;
                openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
            }
            else
            {
                Debug.LogWarning("[Door] 找不到 DoorPivot，门不会动。", this);
            }
        }

        private void OnEnable()
        {
            if (interactable != null) interactable.selectEntered.AddListener(OnSelect);
        }

        private void OnDisable()
        {
            if (interactable != null) interactable.selectEntered.RemoveListener(OnSelect);
        }

        private void OnSelect(SelectEnterEventArgs args)
        {
            isOpen = !isOpen;

            TrainingAudio.Play(isOpen ? SfxCue.DoorOpen : SfxCue.DoorClose,
                pivot != null ? pivot.position : transform.position);
            XRHaptics.Pulse(args.interactorObject, 0.30f, 0.06f);
        }

        private void Update()
        {
            if (pivot == null) return;

            float target = isOpen ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;

            t = Mathf.MoveTowards(t, target, Time.deltaTime * speed);
            pivot.localRotation = Quaternion.Slerp(closedRot, openRot, Mathf.SmoothStep(0f, 1f, t));
        }

        /// <summary>外部强制设定（如重新训练时关门）</summary>
        public void SetOpen(bool open)
        {
            isOpen = open;
            t = open ? 1f : 0f;
            if (pivot != null) pivot.localRotation = open ? openRot : closedRot;
        }

        /// <summary>装配用（Editor 构建脚本调用）</summary>
        public void Configure(Transform pivotT)
        {
            pivot = pivotT;
            if (pivot == null) return;
            closedRot = pivot.localRotation;
            openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }
    }
}
