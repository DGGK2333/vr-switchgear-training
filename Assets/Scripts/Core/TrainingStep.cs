using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 一个操作步骤。步骤只描述「做什么」和「前置条件」，流程逻辑全部在 TrainingSession 里。
    /// 新增/修改步骤只改资产，不改代码。
    /// </summary>
    [CreateAssetMenu(menuName = "VR Training/Step", fileName = "Step_00_New", order = 0)]
    public class TrainingStep : ScriptableObject
    {
        [Tooltip("唯一 ID，事件、日志、存档都用它，不要重复")]
        public string stepId = "step_00";

        [Tooltip("步骤列表里显示的名字")]
        public string displayName = "新步骤";

        [TextArea(2, 4)]
        [Tooltip("HUD 上给学员看的操作指引")]
        public string instruction = "";

        [Header("前置条件（不满足时记录违规，且不会通过该步骤）")]
        [Tooltip("要求设备已断电")]
        public bool requiresPowerOff = false;

        [Tooltip("要求已挂牌上锁")]
        public bool requiresLockout = false;

        [Tooltip("要求手上已拿工作票/工单（核对编号类步骤用）")]
        public bool requiresWorkOrder = false;

        [Tooltip("前置条件不满足时触发的违规 ID（需与 ViolationDefinition.violationId 对应）")]
        public string missingPrereqViolationId = "v_wrong_step";

        [Header("验电")]
        [Tooltip("需要验几个点才算完成本步（0 = 点一次即完成；配电柜三相验电填 3）")]
        public int requiredVerifyPoints = 0;

        [Header("完成反馈")]
        [Tooltip("完成该步骤后 HUD 上闪现的提示")]
        public string completeHint = "";
    }
}
