using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 柜体状态可视化：拨杆角度（合闸 0° / 分闸 -35°）+ 指示灯（带电绿 / 分闸红）。
    /// 只订阅 TrainingSession 的状态事件，不参与流程判定。
    /// 挂在 DistributionCabinet 根上。
    /// </summary>
    public class CabinetVisuals : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private TrainingSession session;
        [SerializeField] private Transform lever;
        [SerializeField] private Renderer liveLamp;      // 绿：带电
        [SerializeField] private Renderer deadLamp;      // 红：分闸

        [Header("辉光（可选，由 LookDev 注入）")]
        [SerializeField] private Renderer glowLive;
        [SerializeField] private Renderer glowDead;

        [Header("参数")]
        [SerializeField] private float leverOffAngle = -35f;
        [SerializeField] private float leverSpeed = 5f;
        [SerializeField] private float lampOnEmission = 3f;
        [SerializeField] private float lampOffEmission = 0.05f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private Quaternion leverOnRot;
        private Quaternion leverOffRot;
        private float t;
        private float targetT;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
            block = new MaterialPropertyBlock();

            if (lever != null)
            {
                leverOnRot = lever.localRotation;
                leverOffRot = leverOnRot * Quaternion.Euler(leverOffAngle, 0f, 0f);
            }

            EnableEmission(liveLamp);
            EnableEmission(deadLamp);
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.PowerChanged += OnPowerChanged;
            session.Started += OnStarted;
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.PowerChanged -= OnPowerChanged;
                session.Started -= OnStarted;
            }
        }

        private void OnStarted(TrainingSession s) => Apply(false, true);

        private void OnPowerChanged(bool powerOff)
        {
            Apply(powerOff, false);
        }

        private void Apply(bool powerOff, bool instant)
        {
            targetT = powerOff ? 1f : 0f;

            if (instant)
            {
                t = targetT;
                if (lever != null) lever.localRotation = powerOff ? leverOffRot : leverOnRot;
            }

            SetLamp(liveLamp, !powerOff);
            SetLamp(deadLamp, powerOff);
            SetGlow(glowLive, !powerOff);
            SetGlow(glowDead, powerOff);
        }

        private static void SetGlow(Renderer r, bool on)
        {
            if (r != null && r.enabled != on) r.enabled = on;
        }

        private void Update()
        {
            if (lever == null) return;
            if (Mathf.Approximately(t, targetT)) return;

            t = Mathf.MoveTowards(t, targetT, Time.deltaTime * leverSpeed);
            lever.localRotation = Quaternion.Slerp(leverOnRot, leverOffRot, Mathf.SmoothStep(0f, 1f, t));
        }

        private void SetLamp(Renderer r, bool on)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, on ? Color.white * lampOnEmission : Color.white * lampOffEmission);
            r.SetPropertyBlock(block);
        }

        private void EnableEmission(Renderer r)
        {
            if (r == null) return;

            // sharedMaterial：不改出材质实例
            var mats = new System.Collections.Generic.List<Material>();
            r.GetSharedMaterials(mats);
            for (int i = 0; i < mats.Count; i++)
                if (mats[i] != null && !mats[i].IsKeywordEnabled("_EMISSION"))
                    mats[i].EnableKeyword("_EMISSION");
        }

        /// <summary>装配用（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, Transform leverT, Renderer live, Renderer dead)
        {
            session = s;
            lever = leverT;
            liveLamp = live;
            deadLamp = dead;
        }

        /// <summary>挂上指示灯辉光贴片（LookDev 构建时注入，不覆盖拨杆/指示灯引用）</summary>
        public void SetGlowRenderers(Renderer live, Renderer dead)
        {
            glowLive = live;
            glowDead = dead;

            if (glowLive != null) SetGlow(glowLive, !IsPowerOff);
            if (glowDead != null) SetGlow(glowDead, IsPowerOff);
        }

        private bool IsPowerOff => session != null && session.IsPowerOff;
    }
}
