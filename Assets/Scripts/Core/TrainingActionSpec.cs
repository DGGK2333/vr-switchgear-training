using System;
using UnityEngine;

namespace VRTraining
{
    public enum TrainingActionKind
    {
        CompleteStep,           // 完成当前步骤（如：拉开断路器、挂上挂牌）
        PowerOff,               // 断电
        PowerOn,                // 合闸
        TogglePower,            // 拨杆：断电 ↔ 合闸 切换
        LockOut,                // 挂牌上锁
        Unlock,                 // 摘牌解锁
        VerifyPoint,            // 验电点确认（等价于完成步骤，单独列出来便于读日志）
        RaiseViolation,         // 直接记录一次违规（如：带电触碰柜体）
        RaiseViolationIfLive,   // 仅在带电时记录违规（安全则只打日志）——「带电操作」用这条
        PickWorkOrder           // 抓起工单（核对编号的前置）
    }

    /// <summary>
    /// 一条「交互 → 训练事件」的映射。
    /// 同一个可交互物体可以挂多条，按顺序执行（比如：先断电，再完成步骤）。
    /// </summary>
    [Serializable]
    public class TrainingActionSpec
    {
        public TrainingActionKind kind = TrainingActionKind.CompleteStep;

        [Tooltip("限定只在某个步骤内生效（填 TrainingStep.stepId）。留空表示任意步骤都生效")]
        public string requiredStepId = "";

        [Tooltip("kind = RaiseViolation / RaiseViolationIfLive 时填违规 ID")]
        public string violationId = "v_wrong_step";

        [Tooltip("在错误步骤操作时触发的违规 ID。留空则只打警告不扣分")]
        public string mismatchViolationId = "v_wrong_step";

        [Tooltip("步骤不匹配时只跳过、不记违规。同一物体挂多条分步骤动作时，除第一条外都该勾上")]
        public bool silentMismatch = false;

        public void Execute(TrainingSession session, string sourceName = null)
        {
            if (session == null)
            {
                Debug.LogWarning("[Training] TrainingActionSpec.Execute：session 为空");
                return;
            }

            if (!session.IsRunning) return;

            if (!string.IsNullOrEmpty(requiredStepId))
            {
                var current = session.CurrentStep;
                bool matched = current != null && current.stepId == requiredStepId;
                if (!matched)
                {
                    if (silentMismatch) return;

                    if (!string.IsNullOrEmpty(mismatchViolationId))
                        session.ReportViolation(mismatchViolationId, current);
                    else
                        Debug.LogWarning($"[Training] 动作 {kind} 要求在步骤 '{requiredStepId}' 执行，当前步骤为 '{(current != null ? current.stepId : "null")}'");
                    return;
                }
            }

            switch (kind)
            {
                case TrainingActionKind.CompleteStep:
                    session.CompleteCurrentStep();
                    break;

                case TrainingActionKind.VerifyPoint:
                    session.VerifyPoint(sourceName);
                    break;

                case TrainingActionKind.PowerOff:
                    session.SetPowerOff(true);
                    break;

                case TrainingActionKind.PowerOn:
                    session.SetPowerOff(false);
                    break;

                case TrainingActionKind.TogglePower:
                    session.SetPowerOff(!session.IsPowerOff);
                    break;

                case TrainingActionKind.LockOut:
                    session.SetLockedOut(true);
                    break;

                case TrainingActionKind.Unlock:
                    session.SetLockedOut(false);
                    break;

                case TrainingActionKind.RaiseViolation:
                    session.ReportViolation(violationId);
                    break;

                case TrainingActionKind.RaiseViolationIfLive:
                    if (!session.IsPowerOff)
                        session.ReportViolation(violationId);
                    else
                        Debug.Log("[Training] 已断电，触碰无风险。");
                    break;

                case TrainingActionKind.PickWorkOrder:
                    session.SetWorkOrderHeld(true);
                    break;
            }
        }
    }
}
