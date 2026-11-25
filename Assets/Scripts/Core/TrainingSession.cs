using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 训练会话：状态机 + 计时 + 违规记账 + 结算。
    /// 全场景唯一一个，挂在空物体 "TrainingSystem" 上。
    /// 交互对象不直接改状态，只调用本类的公开方法来"上报事件"，保证流程可追溯。
    /// </summary>
    public class TrainingSession : MonoBehaviour
    {
        [Header("配置")]
        [SerializeField] private TrainingProcedure procedure;
        [SerializeField] private List<ViolationDefinition> violationLibrary = new List<ViolationDefinition>();

        [Tooltip("场景启动即开始训练。想要点击「开始」再启动就取消勾选")]
        [SerializeField] private bool autoStart = true;

        [Header("运行时（只读，方便 Inspector 观察）")]
        [SerializeField] private int currentIndex = -1;
        [SerializeField] private bool isRunning;

        // ---------- 事件（HUD / 结算面板 / 外部系统订阅） ----------
        public event Action<TrainingSession> Started;
        public event Action<TrainingStep, int> StepStarted;
        public event Action<TrainingStep, int> StepCompleted;
        public event Action<ViolationDefinition, TrainingStep> ViolationRaised;
        public event Action<TrainingReport> Finished;
        public event Action<float> Ticked;              // 每帧把已用时抛给 HUD
        public event Action<bool> PowerChanged;         // 断电 / 合闸（供电给柜体视觉）
        public event Action<bool> LockoutChanged;       // 挂牌上锁 / 摘牌解锁
        public event Action<int, int> VerifiedPointsChanged;  // 已验点数 / 本步所需点数

        // ---------- 只读状态 ----------
        public TrainingProcedure Procedure => procedure;
        public int TotalSteps => procedure != null && procedure.steps != null ? procedure.steps.Count : 0;
        public int CurrentIndex => currentIndex;
        public bool IsRunning => isRunning;
        public bool IsPowerOff { get; private set; }
        public bool IsLockedOut { get; private set; }
        public bool IsWorkOrderHeld { get; private set; }
        public float ElapsedSeconds => isRunning ? Time.time - startTime : lastDuration;
        public int ViolationCount => records.Count;
        public IReadOnlyList<ViolationRecord> Records => records;

        public TrainingStep CurrentStep
        {
            get
            {
                if (procedure == null || procedure.steps == null) return null;
                if (currentIndex < 0 || currentIndex >= procedure.steps.Count) return null;
                return procedure.steps[currentIndex];
            }
        }

        private readonly List<ViolationRecord> records = new List<ViolationRecord>();
        private readonly HashSet<string> verifiedPoints = new HashSet<string>();
        private float startTime;
        private float lastDuration;
        private string lastViolationId;
        private float lastViolationTime;

        private void Start()
        {
            if (autoStart) Begin();
        }

        private void Update()
        {
            if (isRunning) Ticked?.Invoke(Time.time - startTime);
        }

        // ==================== 生命周期 ====================

        public void Begin()
        {
            if (procedure == null)
            {
                Debug.LogError("[Training] TrainingSession 没有绑定 TrainingProcedure，无法开始。", this);
                return;
            }

            records.Clear();
            currentIndex = -1;
            IsPowerOff = false;
            IsLockedOut = false;
            IsWorkOrderHeld = false;
            lastViolationId = null;
            lastViolationTime = 0f;
            lastDuration = 0f;
            startTime = Time.time;
            isRunning = true;

            Started?.Invoke(this);
            PowerChanged?.Invoke(false);     // 复位柜体视觉：上电、未挂牌
            LockoutChanged?.Invoke(false);
            AdvanceTo(0);
        }

        public void Restart()
        {
            Begin();
        }

        /// <summary>训练正常结束或中途终止都会走到这里，只结算一次。</summary>
        public void Finish()
        {
            if (!isRunning) return;

            lastDuration = Time.time - startTime;
            isRunning = false;

            var report = BuildReport(lastDuration);
            Debug.Log($"[Training] 结算：{report}");
            Finished?.Invoke(report);
        }

        private void AdvanceTo(int index)
        {
            if (!isRunning) return;

            if (index >= TotalSteps)
            {
                Finish();
                return;
            }

            currentIndex = index;
            verifiedPoints.Clear();
            StepStarted?.Invoke(CurrentStep, index);
        }

        // ==================== 由交互对象调用 ====================

        /// <summary>当前步骤完成，推进到下一步。前置条件不满足则不推进。</summary>
        public void CompleteCurrentStep()
        {
            if (!isRunning) return;

            var step = CurrentStep;
            if (step == null) return;

            if (step.requiresWorkOrder && !IsWorkOrderHeld)
            {
                ReportViolation(step.missingPrereqViolationId, step);
                return;
            }

            if (step.requiresPowerOff && !IsPowerOff)
            {
                ReportViolation(step.missingPrereqViolationId, step);
                return;
            }

            if (step.requiresLockout && !IsLockedOut)
            {
                ReportViolation(step.missingPrereqViolationId, step);
                return;
            }

            StepCompleted?.Invoke(step, currentIndex);
            AdvanceTo(currentIndex + 1);
        }

        /// <summary>断路器断开（false = 合闸）</summary>
        public void SetPowerOff(bool value)
        {
            if (!isRunning) return;
            if (IsPowerOff == value) return;

            IsPowerOff = value;
            Debug.Log($"[Training] 电源状态 → {(value ? "已断电" : "已通电")}");
            PowerChanged?.Invoke(value);
        }

        /// <summary>挂牌上锁（false = 摘牌解锁）</summary>
        public void SetLockedOut(bool value)
        {
            if (!isRunning) return;
            if (IsLockedOut == value) return;

            IsLockedOut = value;
            Debug.Log($"[Training] 挂牌上锁 → {(value ? "已上锁" : "已解锁")}");
            LockoutChanged?.Invoke(value);
        }

        /// <summary>
        /// 验电一个点。步骤配了 requiredVerifyPoints 时必须逐点验够才推进；
        /// 每个点只计一次，带电台验电不算数（直接记违规）。
        /// </summary>
        public void VerifyPoint(string pointId)
        {
            if (!isRunning) return;

            var step = CurrentStep;
            if (step == null) return;

            if (step.requiredVerifyPoints <= 0)
            {
                CompleteCurrentStep();
                return;
            }

            if (!IsPowerOff)
            {
                ReportViolation(step.missingPrereqViolationId, step);
                return;
            }

            if (string.IsNullOrEmpty(pointId)) pointId = $"point_{verifiedPoints.Count + 1}";

            if (!verifiedPoints.Add(pointId))
            {
                Debug.Log($"[Training] {pointId} 已经验过，不重复计数。");
                return;
            }

            Debug.Log($"[Training] 验电 {verifiedPoints.Count}/{step.requiredVerifyPoints}（{pointId}）");
            VerifiedPointsChanged?.Invoke(verifiedPoints.Count, step.requiredVerifyPoints);

            if (verifiedPoints.Count >= step.requiredVerifyPoints)
                CompleteCurrentStep();
        }

        /// <summary>手上是否有工单。抓起工单记为 true，放下不重置（核对过的工单一直算拿着）。</summary>
        public void SetWorkOrderHeld(bool value)
        {
            if (!isRunning || IsWorkOrderHeld == value) return;

            IsWorkOrderHeld = value;
            Debug.Log($"[Training] 工单 → {(value ? "已拿起" : "已放下")}");
        }

        /// <summary>记录一次违规。instantFail 的违规会直接结束训练。</summary>
        public void ReportViolation(string violationId, TrainingStep step = null)
        {
            if (!isRunning) return;     // 训练已结束，重复交互不再记账

            var def = FindViolation(violationId);
            if (def == null)
            {
                Debug.LogWarning($"[Training] 找不到违规定义 '{violationId}'，已忽略。检查 violationLibrary 是否漏配。", this);
                return;
            }

            // 1.2 秒内同一条违规视为同一次误触（连点、手柄抖动），不重复扣分
            if (violationId == lastViolationId && Time.time - lastViolationTime < 1.2f)
            {
                Debug.Log($"[Training] 违规「{def.displayName}」1.2s 内重复触发，合并计数。");
                return;
            }
            lastViolationId = violationId;
            lastViolationTime = Time.time;

            var record = new ViolationRecord
            {
                violationId = def.violationId,
                displayName = def.displayName,
                stepName = step != null ? step.displayName : (CurrentStep != null ? CurrentStep.displayName : "-"),
                penalty = def.penalty,
                instantFail = def.instantFail,
                elapsed = isRunning ? Time.time - startTime : lastDuration
            };
            records.Add(record);

            Debug.Log($"[Training] 违规：{def.displayName}（{record.stepName}，-{def.penalty}）");
            ViolationRaised?.Invoke(def, step != null ? step : CurrentStep);

            if (def.instantFail) Finish();
        }

        // ==================== 内部 ====================

        private ViolationDefinition FindViolation(string violationId)
        {
            if (string.IsNullOrEmpty(violationId)) return null;
            for (int i = 0; i < violationLibrary.Count; i++)
            {
                var v = violationLibrary[i];
                if (v != null && v.violationId == violationId) return v;
            }
            return null;
        }

        private TrainingReport BuildReport(float duration)
        {
            var report = new TrainingReport
            {
                procedureTitle = procedure != null ? procedure.title : "(未命名流程)",
                durationSeconds = duration
            };

            int violationPenalty = 0;
            bool instantFail = false;

            for (int i = 0; i < records.Count; i++)
            {
                report.violations.Add(records[i]);
                violationPenalty += records[i].penalty;
                if (records[i].instantFail) instantFail = true;
            }

            int timePenalty = 0;
            if (procedure != null && duration > procedure.parTimeSeconds)
            {
                float overMinutes = (duration - procedure.parTimeSeconds) / 60f;
                timePenalty = Mathf.CeilToInt(overMinutes * procedure.timePenaltyScore);
            }

            report.violationPenalty = violationPenalty;
            report.timePenalty = timePenalty;
            report.finalScore = Mathf.Clamp(100 - violationPenalty - timePenalty, 0, 100);
            if (instantFail) report.finalScore = 0;      // 严重违规直接 0 分，面板不留「100 分但不合格」的观感
            report.passed = !instantFail && report.finalScore >= procedure.passScore;
            report.rating = instantFail
                ? "不合格（严重违规）"
                : report.finalScore >= 90 ? "优秀"
                : report.passed ? "合格"
                : "需复训";

            return report;
        }
    }
}
