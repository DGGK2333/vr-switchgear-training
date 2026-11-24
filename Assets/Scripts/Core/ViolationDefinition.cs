using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 违规项定义。是「评分规则」而不是「代码」，方便你后期给不同设备配不同规则。
    /// </summary>
    [CreateAssetMenu(menuName = "VR Training/Violation", fileName = "Violation_00_New", order = 2)]
    public class ViolationDefinition : ScriptableObject
    {
        [Tooltip("唯一 ID，步骤和交互对象通过它引用违规项")]
        public string violationId = "v_00";

        [Tooltip("结算面板和 HUD 上显示的名字")]
        public string displayName = "未定义违规";

        [TextArea(1, 3)]
        [Tooltip("给学员看的解释，说明为什么错、正确做法是什么")]
        public string description = "";

        [Range(0, 100)]
        [Tooltip("扣分")]
        public int penalty = 10;

        [Tooltip("勾选后一旦触发直接判定为不合格（如带电操作）")]
        public bool instantFail = false;
    }
}
