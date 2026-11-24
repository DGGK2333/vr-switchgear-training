using UnityEngine;
using UnityEngine.UI;

namespace VRTraining
{
    /// <summary>
    /// 训练过程中的 HUD：当前步骤、操作指引、计时、违规计数、瞬时提示。
    /// 用的是 Legacy UGUI Text（不需要导入 TextMeshPro 资源，开箱即用）。
    /// 想换 TMP 的话，把 Text 换成 TMP_Text 即可，逻辑不变。
    /// </summary>
    public class TrainingHUD : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private TrainingSession session;

        [Header("UI")]
        [SerializeField] private Text stepLabel;          // "步骤 2/6 · 断开断路器"
        [SerializeField] private Text instructionLabel;   // 操作指引
        [SerializeField] private Text timerLabel;         // "01:23"
        [SerializeField] private Text violationLabel;     // "违规 1 次"
        [SerializeField] private Text hintLabel;          // 瞬时提示（3 秒后消失）

        [Header("参数")]
        [SerializeField] private float hintDuration = 3f;

        private float hintHideAt = -1f;
        private float lastSecond = -1f;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
        }

        private void OnEnable()
        {
            if (session == null)
            {
                Debug.LogWarning("[TrainingHUD] 场景里找不到 TrainingSession。", this);
                return;
            }

            session.Started += OnStarted;
            session.StepStarted += OnStepStarted;
            session.StepCompleted += OnStepCompleted;
            session.ViolationRaised += OnViolationRaised;
            session.Ticked += OnTicked;
            session.Finished += OnFinished;
            session.VerifiedPointsChanged += OnVerifiedPointsChanged;

            if (hintLabel != null) hintLabel.text = "";
        }

        private void OnDisable()
        {
            if (session == null) return;

            session.Started -= OnStarted;
            session.StepStarted -= OnStepStarted;
            session.StepCompleted -= OnStepCompleted;
            session.ViolationRaised -= OnViolationRaised;
            session.Ticked -= OnTicked;
            session.Finished -= OnFinished;
            session.VerifiedPointsChanged -= OnVerifiedPointsChanged;
        }

        private void Update()
        {
            if (hintHideAt > 0f && Time.time >= hintHideAt)
            {
                hintHideAt = -1f;
                if (hintLabel != null) hintLabel.text = "";
            }
        }

        // ---------- 事件处理 ----------

        private void OnStarted(TrainingSession s)
        {
            RefreshViolationLabel(0);
            ShowHint("训练开始", hintDuration * 1.5f);
        }

        private void OnStepStarted(TrainingStep step, int index)
        {
            if (step == null) return;

            if (stepLabel != null)
                stepLabel.text = $"步骤 {index + 1}/{session.TotalSteps} · {step.displayName}";

            if (instructionLabel != null)
                instructionLabel.text = step.instruction;
        }

        private void OnStepCompleted(TrainingStep step, int index)
        {
            if (step != null && !string.IsNullOrEmpty(step.completeHint))
                ShowHint(step.completeHint, hintDuration);
        }

        private void OnViolationRaised(ViolationDefinition def, TrainingStep step)
        {
            RefreshViolationLabel(session.ViolationCount);

            if (def == null) return;

            string text = def.instantFail
                ? $"严重违规：{def.displayName}，训练终止"
                : $"违规：{def.displayName}（-{def.penalty}）";
            ShowHint(text, hintDuration * 1.5f);
        }

        private void OnTicked(float elapsed)        {
            if (timerLabel == null) return;

            // 每秒才刷新一次文本，避免每帧产生 GC
            float second = Mathf.Floor(elapsed);
            if (Mathf.Approximately(second, lastSecond)) return;
            lastSecond = second;

            timerLabel.text = $"{(int)elapsed / 60:00}:{(int)elapsed % 60:00}";
        }

        private void OnFinished(TrainingReport report)
        {
            ShowHint("训练结束", hintDuration);
        }

        private void OnVerifiedPointsChanged(int done, int total)
        {
            ShowHint($"验电 {done}/{total}，继续触碰剩余测试点", hintDuration);

            var step = session != null ? session.CurrentStep : null;
            if (stepLabel != null && step != null && session != null)
                stepLabel.text = $"步骤 {session.CurrentIndex + 1}/{session.TotalSteps} · {step.displayName}（验电 {done}/{total}）";
        }

        // ---------- 工具方法 ----------

        private void RefreshViolationLabel(int count)
        {
            if (violationLabel == null) return;
            violationLabel.text = $"违规 {count} 次";
        }

        private void ShowHint(string text, float duration)
        {
            if (hintLabel == null) return;
            hintLabel.text = text;
            hintHideAt = Time.time + Mathf.Max(0.5f, duration);
        }

        /// <summary>给外部（比如开始按钮）调用的提示接口</summary>
        public void ShowExternalHint(string text)
        {
            ShowHint(text, hintDuration);
        }
    }
}
